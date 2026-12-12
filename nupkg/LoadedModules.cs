using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;

internal static class LoadedModules
{
    [ModuleInitializer]
    internal static void Observe()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            var modules = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name is "Abp.Serilog" or "Abp.OpenTelemetry")
                .ToDictionary(a => a.GetName().Name!, Hash);
            File.WriteAllText("loaded.json", JsonSerializer.Serialize(modules));
        };
    }

    private static string Hash(Assembly assembly)
    {
        if (assembly.GetName().Version != new Version(1, 0, 0, 0))
            throw new InvalidDataException(assembly.FullName);
        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location)));
    }
}
