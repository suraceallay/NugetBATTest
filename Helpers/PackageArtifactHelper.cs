using System.IO.Compression;

namespace NuGetPackageBAT.Tests.Helpers
{
    public class PackageArtifactHelper
    {
        public static List<string> FindMissingFiles(
            string existingFolder,
            string requiredFileName,
            out List<string> notArchives)
        {
            string tempRoot = Path.Combine(
                Path.GetTempPath(),
                "pkg_unzipped_" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(tempRoot);

            var missingFiles = new List<string>();
            notArchives = new List<string>();

            int checkedCount = 0;

            try
            {
                foreach (string path in Directory.EnumerateFileSystemEntries(existingFolder))
                {
                    string name = Path.GetFileName(path);
                    string folderToCheck;

                    if (Directory.Exists(path))
                    {
                        // Already a normal folder
                        folderToCheck = path;
                    }
                    else
                    {
                        // Try extracting the archive
                        folderToCheck = Path.Combine(tempRoot, name);

                        try
                        {
                            ZipFile.ExtractToDirectory(path, folderToCheck);
                        }
                        catch (InvalidDataException)
                        {
                            notArchives.Add(name);
                            continue;
                        }
                    }

                    checkedCount++;

                    bool fileExists = Directory
                        .EnumerateFiles(folderToCheck, "*", SearchOption.AllDirectories)
                        .Any(file => string.Equals(
                            Path.GetFileName(file),
                            requiredFileName,
                            StringComparison.OrdinalIgnoreCase));

                    if (!fileExists)
                    {
                        missingFiles.Add(name);
                    }
                }

                if (checkedCount == 0)
                {
                    throw new InvalidOperationException(
                        $"Nothing to check in '{existingFolder}'.");
                }

                return missingFiles;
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
