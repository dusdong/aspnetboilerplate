using System.Buffers.Binary;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var (dllPath, pdbPath) = (args[0], args[1]);
using var pe = new PEReader(File.OpenRead(dllPath));
var reader = pe.GetMetadataReader();
var assembly = reader.GetAssemblyDefinition();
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
Check(targetValue.ReadUInt16() == 1, "TargetFrameworkAttribute 编码不符");
var framework = targetValue.ReadSerializedString();

var resources = new SortedDictionary<string, object>(StringComparer.Ordinal);
foreach (var handle in reader.ManifestResources)
{
    var resource = reader.GetManifestResource(handle);
    Check(resource.Implementation.IsNil, "发现外部清单资源");
    var block = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress);
    var offset = checked((int)resource.Offset);
    var length = BinaryPrimitives.ReadInt32LittleEndian(block.GetContent(offset, sizeof(int)).AsSpan());
    var data = block.GetContent(offset + sizeof(int), length);
    resources.Add(reader.GetString(resource.Name), new { length, attributes = resource.Attributes.ToString(),
        sha256 = Hex(SHA256.HashData(data.AsSpan())) });
}

using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
var symbolReader = symbols.GetMetadataReader();
var pdbId = new BlobContentId(symbolReader.DebugMetadataHeader!.Id);
var link = pe.ReadDebugDirectory().Single(entry => entry.Type == DebugDirectoryEntryType.CodeView);
var codeView = pe.ReadCodeViewDebugDirectoryData(link);
Check(codeView.Guid == pdbId.Guid && link.Stamp == pdbId.Stamp && codeView.Age == 1, "DLL 与 Portable PDB 的签名不符");
var sourceLinkKind = new Guid("cc110556-a091-4d38-9fec-25ab9a351a6a");
var embeddedSourceKind = new Guid("0e8a571b-6926-466e-b4ad-8ab04611f5fe");
var sourceLink = symbolReader.CustomDebugInformation.Select(symbolReader.GetCustomDebugInformation)
    .Single(attribute => symbolReader.GetGuid(attribute.Kind) == sourceLinkKind);
using var urls = JsonDocument.Parse(symbolReader.GetBlobBytes(sourceLink.Value));
var documents = symbolReader.Documents.Select(handle =>
{
    var document = symbolReader.GetDocument(handle);
    var embedded = symbolReader.GetCustomDebugInformation(handle).Select(symbolReader.GetCustomDebugInformation)
        .Any(attribute => symbolReader.GetGuid(attribute.Kind) == embeddedSourceKind);
    return new { name = symbolReader.GetString(document.Name), hash = Hex(symbolReader.GetBlobBytes(document.Hash)), embedded };
}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new
{
    assembly = new
    {
        name = reader.GetString(assembly.Name),
        version = assembly.Version.ToString(),
        culture = assembly.Culture.IsNil ? "neutral" : reader.GetString(assembly.Culture),
        publicKeyToken = publicKey.Length == 0 ? null : Hex(SHA1.HashData(publicKey)[^8..].Reverse().ToArray())
    },
    target = framework,
    manifestResources = resources,
    pdb = new { codeView.Path, pdbId.Guid, pdbId.Stamp },
    sourceLink = urls.RootElement,
    documents
}));

static string Hex(ReadOnlySpan<byte> hash) => Convert.ToHexStringLower(hash);

static void Check(bool condition, string reason)
{
    if (!condition)
    {
        throw new InvalidDataException(reason);
    }
}
