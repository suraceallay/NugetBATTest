using NuGetPackageBAT.Tests.Helpers;

namespace PackageAudit.Tests
{

    /// <summary>
    /// Contains build acceptance tests for NuGet package artifacts and DLL metadata.
    /// </summary>
    [TestClass]
    public class ReaderTests
    {
        /// <summary>
        /// Loads the test configuration and resolves the package folder to inspect.
        /// </summary>
        private (string Path, string Version, string Copyright, string DigitalSignature) GetPacakageInfo()
        {
            TestPathsConfig config = TestPathsLoader.Load();

            string filePath = config.FilePath;
            string version = config.Version;
            string copyright = config.Copyright;
            string digitalSignature = config.DigitalSignature;

            string targetFolder = Directory.Exists(filePath)
                ? filePath
                : Path.GetDirectoryName(filePath) ?? string.Empty;

            if (string.IsNullOrWhiteSpace(targetFolder) || !Directory.Exists(targetFolder))
            {
                throw new DirectoryNotFoundException($"Folder does not exist for path '{filePath}'.");
            }

            return (targetFolder, version, copyright, digitalSignature);
        }


        /// <summary>
        /// Verifies that a required file exists in every package folder or archive.
        /// </summary>
        /// <param name="requiredFileName">The file name to search for.</param>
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

        /// <summary>Verifies that every package contains a README.md file.</summary>
        [TestMethod]
        public void Package_README_Presence()
        {
            VerifyPackageFile("README.md");
        }

        /// <summary>Verifies that every package contains a .signature.p7s file.</summary>
        [TestMethod]
        public void Package_Signature_Presence()
        {
            VerifyPackageFile(".signature.p7s");
        }

        /// <summary>Verifies that every package contains a license.txt file.</summary>
        [TestMethod]
        public void Package_License_Presence()
        {
            VerifyPackageFile("license.txt");
        }

        [TestMethod]
        public void Package_DLL_Presence()
        {
            VerifyPackageFile("*.dll");
        }

        /// <summary>Verifies that every package contains an icon.png file.</summary>
        [TestMethod]
        public void Package_Icon_Presence()
        {
            VerifyPackageFile("icon.png");
        }

        //************************** DLL Properties & Authenticode Checks (BAT 2) ***************//

        /// <summary>
        /// Formats validation failures into a readable assertion message.
        /// </summary>
        /// <param name="checkName">The DLL metadata property being validated.</param>
        /// <param name="errors">The validation errors found.</param>
        private static string FormatFailures(string checkName, List<string> errors) =>
            $"DLL {checkName} Validation Failed ({errors.Count}):{Environment.NewLine}{string.Join(Environment.NewLine, errors)}";

        /// <summary>Verifies that DLL file versions match the expected package version.</summary>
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

        /// <summary>Verifies that DLL product names match their package names.</summary>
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

        /// <summary>Verifies that DLL product versions start with the expected package version.</summary>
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

        /// <summary>Verifies that DLL copyright values match the configured copyright text.</summary>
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
        /// <summary>Verifies that DLL digital signature values match the configured signature text.</summary>
        [TestMethod]
        public void Package_DLL_DigitalSignature_Validation()
        {
            // Arrange
            var info = GetPacakageInfo();

            // Act
            List<string> errors =
                PackageDllMetadataHelper.ValidateDigitalSignature(
                    info.Path,
                    info.DigitalSignature);

            // Assert
            Assert.AreEqual(
                0,
                errors.Count,
                FormatFailures("Digital Signature", errors));
        }



        /// <summary>Verifies that each package directory contains a CycloneDX SBOM file.</summary>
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
