using System.Diagnostics;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace NuGetPackageBAT.Tests.Helpers
{ 
    public sealed record DllAuditContext(
        string PackageName,
        string DllName,
        string DllPath,
        string ExpectedProductName,
        string ExpectedVersion,
        string ExpectedCopyright,
        FileVersionInfo VersionInfo);

    public static class PackageDllMetadataHelper
    {
        public static List<string> RunCheck(
            string existingFolder,
            string expectedCopyright,
            string expectedVersion,
            Func<DllAuditContext, string?> check)
        {
            string tempRoot = Path.Combine(
                Path.GetTempPath(),
                "pkg_dll_" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(tempRoot);
            var errors = new List<string>();

            try
            {
                foreach (string path in Directory.EnumerateFileSystemEntries(existingFolder))
                {
                    string packageName = Path.GetFileName(path);
                    string folderToCheck;

                    if (Directory.Exists(path))
                    {
                        folderToCheck = path;
                    }
                    else
                    {
                        folderToCheck = Path.Combine(tempRoot, packageName);

                        try
                        {
                            ZipFile.ExtractToDirectory(path, folderToCheck);
                        }
                        catch (InvalidDataException)
                        {
                            errors.Add($"{packageName}: Not a valid ZIP archive.");
                            continue;
                        }
                    }

                    string expectedProductName = Regex.Replace(packageName, @"\.\d+.*$", "");

                    var dllFiles = Directory.GetFiles(
                        folderToCheck,
                        "*.dll",
                        SearchOption.AllDirectories);

                    foreach (string dllPath in dllFiles)
                    {
                        string dllName = Path.GetFileName(dllPath);

                        if (dllName.EndsWith(".DesignTools.dll", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        try
                        {
                            FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(dllPath);
                            var context = new DllAuditContext(
                                packageName,
                                dllName,
                                dllPath,
                                expectedProductName,
                                expectedVersion,
                                expectedCopyright,
                                versionInfo);

                            string? error = check(context);
                            if (!string.IsNullOrWhiteSpace(error))
                            {
                                errors.Add($"{packageName} | {dllName}: {error}");
                            }
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"{packageName} | {dllName}: Could not read metadata. {ex.Message}");
                        }
                    }
                }

                return errors;
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
        }
    }
}