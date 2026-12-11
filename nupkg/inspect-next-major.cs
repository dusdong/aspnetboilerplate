using System.Buffers.Binary;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

try
{
    if (args is ["--normalize-fody-codeview", var assemblyPath, var symbolPath])
    {
        NormalizeFodyCodeView(assemblyPath, symbolPath);
    }
    else if (args is [var dllPath, var pdbPath])
    {
        Inspect(dllPath, pdbPath);
    }
    else
    {
        Console.Error.WriteLine("需要 DLL 和 Portable PDB 两个输入");
        return 1;
    }

    return 0;
}
catch (Exception error) when (error is BadImageFormatException or IOException or InvalidDataException or
                              InvalidOperationException or JsonException or ArgumentException or OverflowException)
{
    Console.Error.WriteLine("DLL、Portable PDB 或 Source Link 结构无效");
    return 1;
}

static void NormalizeFodyCodeView(string assemblyPath, string symbolPath)
{
    assemblyPath = Path.GetFullPath(assemblyPath);
    symbolPath = Path.GetFullPath(symbolPath);
    var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    if (!string.Equals(Path.ChangeExtension(assemblyPath, ".pdb"), symbolPath, comparison))
    {
        throw new InvalidDataException();
    }

    var bytes = File.ReadAllBytes(assemblyPath);
    using var pe = new PEReader(new MemoryStream(bytes, writable: false));
    var entry = pe.ReadDebugDirectory().Single(item => item.Type == DebugDirectoryEntryType.CodeView);
    var codeView = pe.ReadCodeViewDebugDirectoryData(entry);
    var pdbBytes = File.ReadAllBytes(symbolPath);
    using var provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes, writable: false));
    var header = provider.GetMetadataReader().DebugMetadataHeader!;
    var id = new BlobContentId(header.Id);
    var assemblyReader = pe.GetMetadataReader();
    var assemblyName = assemblyReader.GetString(assemblyReader.GetAssemblyDefinition().Name);
    var file = Path.GetFileName(symbolPath);
    if (file != assemblyName + ".pdb" || !MatchesCodeView(entry, codeView, id) ||
        !MatchesPdbChecksum(pe, header, pdbBytes))
    {
        throw new InvalidDataException();
    }

    if (SafeCodeView(codeView.Path, assemblyName))
    {
        return;
    }

    // Fody 6.9.3 编织后重新写入了中间 PDB 的绝对路径。只处理本次构建的该记录。
    if (!string.Equals(codeView.Path, symbolPath, comparison) ||
        pe.PEHeaders.CorHeader!.Flags.HasFlag(CorFlags.StrongNameSigned) ||
        pe.PEHeaders.CorHeader.StrongNameSignatureDirectory.Size != 0 ||
        pe.PEHeaders.PEHeader!.CertificateTableDirectory.Size != 0 || pe.PEHeaders.PEHeader.CheckSum != 0)
    {
        throw new InvalidDataException();
    }

    const int codeViewHeaderSize = 24;
    var pathBytes = bytes.AsSpan(entry.DataPointer + codeViewHeaderSize, entry.DataSize - codeViewHeaderSize);
    if (Encoding.UTF8.GetByteCount(file) >= pathBytes.Length)
    {
        throw new InvalidDataException();
    }

    pathBytes.Clear();
    Encoding.UTF8.GetBytes(file, pathBytes);
    using var normalized = new PEReader(new MemoryStream(bytes, writable: false));
    var normalizedEntry = normalized.ReadDebugDirectory().Single(item => item.Type == DebugDirectoryEntryType.CodeView);
    var normalizedData = normalized.ReadCodeViewDebugDirectoryData(normalizedEntry);
    if (normalizedData.Path != file || !MatchesCodeView(normalizedEntry, normalizedData, id) ||
        !MatchesPdbChecksum(normalized, header, pdbBytes))
    {
        throw new InvalidDataException();
    }

    var staged = assemblyPath + ".codeview.tmp";
    try
    {
        File.WriteAllBytes(staged, bytes);
        File.Move(staged, assemblyPath, overwrite: true);
    }
    finally
    {
        File.Delete(staged);
    }
}

static void Inspect(string dllPath, string pdbPath)
{
    using var pe = new PEReader(File.OpenRead(dllPath));
    var reader = pe.GetMetadataReader();
    var assembly = reader.GetAssemblyDefinition();
    var assemblyName = reader.GetString(assembly.Name);
    var publicKey = reader.GetBlobBytes(assembly.PublicKey);
    var targetAttribute = assembly.GetCustomAttributes().Select(reader.GetCustomAttribute).Single(attribute =>
    {
        if (attribute.Constructor.Kind != HandleKind.MemberReference)
        {
            return false;
        }

        var parent = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
        return parent.Kind == HandleKind.TypeReference &&
               reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Name) == "TargetFrameworkAttribute";
    });
    var targetValue = reader.GetBlobReader(targetAttribute.Value);
    if (targetValue.ReadUInt16() != 1)
    {
        throw new InvalidDataException();
    }

    var framework = targetValue.ReadSerializedString();
    var resources = new SortedDictionary<string, object>(StringComparer.Ordinal);
    foreach (var handle in reader.ManifestResources)
    {
        var resource = reader.GetManifestResource(handle);
        if (!resource.Implementation.IsNil)
        {
            throw new InvalidDataException();
        }

        var block = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress);
        var offset = checked((int)resource.Offset);
        var length = BinaryPrimitives.ReadInt32LittleEndian(block.GetContent(offset, sizeof(int)).AsSpan());
        var data = block.GetContent(offset + sizeof(int), length);
        resources.Add(reader.GetString(resource.Name), new
        {
            length,
            attributes = resource.Attributes.ToString(),
            sha256 = Hex(SHA256.HashData(data.AsSpan()))
        });
    }

    var issues = new List<string>();
    var pdbBytes = File.ReadAllBytes(pdbPath);
    using var symbols = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdbBytes, writable: false));
    var symbolReader = symbols.GetMetadataReader();
    var header = symbolReader.DebugMetadataHeader!;
    var pdbId = new BlobContentId(header.Id);
    var entries = pe.ReadDebugDirectory();
    var codeViews = entries.Where(entry => entry.Type == DebugDirectoryEntryType.CodeView).ToArray();
    string? codeViewPath = null;
    if (codeViews.Length != 1)
    {
        issues.Add("dll.codeView.entry");
    }
    else
    {
        var entry = codeViews[0];
        var codeView = pe.ReadCodeViewDebugDirectoryData(entry);
        if (!MatchesCodeView(entry, codeView, pdbId))
        {
            issues.Add("dll.codeView.pdbId");
        }

        codeViewPath = codeView.Path;
        if (!SafeCodeView(codeViewPath, assemblyName))
        {
            issues.Add("dll.codeView.path");
            codeViewPath = null;
        }
    }

    if (!MatchesPdbChecksum(pe, header, pdbBytes))
    {
        issues.Add("dll.pdbChecksum");
    }

    var sourceLinkKind = new Guid("cc110556-a091-4d38-9fec-25ab9a351a6a");
    var embeddedSourceKind = new Guid("0e8a571b-6926-466e-b4ad-8ab04611f5fe");
    var sourceLinks = symbolReader.GetCustomDebugInformation(EntityHandle.ModuleDefinition)
        .Select(symbolReader.GetCustomDebugInformation)
        .Where(attribute => symbolReader.GetGuid(attribute.Kind) == sourceLinkKind).ToArray();
    var mappings = new SortedDictionary<string, string>(StringComparer.Ordinal);
    if (sourceLinks.Length != 1)
    {
        issues.Add("pdb.sourceLink.entry");
    }
    else
    {
        using var urls = JsonDocument.Parse(symbolReader.GetBlobBytes(sourceLinks[0].Value));
        var root = urls.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1 ||
            !root.TryGetProperty("documents", out var map) || map.ValueKind != JsonValueKind.Object)
        {
            issues.Add("pdb.sourceLink.format");
        }
        else
        {
            var index = 0;
            foreach (var mapping in map.EnumerateObject())
            {
                index++;
                var key = mapping.Name;
                var pattern = key.EndsWith('*');
                var path = key.EndsWith("/*", StringComparison.Ordinal) ? key[..^2] : pattern ? key[..^1] : key;
                if (!(key is "/_/*" or "/_/src/*" ||
                      path.StartsWith("/_/src/", StringComparison.Ordinal) && SafePath(path)))
                {
                    issues.Add($"pdb.sourceLink.key[{index}]");
                    continue;
                }

                var url = mapping.Value.ValueKind == JsonValueKind.String ? mapping.Value.GetString()! : "";
                const string github = @"\Ahttps://raw\.githubusercontent\.com/dusdong/aspnetboilerplate/[a-f0-9]{40}/";
                var suffixPattern = pattern ? @"(?:[A-Za-z0-9_./%~-]*/)?\*\z" : @"[A-Za-z0-9_./%~-]+\z";
                if (!Regex.IsMatch(url, github + suffixPattern, RegexOptions.CultureInvariant))
                {
                    issues.Add($"pdb.sourceLink.url[{index}]");
                    continue;
                }

                if (!mappings.TryAdd(key, url))
                {
                    issues.Add($"pdb.sourceLink.duplicate[{index}]");
                }
            }
        }
    }

    var row = 0;
    var documents = symbolReader.Documents.Select(handle =>
    {
        row++;
        var document = symbolReader.GetDocument(handle);
        var name = symbolReader.GetString(document.Name);
        var generated = name.StartsWith($"/_generated/{assemblyName}/", StringComparison.Ordinal);
        var safeName = (name.StartsWith("/_/src/", StringComparison.Ordinal) || generated) && SafePath(name);
        if (!safeName)
        {
            issues.Add($"pdb.documents[{row}].name");
        }

        var algorithm = symbolReader.GetGuid(document.HashAlgorithm) switch
        {
            var guid when guid == new Guid("ff1816ec-aa5e-4d10-87f7-6f4963833460") => "sha1",
            var guid when guid == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") => "sha256",
            _ => null
        };
        var hash = symbolReader.GetBlobBytes(document.Hash);
        if (algorithm is null || hash.Length != (algorithm == "sha1" ? 20 : 32))
        {
            issues.Add($"pdb.documents[{row}].hash");
        }

        var embeddedRecords = symbolReader.GetCustomDebugInformation(handle).Select(symbolReader.GetCustomDebugInformation)
            .Where(attribute => symbolReader.GetGuid(attribute.Kind) == embeddedSourceKind).ToArray();
        if (embeddedRecords.Length > 0)
        {
            if (embeddedRecords.Length != 1 || algorithm is null ||
                !VerifyEmbedded(symbolReader.GetBlobBytes(embeddedRecords[0].Value), algorithm, hash))
            {
                issues.Add($"pdb.documents[{row}].embedded");
            }
        }
        else if (generated)
        {
            issues.Add($"pdb.documents[{row}].generated");
        }

        return new { row, name = safeName ? name : null, algorithm, hash = Hex(hash), embedded = embeddedRecords.Length > 0, generated };
    }).ToArray();

    Console.WriteLine(JsonSerializer.Serialize(new
    {
        assembly = new
        {
            name = assemblyName,
            version = assembly.Version.ToString(),
            culture = assembly.Culture.IsNil ? "neutral" : reader.GetString(assembly.Culture),
            publicKeyToken = publicKey.Length == 0 ? null : Hex(SHA1.HashData(publicKey)[^8..].Reverse().ToArray())
        },
        target = framework,
        manifestResources = resources,
        pdb = new { Path = codeViewPath, pdbId.Guid, pdbId.Stamp },
        sourceLink = new { documents = mappings },
        documents,
        issues
    }));
}

static bool MatchesCodeView(DebugDirectoryEntry entry, CodeViewDebugDirectoryData data, BlobContentId id) =>
    entry.IsPortableCodeView && data.Guid == id.Guid && entry.Stamp == id.Stamp && data.Age == 1;

static bool MatchesPdbChecksum(PEReader pe, DebugMetadataHeader header, byte[] pdbBytes)
{
    var entries = pe.ReadDebugDirectory().Where(entry => entry.Type == DebugDirectoryEntryType.PdbChecksum).ToArray();
    if (entries.Length != 1)
    {
        return false;
    }

    var checksum = pe.ReadPdbChecksumDebugDirectoryData(entries[0]);
    // 确定性 Portable PDB 的 PE 校验和覆盖 ID 字段清零时的整个 PDB。
    var id = pdbBytes.AsSpan(header.IdStartOffset, header.Id.Length);
    id.Clear();
    var matches = checksum.AlgorithmName == "SHA256" &&
                  SHA256.HashData(pdbBytes).AsSpan().SequenceEqual(checksum.Checksum.AsSpan());
    header.Id.AsSpan().CopyTo(id);
    return matches;
}

static bool SafeCodeView(string path, string assemblyName)
{
    var file = assemblyName + ".pdb";
    return SafePath(path) &&
           (path == file || path == $"/_generated/{assemblyName}/{file}" ||
            path.StartsWith("/_/", StringComparison.Ordinal) && path.EndsWith("/" + file, StringComparison.Ordinal));
}

static bool SafePath(string path) =>
    path.TrimStart('/').Split('/').All(segment =>
        segment is not ("." or "..") && Regex.IsMatch(segment, @"\A[A-Za-z0-9._ -]+\z", RegexOptions.CultureInvariant));

static bool VerifyEmbedded(byte[] blob, string algorithm, byte[] expected)
{
    const int maxBytes = 16 * 1024 * 1024;
    if (blob.Length < sizeof(int))
    {
        return false;
    }

    var length = BinaryPrimitives.ReadInt32LittleEndian(blob);
    if (length < 0 || length > maxBytes || blob.Length > maxBytes + sizeof(int))
    {
        return false;
    }

    var source = blob.AsSpan(sizeof(int));
    if (length != 0)
    {
        var expanded = new byte[length];
        try
        {
            using var compressed = new MemoryStream(blob, sizeof(int), source.Length, writable: false);
            using var inflater = new DeflateStream(compressed, CompressionMode.Decompress);
            inflater.ReadExactly(expanded);
            if (inflater.ReadByte() != -1)
            {
                return false;
            }
        }
        catch (IOException)
        {
            return false;
        }

        source = expanded;
    }

    var actual = algorithm == "sha1" ? SHA1.HashData(source) : SHA256.HashData(source);
    return actual.AsSpan().SequenceEqual(expected);
}

static string Hex(ReadOnlySpan<byte> hash) => Convert.ToHexStringLower(hash);
