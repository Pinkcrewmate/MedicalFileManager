using Microsoft.EntityFrameworkCore;
using Sync___Proiect_de_licenta.Data;
using Sync___Proiect_de_licenta.Models;
using System.IO;

namespace Sync___Proiect_de_licenta.Services
{
    public class SyncService : ISyncService
    {
        private readonly AppDbContext _dbContext;
        private readonly ILocalStorageService _localStorageService;
        private readonly ICloudStorageService _cloudStorageService;

        public SyncService(
            AppDbContext dbContext,
            ILocalStorageService localStorageService,
            ICloudStorageService cloudStorageService)
        {
            _dbContext = dbContext;
            _localStorageService = localStorageService;
            _cloudStorageService = cloudStorageService;
        }

        public async Task<SyncResult> RunSyncAsync(int syncJobId)
        {
            var result = new SyncResult
            {
                Status = SyncStatus.InProgress,
                Message = "Synchronization started."
            };

            var log = new SyncLog
            {
                SyncJobId = syncJobId,
                StartedAt = DateTime.Now,
                Status = SyncStatus.InProgress,
                Message = "Synchronization started."
            };

            _dbContext.SyncLogs.Add(log);
            await _dbContext.SaveChangesAsync();

            try
            {
                var syncJob = await _dbContext.SyncJobs
                    .Include(job => job.FileMetadataEntries)
                    .FirstOrDefaultAsync(job => job.Id == syncJobId);

                if (syncJob == null)
                {
                    throw new InvalidOperationException(
                        $"Sync job with id {syncJobId} was not found.");
                }

                if (syncJob.Direction == SyncDirection.LocalToCloud)
                {
                    await RunLocalToCloudAsync(syncJob, result);
                }
                else if (syncJob.Direction == SyncDirection.CloudToLocal)
                {
                    await RunCloudToLocalAsync(syncJob, result);
                }
                else
                {
                    throw new NotSupportedException(
                        "Bidirectional synchronization is not implemented yet.");
                }

                syncJob.LastRunAt = DateTime.Now;

                result.Status = result.FailedFiles == 0
                    ? SyncStatus.Success
                    : SyncStatus.PartialSuccess;

                result.Message = result.FailedFiles == 0
                    ? "Synchronization completed successfully."
                    : "Synchronization completed with some errors.";

                log.Status = result.Status;
                log.FinishedAt = DateTime.Now;
                log.UploadedFiles = result.UploadedFiles;
                log.DownloadedFiles = result.DownloadedFiles;
                log.SkippedFiles = result.SkippedFiles;
                log.DeletedFiles = result.DeletedFiles;
                log.FailedFiles = result.FailedFiles;
                log.Message = BuildLogMessage(result);

                await _dbContext.SaveChangesAsync();

                return result;
            }
            catch (Exception ex)
            {
                result.Status = SyncStatus.Failed;
                result.Message = ex.Message;
                result.Errors.Add(ex.Message);

                log.Status = SyncStatus.Failed;
                log.FinishedAt = DateTime.Now;
                log.UploadedFiles = result.UploadedFiles;
                log.DownloadedFiles = result.DownloadedFiles;
                log.SkippedFiles = result.SkippedFiles;
                log.DeletedFiles = result.DeletedFiles;
                log.FailedFiles = result.FailedFiles;
                log.Message = ex.Message;

                await _dbContext.SaveChangesAsync();

                return result;
            }
        }

        private async Task RunLocalToCloudAsync(
            SyncJob syncJob,
            SyncResult result)
        {
            var localFiles = await _localStorageService
                .GetFilesRecursivelyAsync(syncJob.LocalFolderPath);

            var cloudFiles = await _cloudStorageService
                .GetFilesRecursivelyAsync(syncJob.CloudFolderId);

            var cloudFilesByRelativePath = cloudFiles
                .Where(file => !file.IsFolder)
                .GroupBy(
                    file => file.RelativePath,
                    StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase);

            var metadataByRelativePath = syncJob.FileMetadataEntries
                .GroupBy(
                    metadata => metadata.RelativePath,
                    StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase);

            var localRelativePaths = localFiles
                .Select(file => file.RelativePath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            /*
             * Pasul 1:
             * încărcăm fișierele noi și actualizăm fișierele modificate.
             */
            foreach (var localFile in localFiles)
            {
                try
                {
                    await SyncLocalFileToCloudAsync(
                        syncJob,
                        localFile,
                        cloudFilesByRelativePath,
                        metadataByRelativePath,
                        result);
                }
                catch (Exception ex)
                {
                    result.FailedFiles++;

                    result.Errors.Add(
                        $"{localFile.RelativePath}: {ex.Message}");
                }
            }

            /*
             * Pasul 2:
             * ștergem din cloud doar fișierele sincronizate anterior
             * care nu mai există în folderul local.
             *
             * În cazul unui rename:
             * - noul nume a fost încărcat la pasul 1;
             * - vechiul nume este șters aici.
             */
            await DeleteMissingLocalFilesFromCloudAsync(
                syncJob,
                localRelativePaths,
                cloudFilesByRelativePath,
                result);
        }

        private async Task DeleteMissingLocalFilesFromCloudAsync(
            SyncJob syncJob,
            HashSet<string> localRelativePaths,
            Dictionary<string, CloudFileItem> cloudFilesByRelativePath,
            SyncResult result)
        {
            var metadataEntriesToDelete = syncJob.FileMetadataEntries
                .Where(metadata =>
                    !metadata.IsDeleted &&
                    !localRelativePaths.Contains(metadata.RelativePath))
                .ToList();

            foreach (var metadata in metadataEntriesToDelete)
            {
                try
                {
                    cloudFilesByRelativePath.TryGetValue(
                        metadata.RelativePath,
                        out var cloudFile);

                    var cloudFileId =
                        cloudFile?.Id ?? metadata.CloudFileId;

                    /*
                     * Dacă nu mai există nici în cloud, marcăm doar metadata
                     * ca fiind ștearsă, fără un nou apel API.
                     */
                    if (string.IsNullOrWhiteSpace(cloudFileId))
                    {
                        MarkMetadataAsDeleted(metadata);
                        continue;
                    }

                    await _cloudStorageService
                        .DeleteFileAsync(cloudFileId);

                    MarkMetadataAsDeleted(metadata);

                    result.DeletedFiles++;
                }
                catch (Exception ex)
                {
                    result.FailedFiles++;

                    result.Errors.Add(
                        $"{metadata.RelativePath}: " +
                        $"cloud deletion failed - {ex.Message}");
                }
            }
        }

        private static void MarkMetadataAsDeleted(
            FileMetadata metadata)
        {
            metadata.IsDeleted = true;
            metadata.LastSyncedAt = DateTime.Now;
            metadata.LastModifiedCloud = DateTime.UtcNow;
        }

        private async Task RunCloudToLocalAsync(
            SyncJob syncJob,
            SyncResult result)
        {
            Directory.CreateDirectory(syncJob.LocalFolderPath);

            var cloudFiles = await _cloudStorageService
                .GetFilesRecursivelyAsync(syncJob.CloudFolderId);

            var cloudOnlyFiles = cloudFiles
                .Where(file => !file.IsFolder)
                .ToList();

            var localFiles = await _localStorageService
                .GetFilesRecursivelyAsync(syncJob.LocalFolderPath);

            var localFilesByRelativePath = localFiles
                .GroupBy(
                    file => file.RelativePath,
                    StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase);

            foreach (var cloudFile in cloudOnlyFiles)
            {
                try
                {
                    var localFilePath = Path.Combine(
                        syncJob.LocalFolderPath,
                        cloudFile.RelativePath.Replace(
                            "/",
                            Path.DirectorySeparatorChar.ToString()));

                    if (localFilesByRelativePath.TryGetValue(
                            cloudFile.RelativePath,
                            out var localFile))
                    {
                        var cloudModified = cloudFile.ModifiedTime;

                        if (cloudModified.HasValue &&
                            cloudModified.Value <= localFile.LastModified)
                        {
                            result.SkippedFiles++;
                            continue;
                        }
                    }

                    await _cloudStorageService
                        .DownloadFileAsync(
                            cloudFile.Id,
                            localFilePath);

                    result.DownloadedFiles++;

                    await UpsertMetadataForCloudDownloadAsync(
                        syncJob,
                        cloudFile,
                        localFilePath);
                }
                catch (Exception ex)
                {
                    result.FailedFiles++;

                    result.Errors.Add(
                        $"{cloudFile.RelativePath}: {ex.Message}");
                }
            }
        }

        private async Task SyncLocalFileToCloudAsync(
            SyncJob syncJob,
            LocalFileItem localFile,
            Dictionary<string, CloudFileItem> cloudFilesByRelativePath,
            Dictionary<string, FileMetadata> metadataByRelativePath,
            SyncResult result)
        {
            cloudFilesByRelativePath.TryGetValue(
                localFile.RelativePath,
                out var cloudFile);

            metadataByRelativePath.TryGetValue(
                localFile.RelativePath,
                out var metadata);

            /*
             * Dacă un fișier șters anterior reapare cu aceeași cale,
             * metadata poate fi refolosită și activată din nou.
             */
            var shouldUploadNewFile =
                cloudFile == null;

            var shouldUpdateExistingFile =
                cloudFile != null &&
                metadata != null &&
                metadata.Hash != localFile.Hash;

            var shouldSkipExistingFile =
                cloudFile != null &&
                metadata != null &&
                !metadata.IsDeleted &&
                metadata.Hash == localFile.Hash;

            if (shouldSkipExistingFile)
            {
                result.SkippedFiles++;
                return;
            }

            var relativeFolderPath =
                GetRelativeFolderPath(localFile.RelativePath);

            var cloudParentFolderId =
                await _cloudStorageService
                    .EnsureFolderPathExistsAsync(
                        syncJob.CloudFolderId,
                        relativeFolderPath);

            await using var fileStream =
                await _localStorageService
                    .OpenFileReadAsync(localFile.FullPath);

            string cloudFileId;

            if (shouldUploadNewFile)
            {
                cloudFileId =
                    await _cloudStorageService
                        .UploadFileAsync(
                            cloudParentFolderId,
                            localFile.Name,
                            fileStream);

                result.UploadedFiles++;
            }
            else if (shouldUpdateExistingFile &&
                     cloudFile != null)
            {
                cloudFileId =
                    await _cloudStorageService
                        .UpdateFileAsync(
                            cloudFile.Id,
                            fileStream);

                result.UploadedFiles++;
            }
            else if (cloudFile != null &&
                     metadata == null)
            {
                /*
                 * Fișierul există deja în cloud, dar nu există metadata.
                 * Pentru a evita duplicarea, păstrăm fișierul cloud și
                 * construim metadata pentru el.
                 */
                cloudFileId = cloudFile.Id;
                result.SkippedFiles++;
            }
            else
            {
                result.SkippedFiles++;
                return;
            }

            if (metadata == null)
            {
                metadata = new FileMetadata
                {
                    SyncJobId = syncJob.Id,
                    RelativePath = localFile.RelativePath
                };

                _dbContext.FileMetadataEntries.Add(metadata);

                metadataByRelativePath[localFile.RelativePath] =
                    metadata;
            }

            metadata.LocalPath = localFile.FullPath;
            metadata.CloudFileId = cloudFileId;
            metadata.CloudParentFolderId = cloudParentFolderId;
            metadata.Hash = localFile.Hash;
            metadata.Size = localFile.Size;
            metadata.LastModifiedLocal = localFile.LastModified;
            metadata.LastModifiedCloud = DateTime.UtcNow;
            metadata.LastSyncedAt = DateTime.Now;
            metadata.IsDeleted = false;
        }

        private async Task UpsertMetadataForCloudDownloadAsync(
            SyncJob syncJob,
            CloudFileItem cloudFile,
            string localFilePath)
        {
            var metadata = syncJob.FileMetadataEntries
                .FirstOrDefault(item =>
                    string.Equals(
                        item.RelativePath,
                        cloudFile.RelativePath,
                        StringComparison.OrdinalIgnoreCase));

            var fileInfo = new FileInfo(localFilePath);

            if (metadata == null)
            {
                metadata = new FileMetadata
                {
                    SyncJobId = syncJob.Id,
                    RelativePath = cloudFile.RelativePath
                };

                _dbContext.FileMetadataEntries.Add(metadata);
            }

            metadata.LocalPath = localFilePath;
            metadata.CloudFileId = cloudFile.Id;
            metadata.CloudParentFolderId = cloudFile.ParentId;
            metadata.Hash = string.Empty;
            metadata.Size = fileInfo.Length;
            metadata.LastModifiedLocal = fileInfo.LastWriteTimeUtc;
            metadata.LastModifiedCloud = cloudFile.ModifiedTime;
            metadata.LastSyncedAt = DateTime.Now;
            metadata.IsDeleted = false;

            await Task.CompletedTask;
        }

        private static string GetRelativeFolderPath(
            string relativeFilePath)
        {
            var normalizedPath =
                relativeFilePath.Replace("\\", "/");

            var lastSlashIndex =
                normalizedPath.LastIndexOf('/');

            if (lastSlashIndex < 0)
            {
                return string.Empty;
            }

            return normalizedPath[..lastSlashIndex];
        }

        private static string BuildLogMessage(
            SyncResult result)
        {
            if (!result.HasErrors)
            {
                return result.Message;
            }

            var errors = string.Join(
                Environment.NewLine,
                result.Errors.Take(10));

            return
                $"{result.Message}" +
                $"{Environment.NewLine}" +
                $"{errors}";
        }
    }
}
