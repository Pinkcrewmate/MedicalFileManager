using Microsoft.VisualBasic;
using Sync___Proiect_de_licenta.Data.Repositories;
using Sync___Proiect_de_licenta.Helpers;
using Sync___Proiect_de_licenta.Models;
using Sync___Proiect_de_licenta.Services;
using Sync___Proiect_de_licenta.Views;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Data;
using System.Windows.Input;

using WpfOpenFileDialog = Microsoft.Win32.OpenFileDialog;
using WpfMessageBox = System.Windows.MessageBox;
using WpfMessageBoxButton = System.Windows.MessageBoxButton;
using WpfMessageBoxImage = System.Windows.MessageBoxImage;
using WpfMessageBoxResult = System.Windows.MessageBoxResult;

namespace Sync___Proiect_de_licenta.ViewModels
{
    public class PatientFilesViewModel : BaseViewModel
    {
        private readonly IPatientRepository _patientRepository;
        private readonly ILocalStorageService _localStorageService;
        private readonly ICloudStorageService _cloudStorageService;

        private Patient? _selectedPatient;
        private PatientFileItem? _selectedFile;

        private string _patientSearchText = string.Empty;

        private string _statusMessage =
            "Enter at least 3 characters to search for a patient.";

        private bool _isPatientSearchOpen;

        public PatientFilesViewModel(
            IPatientRepository patientRepository,
            ILocalStorageService localStorageService,
            ICloudStorageService cloudStorageService)
        {
            _patientRepository = patientRepository;
            _localStorageService = localStorageService;
            _cloudStorageService = cloudStorageService;

            FilteredPatients =
                CollectionViewSource.GetDefaultView(Patients);

            FilteredPatients.Filter = FilterPatient;

            LoadPatientsCommand =
                new AsyncRelayCommand(_ => LoadPatientsAsync());

            LoadFilesCommand =
                new AsyncRelayCommand(_ => LoadFilesAsync());

            AddFileCommand =
                new AsyncRelayCommand(_ => AddFileAsync());

            OpenFileCommand =
                new AsyncRelayCommand(_ => OpenFileAsync());

            RenameFileCommand =
                new AsyncRelayCommand(_ => RenameFileAsync());

            DeleteFileCommand =
                new AsyncRelayCommand(_ => DeleteFileAsync());

            _ = LoadPatientsAsync();
        }

        public ObservableCollection<Patient> Patients { get; } = new();

        public ObservableCollection<PatientFileItem> PatientFiles { get; } = new();

        public ICollectionView FilteredPatients { get; }

        public string PatientSearchText
        {
            get => _patientSearchText;

            set
            {
                if (SetProperty(ref _patientSearchText, value))
                {
                    FilteredPatients.Refresh();
                    UpdatePatientSearchState();
                }
            }
        }

        public bool IsPatientSearchOpen
        {
            get => _isPatientSearchOpen;
            set => SetProperty(ref _isPatientSearchOpen, value);
        }

        public Patient? SelectedPatient
        {
            get => _selectedPatient;

            set
            {
                if (SetProperty(ref _selectedPatient, value))
                {
                    SelectedFile = null;
                    PatientFiles.Clear();

                    if (value != null)
                    {
                        IsPatientSearchOpen = false;
                        _ = LoadFilesAsync();
                    }
                    else if (PatientSearchText.Trim().Length >= 3)
                    {
                        StatusMessage =
                            "Select a patient from the search results.";
                    }
                    else
                    {
                        StatusMessage =
                            "Enter at least 3 characters to search for a patient.";
                    }
                }
            }
        }

        public PatientFileItem? SelectedFile
        {
            get => _selectedFile;
            set => SetProperty(ref _selectedFile, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ICommand LoadPatientsCommand { get; }

        public ICommand LoadFilesCommand { get; }

        public ICommand AddFileCommand { get; }

        public ICommand OpenFileCommand { get; }

        public ICommand RenameFileCommand { get; }

        public ICommand DeleteFileCommand { get; }

        private bool FilterPatient(object item)
        {
            if (item is not Patient patient)
            {
                return false;
            }

            var searchText = PatientSearchText.Trim();

            if (searchText.Length < 3)
            {
                return false;
            }

            return ContainsIgnoreCase(
                       patient.FirstName,
                       searchText) ||
                   ContainsIgnoreCase(
                       patient.LastName,
                       searchText) ||
                   ContainsIgnoreCase(
                       patient.PatientCode,
                       searchText) ||
                   ContainsIgnoreCase(
                       patient.Email,
                       searchText) ||
                   ContainsIgnoreCase(
                       $"{patient.FirstName} {patient.LastName}",
                       searchText) ||
                   ContainsIgnoreCase(
                       $"{patient.LastName} {patient.FirstName}",
                       searchText);
        }

        private void UpdatePatientSearchState()
        {
            var searchText = PatientSearchText.Trim();

            if (searchText.Length < 3)
            {
                IsPatientSearchOpen = false;

                if (SelectedPatient != null)
                {
                    SelectedPatient = null;
                }
                else
                {
                    PatientFiles.Clear();
                    SelectedFile = null;

                    StatusMessage =
                        "Enter at least 3 characters to search for a patient.";
                }

                return;
            }

            var visiblePatients = FilteredPatients
                .Cast<Patient>()
                .ToList();

            if (SelectedPatient != null &&
                !visiblePatients.Contains(SelectedPatient))
            {
                SelectedPatient = null;
            }

            if (visiblePatients.Count == 0)
            {
                IsPatientSearchOpen = false;

                StatusMessage =
                    "No patients match the current search.";

                return;
            }

            IsPatientSearchOpen = true;

            StatusMessage =
                $"Found {visiblePatients.Count} matching patient(s).";
        }

        private static bool ContainsIgnoreCase(
            string? value,
            string searchText)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   value.Contains(
                       searchText,
                       StringComparison.OrdinalIgnoreCase);
        }

        private async Task LoadPatientsAsync()
        {
            try
            {
                StatusMessage = "Loading patients...";

                var patients =
                    await _patientRepository.GetAllAsync();

                Patients.Clear();

                foreach (var patient in patients)
                {
                    Patients.Add(patient);
                }

                FilteredPatients.Refresh();
                UpdatePatientSearchState();
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Load patients failed: {GetExceptionMessage(ex)}";
            }
        }

        private async Task LoadFilesAsync()
        {
            var patient = SelectedPatient;

            try
            {
                if (patient == null)
                {
                    StatusMessage =
                        "Please select a patient.";
                    return;
                }

                StatusMessage =
                    "Loading patient files...";

                PatientFiles.Clear();
                SelectedFile = null;

                var filesByPath =
                    new Dictionary<string, PatientFileItem>(
                        StringComparer.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(
                        patient.LocalFolderPath) &&
                    Directory.Exists(patient.LocalFolderPath))
                {
                    var localFiles =
                        await _localStorageService
                            .GetFilesRecursivelyAsync(
                                patient.LocalFolderPath);

                    if (SelectedPatient?.Id != patient.Id)
                    {
                        return;
                    }

                    foreach (var localFile in localFiles)
                    {
                        filesByPath[localFile.RelativePath] =
                            new PatientFileItem
                            {
                                Name = localFile.Name,
                                RelativePath =
                                    localFile.RelativePath,
                                Size = localFile.Size,
                                ModifiedAt =
                                    localFile.LastModified,
                                Location = "Local",
                                LocalPath =
                                    localFile.FullPath,
                                ExistsLocally = true,
                                ExistsInCloud = false
                            };
                    }
                }

                if (!string.IsNullOrWhiteSpace(
                        patient.CloudFolderId))
                {
                    var cloudFiles =
                        await _cloudStorageService
                            .GetFilesRecursivelyAsync(
                                patient.CloudFolderId);

                    if (SelectedPatient?.Id != patient.Id)
                    {
                        return;
                    }

                    foreach (var cloudFile in cloudFiles
                                 .Where(file => !file.IsFolder))
                    {
                        if (filesByPath.TryGetValue(
                                cloudFile.RelativePath,
                                out var existing))
                        {
                            existing.ExistsInCloud = true;
                            existing.CloudFileId =
                                cloudFile.Id;
                            existing.Location =
                                "Local + Cloud";

                            if (cloudFile.ModifiedTime.HasValue &&
                                (!existing.ModifiedAt.HasValue ||
                                 cloudFile.ModifiedTime >
                                 existing.ModifiedAt))
                            {
                                existing.ModifiedAt =
                                    cloudFile.ModifiedTime;
                            }
                        }
                        else
                        {
                            filesByPath[cloudFile.RelativePath] =
                                new PatientFileItem
                                {
                                    Name = cloudFile.Name,
                                    RelativePath =
                                        cloudFile.RelativePath,
                                    Size = cloudFile.Size,
                                    ModifiedAt =
                                        cloudFile.ModifiedTime,
                                    Location = "Cloud",
                                    CloudFileId =
                                        cloudFile.Id,
                                    ExistsLocally = false,
                                    ExistsInCloud = true
                                };
                        }
                    }
                }

                if (SelectedPatient?.Id != patient.Id)
                {
                    return;
                }

                PatientFiles.Clear();

                foreach (var file in filesByPath.Values
                             .OrderBy(file => file.RelativePath))
                {
                    PatientFiles.Add(file);
                }

                StatusMessage =
                    $"Loaded {PatientFiles.Count} files for " +
                    $"{patient.LastName} {patient.FirstName}.";
            }
            catch (Exception ex)
            {
                if (SelectedPatient?.Id == patient?.Id)
                {
                    StatusMessage =
                        $"Load files failed: {GetExceptionMessage(ex)}";
                }
            }
        }

        private async Task AddFileAsync()
        {
            var patient = SelectedPatient;

            try
            {
                if (patient == null)
                {
                    StatusMessage =
                        "Please select a patient first.";
                    return;
                }

                if (string.IsNullOrWhiteSpace(
                        patient.LocalFolderPath))
                {
                    StatusMessage =
                        "The selected patient has no local folder.";
                    return;
                }

                var dialog = new WpfOpenFileDialog
                {
                    Title = "Select a medical file",

                    Filter =
                        "Supported files|" +
                        "*.pdf;*.dcm;*.dicom;*.png;*.jpg;*.jpeg;" +
                        "*.doc;*.docx;*.txt;*.csv;*.xml|" +
                        "DICOM files|*.dcm;*.dicom|" +
                        "All files|*.*",

                    Multiselect = false
                };

                if (dialog.ShowDialog() != true)
                {
                    return;
                }

                Directory.CreateDirectory(
                    patient.LocalFolderPath);

                var fileName =
                    Path.GetFileName(dialog.FileName);

                var destinationPath =
                    Path.Combine(
                        patient.LocalFolderPath,
                        fileName);

                if (File.Exists(destinationPath))
                {
                    var overwriteResult =
                        WpfMessageBox.Show(
                            $"A file named '{fileName}' already exists. " +
                            "Do you want to replace it?",
                            "Replace file",
                            WpfMessageBoxButton.YesNo,
                            WpfMessageBoxImage.Question);

                    if (overwriteResult !=
                        WpfMessageBoxResult.Yes)
                    {
                        StatusMessage =
                            "Add file cancelled.";
                        return;
                    }
                }

                File.Copy(
                    dialog.FileName,
                    destinationPath,
                    overwrite: true);

                await LoadFilesAsync();

                StatusMessage =
                    $"File '{fileName}' was added locally. " +
                    "Run the patient's sync job to upload it to Google Drive.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Add file failed: {GetExceptionMessage(ex)}";
            }
        }

        private async Task OpenFileAsync()
        {
            var patient = SelectedPatient;
            var selectedFile = SelectedFile;

            try
            {
                if (patient == null)
                {
                    StatusMessage =
                        "Please select a patient first.";
                    return;
                }

                if (selectedFile == null)
                {
                    StatusMessage =
                        "Please select a file first.";
                    return;
                }

                var localPath =
                    selectedFile.LocalPath;

                if (string.IsNullOrWhiteSpace(localPath) ||
                    !File.Exists(localPath))
                {
                    if (string.IsNullOrWhiteSpace(
                            selectedFile.CloudFileId))
                    {
                        StatusMessage =
                            "The selected file is not available locally or in Google Drive.";
                        return;
                    }

                    if (string.IsNullOrWhiteSpace(
                            patient.LocalFolderPath))
                    {
                        StatusMessage =
                            "The selected patient does not have a local folder.";
                        return;
                    }

                    var relativeLocalPath =
                        selectedFile.RelativePath.Replace(
                            '/',
                            Path.DirectorySeparatorChar);

                    localPath =
                        Path.Combine(
                            patient.LocalFolderPath,
                            relativeLocalPath);

                    StatusMessage =
                        "Downloading the file from Google Drive...";

                    await _cloudStorageService
                        .DownloadFileAsync(
                            selectedFile.CloudFileId,
                            localPath);

                    if (!File.Exists(localPath))
                    {
                        StatusMessage =
                            "The file could not be downloaded.";
                        return;
                    }
                }

                var pathExtension =
                    Path.GetExtension(localPath)?.Trim();

                var nameExtension =
                    Path.GetExtension(selectedFile.Name)?.Trim();

                var isDicomFile =
                    string.Equals(
                        pathExtension,
                        ".dcm",
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                        pathExtension,
                        ".dicom",
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                        nameExtension,
                        ".dcm",
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                        nameExtension,
                        ".dicom",
                        StringComparison.OrdinalIgnoreCase);

                if (isDicomFile)
                {
                    StatusMessage =
                        $"Opening DICOM file '{selectedFile.Name}'...";

                    var viewerWindow =
                        new DicomViewerWindow(localPath);

                    var mainWindow =
                        System.Windows.Application.Current.MainWindow;

                    if (mainWindow != null &&
                        mainWindow.IsVisible)
                    {
                        viewerWindow.Owner = mainWindow;
                    }

                    viewerWindow.ShowDialog();

                    StatusMessage =
                        $"DICOM file '{selectedFile.Name}' was opened.";

                    return;
                }

                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName = localPath,
                        UseShellExecute = true
                    });

                StatusMessage =
                    $"Opened '{selectedFile.Name}'.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Open file failed: {GetExceptionMessage(ex)}";
            }
        }

        private async Task RenameFileAsync()
        {
            var selectedFile = SelectedFile;

            try
            {
                if (selectedFile == null)
                {
                    StatusMessage =
                        "Please select a file first.";
                    return;
                }

                if (!selectedFile.ExistsLocally ||
                    string.IsNullOrWhiteSpace(
                        selectedFile.LocalPath) ||
                    !File.Exists(selectedFile.LocalPath))
                {
                    StatusMessage =
                        "Only local files can be renamed. " +
                        "Open the cloud file first to download it locally.";
                    return;
                }

                var newName =
                    Interaction.InputBox(
                        "Enter the new file name, including the extension:",
                        "Rename file",
                        selectedFile.Name);

                newName = newName.Trim();

                if (string.IsNullOrWhiteSpace(newName))
                {
                    StatusMessage =
                        "Rename cancelled.";
                    return;
                }

                if (newName.IndexOfAny(
                        Path.GetInvalidFileNameChars()) >= 0)
                {
                    StatusMessage =
                        "The new file name contains invalid characters.";
                    return;
                }

                if (string.Equals(
                        newName,
                        selectedFile.Name,
                        StringComparison.OrdinalIgnoreCase))
                {
                    StatusMessage =
                        "The file already has this name.";
                    return;
                }

                var oldLocalPath =
                    selectedFile.LocalPath;

                var parentFolder =
                    Path.GetDirectoryName(oldLocalPath);

                if (string.IsNullOrWhiteSpace(parentFolder))
                {
                    StatusMessage =
                        "Could not determine the file folder.";
                    return;
                }

                var newLocalPath =
                    Path.Combine(
                        parentFolder,
                        newName);

                if (File.Exists(newLocalPath))
                {
                    StatusMessage =
                        "A local file with this name already exists.";
                    return;
                }

                File.Move(
                    oldLocalPath,
                    newLocalPath);

                await LoadFilesAsync();

                StatusMessage =
                    $"File renamed locally to '{newName}'. " +
                    "Run the patient's sync job to apply the change in Google Drive.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Rename file failed: {GetExceptionMessage(ex)}";
            }
        }

        private async Task DeleteFileAsync()
        {
            var selectedFile = SelectedFile;

            try
            {
                if (selectedFile == null)
                {
                    StatusMessage =
                        "Please select a file first.";
                    return;
                }

                if (!selectedFile.ExistsLocally ||
                    string.IsNullOrWhiteSpace(
                        selectedFile.LocalPath) ||
                    !File.Exists(selectedFile.LocalPath))
                {
                    StatusMessage =
                        "Only local files can be deleted in manual sync mode. " +
                        "The selected file currently exists only in Google Drive.";
                    return;
                }

                var fileName =
                    selectedFile.Name;

                var confirmation =
                    WpfMessageBox.Show(
                        $"Delete '{fileName}' from the local patient folder? " +
                        "The file will be removed from Google Drive when the sync job is run.",
                        "Delete local file",
                        WpfMessageBoxButton.YesNo,
                        WpfMessageBoxImage.Warning);

                if (confirmation !=
                    WpfMessageBoxResult.Yes)
                {
                    StatusMessage =
                        "Delete cancelled.";
                    return;
                }

                File.Delete(
                    selectedFile.LocalPath);

                await LoadFilesAsync();

                StatusMessage =
                    $"File '{fileName}' was deleted locally. " +
                    "Run the patient's sync job to remove it from Google Drive.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Delete file failed: {GetExceptionMessage(ex)}";
            }
        }

        private static string GetExceptionMessage(
            Exception exception)
        {
            var currentException =
                exception;

            while (currentException.InnerException != null)
            {
                currentException =
                    currentException.InnerException;
            }

            return currentException.Message;
        }
    }
}
