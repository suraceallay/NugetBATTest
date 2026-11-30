using System.Text.Json;
using System.Text.Json.Serialization;

namespace PackageAudit.Tests
{
    public sealed class TestPathsConfig
    {
        public List<string> ScanFolders { get; set; } = new();

        [JsonPropertyName("filePath")]
        public string FilePath { get; set; } = string.Empty;

        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        [JsonPropertyName("copyright")]
        public string Copyright { get; set; } = string.Empty;
    }

    public static class TestPathsLoader
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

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
