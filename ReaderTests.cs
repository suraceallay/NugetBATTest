using NuGetPackageBAT.Tests.Helpers;

namespace PackageAudit.Tests
{

    [TestClass]
    public class ReaderTests
    {
        private (string Path, string Version, string Copyright) GetPacakageInfo()
        {
            TestPathsConfig config = TestPathsLoader.Load();

            string filePath = config.FilePath;
            string version = config.Version;
            string copyright = config.Copyright;


            string targetFolder = Directory.Exists(filePath)
                ? filePath
                : Path.GetDirectoryName(filePath) ?? string.Empty;

            if (string.IsNullOrWhiteSpace(targetFolder) || !Directory.Exists(targetFolder))
            {
                throw new DirectoryNotFoundException($"Folder does not exist for path '{filePath}'.");
            }

            return (targetFolder, version, copyright);
        }


        private void VerifyPackageFile(string requiredFileName)
        {
            // Arrange
            string existingFolder = GetPacakageInfo().Path;

            // Act
            List<string> missingFiles =
                PackageArtifactHelper.FindMissingFiles(
                    existingFolder,
                    requiredFileName,
                    out List<string> notArchives);

            // Assert
            Assert.AreEqual(
                0,
                missingFiles.Count + notArchives.Count,
                $"Missing {requiredFileName} ({missingFiles.Count}):" +
                $"{Environment.NewLine}{string.Join(Environment.NewLine, missingFiles)}" +
                $"{Environment.NewLine}" +
                $"Could not unzip ({notArchives.Count}):" +
                $"{Environment.NewLine}{string.Join(Environment.NewLine, notArchives)}");
        }

        //********************* NuGet Package Artifact Checks (BAT 1) *************************//

        [TestMethod]
        public void Package_README_Presence()
        {
            VerifyPackageFile("README.md");
        }

        [TestMethod]
        public void Package_Signature_Presence()
        {
            VerifyPackageFile(".signature.p7s");
        }

        [TestMethod]
        public void Package_License_Presence()
        {
            VerifyPackageFile("license.txt");
        }

        [TestMethod]
        public void Package_Icon_Presence()
        {
            VerifyPackageFile("icon.png");
        }

        //************************** DLL Properties & Authenticode Checks (BAT 2) ***************//

        private static string FormatFailures(string checkName, List<string> errors) =>
            $"DLL {checkName} Validation Failed ({errors.Count}):{Environment.NewLine}{string.Join(Environment.NewLine, errors)}";

        [TestMethod]
        public void Package_DLL_FileVersion_Validation()
        {
            //Arrange 
            var info = GetPacakageInfo();

            //Act
            List<string> errors = 
                PackageDllMetadataHelper.RunCheck(
                info.Path,
                info.Copyright,
                info.Version,
                ctx =>
                {
                    string actual = ctx.VersionInfo.FileVersion ?? "";
                    if (string.IsNullOrWhiteSpace(actual))
                        return "Missing File Version.";

                    if (!string.Equals(ctx.ExpectedVersion, actual, StringComparison.OrdinalIgnoreCase))
                        return $"File Version mismatch. Expected: {ctx.ExpectedVersion}, Actual: {actual}";

                    return null;
                });

            //Assert
            Assert.AreEqual(0, errors.Count, FormatFailures("File Version", errors));
        }

        [TestMethod]
        public void Package_DLL_ProductName_Validation()
        {
            //Arrange
            var info = GetPacakageInfo();

            //Act
            List<string> errors = PackageDllMetadataHelper.RunCheck(
                info.Path,
                info.Copyright,
                info.Version,
                ctx =>
                {
                    string actual = ctx.VersionInfo.ProductName ?? "";
                    if (string.IsNullOrWhiteSpace(actual))
                        return "Missing Product Name.";

                    if (!string.Equals(actual, ctx.ExpectedProductName, StringComparison.OrdinalIgnoreCase))
                        return $"Product Name mismatch. Expected: {ctx.ExpectedProductName}, Actual: {actual}";

                    return null;
                });

            //Assert
            Assert.AreEqual(0, errors.Count, FormatFailures("Product Name", errors));
        }

        [TestMethod]
        public void Package_DLL_ProductVersion_Validation()
        {
            //Arrange
            var info = GetPacakageInfo();

            //Act
            List<string> errors = PackageDllMetadataHelper.RunCheck(
                info.Path,
                info.Copyright,
                info.Version,
                ctx =>
                {
                    string actual = ctx.VersionInfo.ProductVersion ?? "";
                    if (string.IsNullOrWhiteSpace(actual))
                        return "Missing Product Version.";

                    if (!actual.StartsWith(ctx.ExpectedVersion, StringComparison.OrdinalIgnoreCase))
                        return $"Product Version '{actual}' does not start with expected version '{ctx.ExpectedVersion}'.";

                    return null;
                });

            //Assert
            Assert.AreEqual(0, errors.Count, FormatFailures("Product Version", errors));
        }

        [TestMethod]
        public void Package_DLL_Copyright_Validation()
        {
            //Arrange
            var info = GetPacakageInfo();

           //Act
            List<string> errors = PackageDllMetadataHelper.RunCheck(
                info.Path,
                info.Copyright,
                info.Version,
                ctx =>
                {
                    string actual = ctx.VersionInfo.LegalCopyright ?? "";
                    if (string.IsNullOrWhiteSpace(actual))
                        return "Missing copyright.";

                    if (!string.Equals(actual, ctx.ExpectedCopyright, StringComparison.Ordinal))
                        return $"Copyright mismatch. Expected: {ctx.ExpectedCopyright}, Actual: {actual}";

                    return null;
                });
            
            //Assert
            Assert.AreEqual(0, errors.Count, FormatFailures("Copyright", errors));
        }


        [TestMethod]
        public void Package_SBOM_Presence()
        {
            // Arrange
            var info = GetPacakageInfo();


            // Act
            Dictionary<string, bool> sbomResults = new Dictionary<string, bool>();
            foreach (string path in Directory.EnumerateFileSystemEntries(info.Path))
            {
                if (Directory.Exists(path))
                {
                    bool hasSbom = Directory
                        .EnumerateDirectories(path, "sbom", SearchOption.AllDirectories)
                        .Any(sbomDir => Directory
                            .EnumerateFiles(sbomDir, "bom.cdx*", SearchOption.AllDirectories)
                            .Any());

                    sbomResults.Add(path, hasSbom);
                }
            }
            // Assert
            foreach (var item in sbomResults)
            {
                Assert.IsTrue(
                    item.Value,
                    $"Missing sbom/bom.cdx in package: {Path.GetFileName(item.Key)}");
            }
        }

    }
}
