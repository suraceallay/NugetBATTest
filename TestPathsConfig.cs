using System.Text.Json;
using System.Text.Json.Serialization;

namespace PackageAudit.Tests
{
    /// <summary>
    /// Represents test configuration values loaded from config.json.
    /// </summary>
    public sealed class TestPathsConfig
    {
        /// <summary>Gets or sets folders that may be scanned by the tests.</summary>
        public List<string> ScanFolders { get; set; } = new();

        /// <summary>Gets or sets the package file or folder path.</summary>
        [JsonPropertyName("filePath")]
        public string FilePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the expected package and DLL version.</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>Gets or sets the expected DLL copyright text.</summary>
        [JsonPropertyName("copyright")]
        public string Copyright { get; set; } = string.Empty;

        /// <summary>Gets or sets the expected DLL digital signature.</summary>
        [JsonPropertyName("digitalSignature")]
        public string DigitalSignature { get; set; } = string.Empty;

        /// <summary>Gets or sets the expected  authors.</summary>
        [JsonPropertyName("authors")]
        public string Authors { get; set; } = string.Empty;

        /// <summary>Gets or sets the expected  owners.</summary>
        [JsonPropertyName("owners")]
        public string Owners { get; set; } = string.Empty;

        /// <summary>Gets or sets the expected  require license acceptance.</summary>
        [JsonPropertyName("requireLicenseAcceptance")]
        public bool RequireLicenseAcceptance { get; set; }

        /// <summary>Gets or sets the expected license url.</summary>
        [JsonPropertyName("licenseUrl")]
        public string LicenseUrl { get; set; } = string.Empty;
    }

    /// <summary>
    /// Loads test path and package metadata configuration from JSON.
    /// </summary>
    public static class TestPathsLoader
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Loads and deserializes a test configuration file from the application base directory.
        /// </summary>
        /// <param name="fileName">The JSON configuration file name.</param>
        /// <returns>The deserialized test configuration.</returns>
        /// <exception cref="FileNotFoundException">Thrown when the configuration file does not exist.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the configuration cannot be deserialized.</exception>
        public static TestPathsConfig Load(string fileName = "config.json")
        {
            string fullPath = Path.Combine(AppContext.BaseDirectory, fileName);

            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"JSON config file not found at '{fullPath}'.", fullPath);
            }

            using FileStream stream = File.OpenRead(fullPath);
            var config = JsonSerializer.Deserialize<TestPathsConfig>(stream, SerializerOptions);

            return config ?? throw new InvalidOperationException("Failed to deserialize JSON configuration.");
        }
    }
}
