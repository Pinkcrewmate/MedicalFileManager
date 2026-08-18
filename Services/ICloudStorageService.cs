using Sync___Proiect_de_licenta.Models;
using System.IO;

namespace Sync___Proiect_de_licenta.Services
{
    public interface ICloudStorageService
    {
        Task<List<CloudFileItem>> GetFilesRecursivelyAsync(
            string rootFolderId);

        Task<string> EnsureFolderPathExistsAsync(
            string rootFolderId,
            string relativeFolderPath);

        Task<CloudFileItem?> FindFileByRelativePathAsync(
            string rootFolderId,
            string relativePath);

        Task<string> UploadFileAsync(
            string parentFolderId,
            string fileName,
            Stream content,
            string mimeType = "application/octet-stream");

        Task<string> UpdateFileAsync(
            string fileId,
            Stream content,
            string mimeType = "application/octet-stream");

        Task DownloadFileAsync(
            string fileId,
            string localFilePath);

        Task ShareFolderWithUserAsync(
            string folderId,
            string userEmail);

        Task RenameFileAsync(
            string fileId,
            string newName);

        Task DeleteFileAsync(
            string fileId);
    }
}
