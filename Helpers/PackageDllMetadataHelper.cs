using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace NuGetPackageBAT.Tests.Helpers
{ 
    /// <summary>
    /// Contains package and DLL context used by a DLL metadata validation callback.
    /// </summary>
    /// <param name="PackageName">The package directory or archive name.</param>
    /// <param name="DllName">The DLL file name.</param>
    /// <param name="DllPath">The extracted or source DLL path.</param>
    /// <param name="ExpectedProductName">The expected DLL product name.</param>
    /// <param name="ExpectedVersion">The expected package version.</param>
    /// <param name="ExpectedCopyright">The expected copyright text.</param>
    /// <param name="VersionInfo">The version metadata read from the DLL.</param>
    public sealed record DllAuditContext(
        string PackageName,
        string DllName,
        string DllPath,
        string ExpectedProductName,
        string ExpectedVersion,
        string ExpectedCopyright,
        FileVersionInfo VersionInfo);

    /// <summary>
    /// Extracts packages as needed and validates metadata from DLL files.
    /// </summary>
    public static class PackageDllMetadataHelper
    {
        /// <summary>
        /// Runs a DLL metadata validation callback for every eligible DLL in the packages.
        /// </summary>
        /// <param name="existingFolder">The folder containing package directories or archives.</param>
        /// <param name="expectedCopyright">The expected DLL copyright text.</param>
        /// <param name="expectedVersion">The expected package and DLL version.</param>
        /// <param name="check">A callback that returns an error message when validation fails.</param>
        /// <returns>Metadata read, extraction, and validation errors.</returns>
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


        public static List<string> ValidateDigitalSignature(
            string existingFolder,
            string expectedSignature)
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

                    var dllFiles = Directory.GetFiles(
                        folderToCheck,
                        "*.dll",
                        SearchOption.AllDirectories);

                    if (dllFiles.Length == 0)
                    {
                        errors.Add($"{packageName}: No DLL files found.");
                        continue;
                    }

                    foreach (string dllPath in dllFiles)
                    {
                        string dllName = Path.GetFileName(dllPath);

                        try
                        {
                            using (X509Certificate certificate =
                                X509Certificate.CreateFromSignedFile(dllPath))
                            using (X509Certificate2 certificate2 =
                                new X509Certificate2(certificate))
                            {
                                string actualSignature = certificate2.GetNameInfo(
                                    X509NameType.SimpleName,
                                    forIssuer: false);

                                if (!string.Equals(
                                    actualSignature,
                                    expectedSignature,
                                    StringComparison.OrdinalIgnoreCase))
                                {
                                    errors.Add(
                                        $"{packageName} | {dllName}: " +
                                        $"Digital signature mismatch. " +
                                        $"Expected: {expectedSignature}, " +
                                        $"Actual: {actualSignature}");
                                }
                            }
                        }
                        catch (CryptographicException)
                        {
                            errors.Add(
                                $"{packageName} | {dllName}: Missing digital signature or invalid certificate.");
                        }
                        catch (Exception ex)
                        {
                            errors.Add(
                                $"{packageName} | {dllName}: Could not read digital signature. {ex.Message}");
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