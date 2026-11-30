using System.Xml.Linq;

namespace PackageAudit.Tests;

public record PackageInfo(string Package, string? Version);

public static class CsprojPackageReader
{
    public static IReadOnlyList<PackageInfo> ReadAll(string folder)
    {
        var results = new List<PackageInfo>();

        foreach (var file in Directory.EnumerateFiles(folder, "*Explorer.csproj", SearchOption.AllDirectories))
        {
            var doc = XDocument.Load(file);
            foreach (var node in doc.Descendants("PackageReference"))
            {
                var name = (string?)node.Attribute("Include");
                var version = (string?)node.Attribute("Version");

                if (name is null) continue;

                results.Add(new PackageInfo(name, version));
            }
        }

        return results;
    }
}