using Sync___Proiect_de_licenta.Data.Repositories;
using Sync___Proiect_de_licenta.Helpers;
using Sync___Proiect_de_licenta.Models;
using Sync___Proiect_de_licenta.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.IO;
using System.Text.RegularExpressions;
using System.Diagnostics;

namespace Sync___Proiect_de_licenta.ViewModels
{
    public class SyncJobsViewModel : BaseViewModel
    {
        private readonly ISyncJobRepository _syncJobRepository;
        private readonly ISyncLogRepository _syncLogRepository;
        private readonly ILocalStorageService _localStorageService;
        private readonly ISyncService _syncService;

        private string _localFolderPath = @"C:\Users\andre\Desktop\TestSync";
        private string _cloudFolderId = string.Empty;
        private string _statusMessage = "Ready.";
        private SyncJob? _selectedSyncJob;
        private SyncDirection _selectedDirection = SyncDirection.LocalToCloud;

        public SyncJobsViewModel(
            ISyncJobRepository syncJobRepository,
            ISyncLogRepository syncLogRepository,
            ILocalStorageService localStorageService,
            ISyncService syncService)
        {
            _syncJobRepository = syncJobRepository;
            _syncLogRepository = syncLogRepository;
            _localStorageService = localStorageService;
            _syncService = syncService;

            BrowseLocalFolderCommand = new RelayCommand(_ => BrowseLocalFolder());
            ScanLocalFolderCommand = new AsyncRelayCommand(_ => ScanLocalFolderAsync());
            CreateSyncJobCommand = new AsyncRelayCommand(_ => CreateSyncJobAsync());
            RunSyncCommand = new AsyncRelayCommand(_ => RunSyncAsync());
            DeleteSyncJobCommand = new AsyncRelayCommand(_ => DeleteSyncJobAsync());
            LoadSyncJobsCommand = new AsyncRelayCommand(_ => LoadSyncJobsAsync());
            LoadLogsCommand = new AsyncRelayCommand(_ => LoadLogsAsync());

            _ = LoadSyncJobsAsync();
            _ = LoadLogsAsync();
        }

        public ObservableCollection<SyncJob> SyncJobs { get; } = new();

        public ObservableCollection<SyncLog> SyncLogs { get; } = new();

        public ObservableCollection<SyncDirection> AvailableDirections { get; } =
            new()
            {
                SyncDirection.LocalToCloud,
                SyncDirection.CloudToLocal
            };

        public string LocalFolderPath
        {
            get => _localFolderPath;
            set => SetProperty(ref _localFolderPath, value);
        }

        public string CloudFolderId
        {
            get => _cloudFolderId;
            set => SetProperty(ref _cloudFolderId, value);
        }

        public SyncDirection SelectedDirection
        {
            get => _selectedDirection;
            set => SetProperty(ref _selectedDirection, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public SyncJob? SelectedSyncJob
        {
            get => _selectedSyncJob;
            set
            {
                if (SetProperty(ref _selectedSyncJob, value) && value != null)
                {
                    LocalFolderPath = value.LocalFolderPath;
                    CloudFolderId = value.CloudFolderId;
                    SelectedDirection = value.Direction;
                    StatusMessage = $"Selected job ID: {value.Id}";
                    _ = LoadLogsAsync();
                }
            }
        }

        public ICommand BrowseLocalFolderCommand { get; }

        public ICommand ScanLocalFolderCommand { get; }

        public ICommand CreateSyncJobCommand { get; }

        public ICommand RunSyncCommand { get; }

        public ICommand DeleteSyncJobCommand { get; }

        public ICommand LoadSyncJobsCommand { get; }

        public ICommand LoadLogsCommand { get; }

        private void BrowseLocalFolder()
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select local folder to synchronize",
                UseDescriptionForTitle = true
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                LocalFolderPath = dialog.SelectedPath;
                StatusMessage = $"Selected folder: {LocalFolderPath}";
            }
        }

        private async Task LoadSyncJobsAsync()
        {
            try
            {
                var jobs = await _syncJobRepository.GetAllAsync();

                SyncJobs.Clear();

                foreach (var job in jobs)
                {
                    SyncJobs.Add(job);
                }

                StatusMessage = $"Loaded {SyncJobs.Count} sync jobs.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Load sync jobs failed: {ex.Message}";
            }
        }

        private async Task LoadLogsAsync()
        {
            try
            {
                List<SyncLog> logs;

                if (SelectedSyncJob != null)
                {
                    logs = await _syncLogRepository.GetLogsForJobAsync(SelectedSyncJob.Id);
                }
                else
                {
                    logs = await _syncLogRepository.GetRecentLogsAsync();
                }

                SyncLogs.Clear();

                foreach (var log in logs)
                {
                    SyncLogs.Add(log);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Load logs failed: {ex.Message}";
            }
        }

        private async Task ScanLocalFolderAsync()
        {
            try
            {
                if (!IsValidLocalFolderPath(LocalFolderPath, out var validationError))
                {
                    StatusMessage = validationError;
                    return;
                }

                var localFolderPath = LocalFolderPath.Trim();

                var files = await _localStorageService.GetFilesRecursivelyAsync(localFolderPath);

                StatusMessage = $"Local scan OK. Found {files.Count} files.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Local scan failed: {ex.Message}";
            }
        }

        private async Task CreateSyncJobAsync()
        {
            try
            {
                if (!ValidateSyncJobInput(out var validationError))
                {
                    StatusMessage = validationError;
                    return;
                }

                var localFolderPath = LocalFolderPath.Trim();
                var cloudFolderId = CloudFolderId.Trim();

                var syncJob = new SyncJob
                {
                    Name = $"Sync {SelectedDirection}",
                    LocalFolderPath = LocalFolderPath,
                    CloudFolderId = CloudFolderId,
                    CloudFolderName = "Google Drive Folder",
                    Direction = SelectedDirection,
                    CreatedAt = DateTime.Now,
                    IsEnabled = true
                };

                await _syncJobRepository.AddAsync(syncJob);

                SyncJobs.Insert(0, syncJob);
                SelectedSyncJob = syncJob;

                StatusMessage = $"Sync job created. ID: {syncJob.Id}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Create sync job failed: {ex.Message}";
            }
        }

        private async Task RunSyncAsync()
        {
            try
            {
                if (SelectedSyncJob == null)
                {
                    StatusMessage =
                        "Please select or create a sync job first.";
                    return;
                }

                if (!IsValidLocalFolderPath(
                        SelectedSyncJob.LocalFolderPath,
                        out var localFolderError))
                {
                    StatusMessage = localFolderError;
                    return;
                }

                if (!IsValidGoogleDriveFolderId(
                        SelectedSyncJob.CloudFolderId))
                {
                    StatusMessage =
                        "The selected sync job has an invalid Google Drive folder ID.";
                    return;
                }

                var selectedJobId =
                    SelectedSyncJob.Id;

                var localFiles =
                    await _localStorageService.GetFilesRecursivelyAsync(
                        SelectedSyncJob.LocalFolderPath);

                var totalSizeBytes =
                    localFiles.Sum(file => file.Size);

                var totalSizeMegabytes =
                    totalSizeBytes / 1024d / 1024d;

                var stopwatch =
                    Stopwatch.StartNew();

                var result =
                    await _syncService.RunSyncAsync(
                        selectedJobId);

                stopwatch.Stop();

                Debug.WriteLine(
                    "==================================================");

                Debug.WriteLine(
                    "SYNC PERFORMANCE TEST");

                Debug.WriteLine(
                    $"Job ID: {selectedJobId}");

                Debug.WriteLine(
                    $"File count: {localFiles.Count}");

                Debug.WriteLine(
                    $"Total size: {totalSizeMegabytes:F3} MB");

                Debug.WriteLine(
                    $"Duration: {stopwatch.Elapsed.TotalSeconds:F3} seconds");

                Debug.WriteLine(
                    $"Uploaded: {result.UploadedFiles}");

                Debug.WriteLine(
                    $"Downloaded: {result.DownloadedFiles}");

                Debug.WriteLine(
                    $"Skipped: {result.SkippedFiles}");

                Debug.WriteLine(
                    $"Deleted: {result.DeletedFiles}");

                Debug.WriteLine(
                    $"Failed: {result.FailedFiles}");

                Debug.WriteLine(
                    "==================================================");

                StatusMessage =
                    $"Status: {result.Status}. " +
                    $"Uploaded: {result.UploadedFiles}, " +
                    $"Downloaded: {result.DownloadedFiles}, " +
                    $"Skipped: {result.SkippedFiles}, " +
                    $"Deleted: {result.DeletedFiles}, " +
                    $"Failed: {result.FailedFiles}.";

                await LoadSyncJobsAsync();
                await LoadLogsAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "==================================================");

                Debug.WriteLine(
                    "SYNC PERFORMANCE TEST FAILED");

                Debug.WriteLine(
                    $"Error: {ex.Message}");

                Debug.WriteLine(
                    "==================================================");

                StatusMessage =
                    $"Run sync failed: {ex.Message}";
            }
        }

        private async Task DeleteSyncJobAsync()
        {
            try
            {
                if (SelectedSyncJob == null)
                {
                    StatusMessage = "Please select a sync job first.";
                    return;
                }

                var jobId = SelectedSyncJob.Id;

                await _syncJobRepository.DeleteAsync(jobId);

                SyncJobs.Remove(SelectedSyncJob);
                SelectedSyncJob = null;

                LocalFolderPath = string.Empty;
                CloudFolderId = string.Empty;

                await LoadLogsAsync();

                StatusMessage = $"Sync job {jobId} deleted.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Delete sync job failed: {ex.Message}";
            }
        }
        private bool ValidateSyncJobInput(out string errorMessage)
        {
            errorMessage = string.Empty;

            if (!IsValidLocalFolderPath(LocalFolderPath, out var localFolderError))
            {
                errorMessage = localFolderError;
                return false;
            }

            if (!IsValidGoogleDriveFolderId(CloudFolderId))
            {
                errorMessage = "Google Drive folder ID is required and must contain only letters, digits, '-' or '_'.";
                return false;
            }

            return true;
        }

        private static bool IsValidLocalFolderPath(string folderPath, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(folderPath))
            {
                errorMessage = "Please select a local folder first.";
                return false;
            }

            folderPath = folderPath.Trim();

            if (folderPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                errorMessage = "The local folder path contains invalid characters.";
                return false;
            }

            if (!Directory.Exists(folderPath))
            {
                errorMessage = "The selected local folder does not exist.";
                return false;
            }

            try
            {
                Directory.GetFiles(folderPath);
            }
            catch (UnauthorizedAccessException)
            {
                errorMessage = "The application does not have permission to access the selected local folder.";
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = $"The selected local folder is not valid: {ex.Message}";
                return false;
            }

            return true;
        }

        private static bool IsValidGoogleDriveFolderId(string folderId)
        {
            if (string.IsNullOrWhiteSpace(folderId))
                return false;

            folderId = folderId.Trim();

            return Regex.IsMatch(folderId, @"^[A-Za-z0-9_-]{10,200}$");
        }
    }
}