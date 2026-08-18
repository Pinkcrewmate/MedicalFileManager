using Google.Apis.Drive.v3;
using Sync___Proiect_de_licenta.Models;
using System.IO;

namespace Sync___Proiect_de_licenta.Services
{
    public class GoogleDriveService : ICloudStorageService
    {
        private const string FolderMimeType =
            "application/vnd.google-apps.folder";

        private readonly IGoogleDriveAuthService _googleDriveAuthService;
        private DriveService? _driveService;

        public GoogleDriveService(
            IGoogleDriveAuthService googleDriveAuthService)
        {
            _googleDriveAuthService = googleDriveAuthService;
        }

        public async Task<List<CloudFileItem>> GetFilesRecursivelyAsync(
            string rootFolderId)
        {
            var result = new List<CloudFileItem>();

            await LoadFolderContentAsync(
                rootFolderId,
                string.Empty,
                result);

            return result;
        }

        public async Task<CloudFileItem?> FindFileByRelativePathAsync(
            string rootFolderId,
            string relativePath)
        {
            var allFiles =
                await GetFilesRecursivelyAsync(rootFolderId);

            return allFiles.FirstOrDefault(file =>
                string.Equals(
                    file.RelativePath,
                    relativePath,
                    StringComparison.OrdinalIgnoreCase));
        }

        public async Task<string> EnsureFolderPathExistsAsync(
            string rootFolderId,
            string relativeFolderPath)
        {
            if (string.IsNullOrWhiteSpace(relativeFolderPath))
            {
                return rootFolderId;
            }

            var parts = relativeFolderPath
                .Replace("\\", "/")
                .Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries);

            var currentParentId = rootFolderId;

            foreach (var folderName in parts)
            {
                var existingFolder =
                    await FindChildFolderAsync(
                        currentParentId,
                        folderName);

                if (existingFolder != null)
                {
                    currentParentId = existingFolder.Id;
                }
                else
                {
                    currentParentId =
                        await CreateFolderAsync(
                            currentParentId,
                            folderName);
                }
            }

            return currentParentId;
        }

        public async Task<string> UploadFileAsync(
            string parentFolderId,
            string fileName,
            Stream content,
            string mimeType = "application/octet-stream")
        {
            var driveService = await GetDriveServiceAsync();

            var metadata =
                new Google.Apis.Drive.v3.Data.File
                {
                    Name = fileName,
                    Parents = new List<string>
                    {
                        parentFolderId
                    }
                };

            var request = driveService.Files.Create(
                metadata,
                content,
                mimeType);

            request.Fields = "id";

            var result = await request.UploadAsync();

            if (result.Exception != null)
            {
                throw result.Exception;
            }

            return request.ResponseBody.Id;
        }

        public async Task<string> UpdateFileAsync(
            string fileId,
            Stream content,
            string mimeType = "application/octet-stream")
        {
            var driveService = await GetDriveServiceAsync();

            var metadata =
                new Google.Apis.Drive.v3.Data.File();

            var request = driveService.Files.Update(
                metadata,
                fileId,
                content,
                mimeType);

            request.Fields = "id";

            var result = await request.UploadAsync();

            if (result.Exception != null)
            {
                throw result.Exception;
            }

            return request.ResponseBody.Id;
        }

        public async Task DownloadFileAsync(
            string fileId,
            string localFilePath)
        {
            var driveService = await GetDriveServiceAsync();

            var directoryPath =
                Path.GetDirectoryName(localFilePath);

            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            var request = driveService.Files.Get(fileId);

            await using var fileStream = new FileStream(
                localFilePath,
                FileMode.Create,
                FileAccess.Write);

            await request.DownloadAsync(fileStream);
        }

        public async Task ShareFolderWithUserAsync(
            string folderId,
            string userEmail)
        {
            if (string.IsNullOrWhiteSpace(folderId) ||
                string.IsNullOrWhiteSpace(userEmail))
            {
                return;
            }

            var driveService = await GetDriveServiceAsync();

            var permission =
                new Google.Apis.Drive.v3.Data.Permission
                {
                    Type = "user",
                    Role = "reader",
                    EmailAddress = userEmail.Trim()
                };

            var request =
                driveService.Permissions.Create(
                    permission,
                    folderId);

            request.SendNotificationEmail = true;
            request.Fields = "id";

            await request.ExecuteAsync();
        }

        public async Task RenameFileAsync(
            string fileId,
            string newName)
        {
            if (string.IsNullOrWhiteSpace(fileId))
            {
                throw new ArgumentException(
                    "The Google Drive file ID is required.",
                    nameof(fileId));
            }

            if (string.IsNullOrWhiteSpace(newName))
            {
                throw new ArgumentException(
                    "The new file name is required.",
                    nameof(newName));
            }

            var driveService = await GetDriveServiceAsync();

            var metadata =
                new Google.Apis.Drive.v3.Data.File
                {
                    Name = newName.Trim()
                };

            var request =
                driveService.Files.Update(
                    metadata,
                    fileId);

            request.Fields = "id,name";

            await request.ExecuteAsync();
        }

        public async Task DeleteFileAsync(string fileId)
        {
            if (string.IsNullOrWhiteSpace(fileId))
            {
                throw new ArgumentException(
                    "The Google Drive file ID is required.",
                    nameof(fileId));
            }

            var driveService = await GetDriveServiceAsync();

            var request =
                driveService.Files.Delete(fileId);

            await request.ExecuteAsync();
        }

        private async Task<DriveService> GetDriveServiceAsync()
        {
            if (_driveService != null)
            {
                return _driveService;
            }

            _driveService =
                await _googleDriveAuthService
                    .CreateDriveServiceAsync();

            return _driveService;
        }

        private async Task LoadFolderContentAsync(
            string parentFolderId,
            string currentRelativePath,
            List<CloudFileItem> result)
        {
            var driveService = await GetDriveServiceAsync();

            var request = driveService.Files.List();

            request.Q =
                $"'{parentFolderId}' in parents and trashed = false";

            request.Fields =
                "files(id, name, mimeType, parents, size, modifiedTime, webViewLink)";

            var response = await request.ExecuteAsync();

            foreach (var file in response.Files)
            {
                var isFolder =
                    file.MimeType == FolderMimeType;

                var relativePath =
                    string.IsNullOrWhiteSpace(currentRelativePath)
                        ? file.Name
                        : $"{currentRelativePath}/{file.Name}";

                var cloudItem = new CloudFileItem
                {
                    Id = file.Id,
                    ParentId = file.Parents?.FirstOrDefault(),
                    Name = file.Name,
                    RelativePath = relativePath,
                    IsFolder = isFolder,
                    MimeType = file.MimeType,
                    Size = file.Size,
                    ModifiedTime =
                        file.ModifiedTimeDateTimeOffset
                            ?.UtcDateTime,
                    WebViewLink = file.WebViewLink
                };

                result.Add(cloudItem);

                if (isFolder)
                {
                    await LoadFolderContentAsync(
                        file.Id,
                        relativePath,
                        result);
                }
            }
        }

        private async Task<
            Google.Apis.Drive.v3.Data.File?>
            FindChildFolderAsync(
                string parentFolderId,
                string folderName)
        {
            var driveService = await GetDriveServiceAsync();

            var safeFolderName =
                folderName.Replace("'", "\\'");

            var request = driveService.Files.List();

            request.Q =
                $"'{parentFolderId}' in parents and " +
                $"name = '{safeFolderName}' and " +
                $"mimeType = '{FolderMimeType}' and " +
                $"trashed = false";

            request.Fields = "files(id, name)";

            var response = await request.ExecuteAsync();

            return response.Files.FirstOrDefault();
        }

        private async Task<string> CreateFolderAsync(
            string parentFolderId,
            string folderName)
        {
            var driveService = await GetDriveServiceAsync();

            var metadata =
                new Google.Apis.Drive.v3.Data.File
                {
                    Name = folderName,
                    MimeType = FolderMimeType,
                    Parents = new List<string>
                    {
                        parentFolderId
                    }
                };

            var request =
                driveService.Files.Create(metadata);

            request.Fields = "id";

            var folder = await request.ExecuteAsync();

            return folder.Id;
        }
    }
}
