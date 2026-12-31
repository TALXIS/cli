using System.IO.Compression;
using System.Xml.Linq;

namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>A connection reference a solution in the package declares.</summary>
internal sealed record PackageConnectionReference(string LogicalName, string? ConnectorId);

/// <summary>What a solution in the package declares that deployment settings can fill in.</summary>
internal sealed record PackageSolution(
    string UniqueName,
    IReadOnlyList<PackageConnectionReference> ConnectionReferences,
    IReadOnlyList<string> EnvironmentVariables);

/// <summary>
/// Reads the solutions and the deployment settings files of a deployable package, which is
/// an archive or the package assembly with its assets folder beside it.
/// </summary>
internal static class DeployablePackageReader
{
    private const string SettingsFolder = "DeploymentSettings";

    /// <summary>The content of <c>DeploymentSettings/&lt;name&gt;.json</c> in the package.</summary>
    /// <exception cref="ArgumentException">The package has no such file, or several.</exception>
    public static string ReadSettings(string packagePath, string name)
    {
        var files = ReadFiles(packagePath, IsSettingsFile);
        var matches = files
            .Where(f => string.Equals(Path.GetFileNameWithoutExtension(f.Path), name.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 1)
        {
            using var reader = new StreamReader(new MemoryStream(matches[0].Content));
            return reader.ReadToEnd();
        }

        var available = files.Select(f => Path.GetFileNameWithoutExtension(f.Path)).Order(StringComparer.OrdinalIgnoreCase).ToList();
        throw new ArgumentException(matches.Count > 1
            ? $"The package has {matches.Count} deployment settings files named '{name}'."
            : $"The package has no deployment settings named '{name}'. " + (available.Count == 0
                ? $"It has no {SettingsFolder}/<name>.json at all."
                : $"It has: {string.Join(", ", available)}."));
    }

    /// <summary>The solutions in the package, data packages and other archives left out.</summary>
    public static IReadOnlyList<PackageSolution> ReadSolutions(string packagePath)
        => ReadFiles(packagePath, path => path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            .Select(f => TryReadSolution(f.Content))
            .OfType<PackageSolution>()
            .ToList();

    private static PackageSolution? TryReadSolution(byte[] content)
    {
        using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);

        var uniqueName = Load(archive, "solution.xml")?.Root?.Element("SolutionManifest")?.Element("UniqueName")?.Value.Trim();
        if (string.IsNullOrEmpty(uniqueName))
            return null;

        var references = Load(archive, "customizations.xml")?.Descendants("connectionreference")
            .Select(e => new PackageConnectionReference(
                e.Attribute("connectionreferencelogicalname")?.Value ?? string.Empty,
                e.Element("connectorid")?.Value.Trim()))
            .Where(r => r.LogicalName.Length > 0)
            .ToList() ?? [];

        // environmentvariabledefinitions/<schema name>/environmentvariabledefinition.xml
        var variables = archive.Entries
            .Select(e => Normalize(e.FullName).Split('/'))
            .Where(p => p.Length == 3
                && string.Equals(p[0], "environmentvariabledefinitions", StringComparison.OrdinalIgnoreCase)
                && string.Equals(p[2], "environmentvariabledefinition.xml", StringComparison.OrdinalIgnoreCase))
            .Select(p => p[1])
            .ToList();

        return new PackageSolution(uniqueName, references, variables);
    }

    private static XDocument? Load(ZipArchive archive, string name)
    {
        var entry = archive.Entries.FirstOrDefault(e => string.Equals(e.FullName, name, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
            return null;

        using var stream = entry.Open();
        return XDocument.Load(stream);
    }

    private static bool IsSettingsFile(string path)
    {
        var parts = path.Split('/');
        return parts.Length >= 2
            && string.Equals(parts[^2], SettingsFolder, StringComparison.OrdinalIgnoreCase)
            && parts[^1].EndsWith(".json", StringComparison.OrdinalIgnoreCase);
    }

    private static List<(string Path, byte[] Content)> ReadFiles(string packagePath, Func<string, bool> wanted)
    {
        if (packagePath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(packagePath))!;
            return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Select(file => (Full: file, Path: Normalize(Path.GetRelativePath(folder, file))))
                .Where(f => wanted(f.Path))
                .Select(f => (f.Path, File.ReadAllBytes(f.Full)))
                .ToList();
        }

        using var archive = ZipFile.OpenRead(packagePath);
        return archive.Entries
            .Select(e => (Entry: e, Path: Normalize(e.FullName)))
            .Where(e => wanted(e.Path))
            .Select(e => (e.Path, ReadAll(e.Entry)))
            .ToList();
    }

    private static byte[] ReadAll(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    // Packages built on Windows can use backslashes.
    private static string Normalize(string path) => path.Replace('\\', '/');
}
