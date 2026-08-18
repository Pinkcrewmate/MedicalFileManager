using Sync___Proiect_de_licenta.Models;
using System.IO;
using System.Security.Cryptography;

namespace Sync___Proiect_de_licenta.Services
{
    public class LocalStorageService : ILocalStorageService
    {
        public async Task<List<LocalFileItem>> GetFilesRecursivelyAsync(string rootFolderPath)
        {
            if (string.IsNullOrWhiteSpace(rootFolderPath))
            {
                throw new ArgumentException("Root folder path cannot be empty.", nameof(rootFolderPath));
            }

            if (!Directory.Exists(rootFolderPath))
            {
                throw new DirectoryNotFoundException($"The folder '{rootFolderPath}' does not exist.");
            }

            var result = new List<LocalFileItem>();

            var files = Directory.GetFiles(rootFolderPath, "*", SearchOption.AllDirectories);

            foreach (var filePath in files)
            {
                var fileInfo = new FileInfo(filePath);

                var relativePath = Path.GetRelativePath(rootFolderPath, filePath)
                    .Replace("\\", "/");

                var hash = await ComputeSha256Async(filePath);

                result.Add(new LocalFileItem
                {
                    Name = fileInfo.Name,
                    FullPath = fileInfo.FullName,
                    RelativePath = relativePath,
                    DirectoryPath = fileInfo.DirectoryName ?? string.Empty,
                    Size = fileInfo.Length,
                    LastModified = fileInfo.LastWriteTimeUtc,
                    Hash = hash,
                    IsFolder = false
                });
            }

            return result;
        }

        public Task<Stream> OpenFileReadAsync(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("File not found.", filePath);
            }

            Stream stream = File.OpenRead(filePath);
            return Task.FromResult(stream);
        }

        public bool FileExists(string filePath)
        {
            return File.Exists(filePath);
        }

        private static async Task<string> ComputeSha256Async(string filePath)
        {
            using var sha256 = SHA256.Create();
            await using var stream = File.OpenRead(filePath);

            var hashBytes = await sha256.ComputeHashAsync(stream);

            return Convert.ToHexString(hashBytes);
        }
    }
}
