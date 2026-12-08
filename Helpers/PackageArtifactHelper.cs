using System.IO.Compression;

namespace NuGetPackageBAT.Tests.Helpers
{
    /// <summary>
    /// Provides helpers for checking required files inside package folders and ZIP archives.
    /// </summary>
    public class PackageArtifactHelper
    {
        /// <summary>
        /// Finds package folders or archives that do not contain the required file.
        /// </summary>
        /// <param name="existingFolder">The folder containing package directories or archives.</param>
        /// <param name="requiredFileName">The file name to locate.</param>
        /// <param name="notArchives">Returns entries that are not valid ZIP archives.</param>
        /// <returns>The names of packages missing the required file.</returns>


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
                        folderToCheck = path;
                    }
                    else
                    {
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
                        .EnumerateFiles(
                            folderToCheck,
                            requiredFileName,
                            SearchOption.AllDirectories)
                        .Any();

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
