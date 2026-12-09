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
        private (
            string Path, 
            string Version, 
            string Copyright, 
            string DigitalSignature,
            string Authors, 
            string Owners, 
            bool  RequireLicenseAcceptence,
            string LicenseUrl
            ) GetPackageInfo()
        {
            TestPathsConfig config = TestPathsLoader.Load();

            string filePath = config.FilePath;
            string version = config.Version;
            string copyright = config.Copyright;
            string digitalSignature = config.DigitalSignature;
            string authors = config.Authors;
            string owners = config.Owners;
            bool requireLicenseAcceptence = config.RequireLicenseAcceptance;
            string licenseUrl = config.LicenseUrl;
            string targetFolder = Directory.Exists(filePath)
                ? filePath
                : Path.GetDirectoryName(filePath) ?? string.Empty;

            if (string.IsNullOrWhiteSpace(targetFolder) || !Directory.Exists(targetFolder))
            {
                throw new DirectoryNotFoundException($"Folder does not exist for path '{filePath}'.");
            }

            return (targetFolder, version, copyright, digitalSignature,  authors, owners, requireLicenseAcceptence, licenseUrl);
        }


        /// <summary>
        /// Verifies that a required file exists in every package folder or archive.
        /// </summary>
        /// <param name="requiredFileName">The file name to search for.</param>
        private void VerifyPackageFile(string requiredFileName)
        {
            // Arrange
            string existingFolder = GetPackageInfo().Path;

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
        public void Package_README_File_Presence()
        {
            VerifyPackageFile("README.md");
        }

        /// <summary>Verifies that every package contains a .signature.p7s file.</summary>
        [TestMethod]
        public void Package_Signature_File_Presence()
        {
            VerifyPackageFile(".signature.p7s");
        }

        /// <summary>Verifies that every package contains a license.txt file.</summary>
        [TestMethod]
        public void Package_License_File_Presence()
        {
            VerifyPackageFile("license.txt");
        }
        /// <summary>Verifies that every package contains a *.dll file.</summary>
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
            $"{checkName} Validation Failed ({errors.Count}):{Environment.NewLine}{string.Join(Environment.NewLine, errors)}";

        /// <summary>Verifies that DLL file versions match the expected package version.</summary>
        [TestMethod]
        public void Valid_DLL_FileVersion_Presence()
        {
            //Arrange 
            var info = GetPackageInfo();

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
        public void Valid_DLL_ProductName_Presence()
        {
            //Arrange
            var info = GetPackageInfo();

            //Act
            List<string> errors = PackageDllMetadataHelper.RunCheck(
                info.Path,
                info.Copyright,
                info.Version,
                ctx =>
                {
                    string actualProductName = ctx.VersionInfo.ProductName ?? "";

                    string expectedProductName = ctx.ExpectedProductName;


                    if (string.IsNullOrWhiteSpace(actualProductName))
                        return "Missing Product Name.";

                    if (expectedProductName.EndsWith(".Cn", StringComparison.OrdinalIgnoreCase) ||
                    expectedProductName.EndsWith(".Jp", StringComparison.OrdinalIgnoreCase))
                    {
                        expectedProductName = expectedProductName[..^3]; 
                    }
                    if (!actualProductName.Contains(expectedProductName, StringComparison.OrdinalIgnoreCase))
                        return $"Product Name mismatch. Expected: {expectedProductName}*, Actual: {actualProductName}";

                    return null;
                });

            //Assert
            Assert.AreEqual(0, errors.Count, FormatFailures("Product Name", errors));
        }

        /// <summary>Verifies that DLL product versions start with the expected package version.</summary>
        [TestMethod]
        public void Valid_DLL_Product_Version_Presence()
        {
            //Arrange
            var info = GetPackageInfo();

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
        public void Valid_DLL_Copyright_Presence()
        {
            //Arrange
            var info = GetPackageInfo();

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
        public void Valid_DLL_DigitalSignature_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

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
        /// 
        [TestMethod]
        public void Valid_SBOM_File_Presence()
        {
            // Arrange
            var info = GetPackageInfo();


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


        //************************** nuspec properties Checks (BAT 3) ************************************/
        [TestMethod]
        public void Package_Id_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {
                    if (string.IsNullOrWhiteSpace(nuspec.Id))
                        return "Missing Package ID.";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package ID", errors));
        }

        [TestMethod]
        public void Valid_Package_Version_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {
                    
                    if (string.IsNullOrWhiteSpace(nuspec.Version))
                        return "Missing Package Version.";

                    if (!string.Equals(nuspec.Version, info.Version, StringComparison.Ordinal))
                        return $"Version Missmatch, Expected: {info.Version}, Actual: {nuspec.Version}";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package Version", errors));
        }
        [TestMethod]
        public void Valid_Owner_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {
                    
                    if (string.IsNullOrWhiteSpace(nuspec.Owners))
                        return "Missing Owner.";

                    if (!string.Equals(nuspec.Owners, info.Owners, StringComparison.Ordinal))
                        return $"Owners Missmatch, Expected: {info.Owners}, Actual: {nuspec.Owners}";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package Owners", errors));
        }
        [TestMethod]
        public void Valid_Author_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {

                    if (string.IsNullOrWhiteSpace(nuspec.Authors))
                        return "Missing Package Authors.";

                    if (!string.Equals(nuspec.Authors, info.Authors, StringComparison.Ordinal))
                        return $"Authors Missmatch, Expected: {info.Authors}, Actual: {nuspec.Authors}";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package Authors", errors));
        }

        [TestMethod]
        public void Valid_Required_license_Acceptance_Set()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {

                    if (nuspec.RequireLicenseAcceptance == null)
                        return "Bool require license acceptance not set.";
                  
                    if (!bool.Equals(nuspec.RequireLicenseAcceptance, info.RequireLicenseAcceptence))
                        return $"RequireLicenseAcceptance Missmatch, Expected: {info.RequireLicenseAcceptence}, Actual: {nuspec.RequireLicenseAcceptance}";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package Licence Acceptance", errors));
        }

        [TestMethod]
        public void Valid_License_File_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {

                    if (nuspec.LicenseFile == null)
                        return "Missing License";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package File", errors));
        }


        [TestMethod]
        public void Valid_License_Url_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {

                    if (nuspec.LicenseUrl == null)
                        return "Missing License Url";

                    if (!bool.Equals(nuspec.LicenseUrl, info.LicenseUrl))
                        return $"License Url Missmatch, Expected: {info.LicenseUrl}, Actual: {nuspec.LicenseUrl}";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package Licence Acceptance", errors));
        }

        [TestMethod]
        public void Package_Description_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {

                    if (string.IsNullOrWhiteSpace(nuspec.Description))
                        return "Missing Description";

                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Package Description", errors));
        }

        [TestMethod]
        public void Valid_Copyright_Presence()
        {
            // Arrange
            var info = GetPackageInfo();

            // Act
            List<string> errors = NuspecHelper.RunCheck(
                info.Path,
                nuspec =>
                {

                    if (string.IsNullOrWhiteSpace(nuspec.Description))
                        return "Missing Legal Copyright";

                    if (!string.Equals(nuspec.Copyright, info.Copyright))
                        return $"Legal Copyright Missmatch, Expected: {info.Copyright}, Actual: {nuspec.Copyright}";
                    return null;
                });

            // Assert
            Assert.AreEqual(0, errors.Count,
                FormatFailures("Legal Copyright for .unspec File", errors));
        }
    }
}
