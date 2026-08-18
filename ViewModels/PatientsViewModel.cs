using Sync___Proiect_de_licenta.Data.Repositories;
using Sync___Proiect_de_licenta.Helpers;
using Sync___Proiect_de_licenta.Models;
using Sync___Proiect_de_licenta.Services;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Windows.Input;

namespace Sync___Proiect_de_licenta.ViewModels
{
    public class PatientsViewModel : BaseViewModel
    {
        private readonly IPatientRepository _patientRepository;
        private readonly ISyncJobRepository _syncJobRepository;
        private readonly ICloudStorageService _cloudStorageService;

        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _phoneNumber = string.Empty;
        private string _email = string.Empty;

        private string _localRootFolderPath =
            @"C:\Users\andre\Desktop\Patients";

        private string _cloudRootFolderId = string.Empty;
        private string _statusMessage = "Ready.";
        private Patient? _selectedPatient;

        public PatientsViewModel(
            IPatientRepository patientRepository,
            ISyncJobRepository syncJobRepository,
            ICloudStorageService cloudStorageService)
        {
            _patientRepository = patientRepository;
            _syncJobRepository = syncJobRepository;
            _cloudStorageService = cloudStorageService;

            BrowseRootFolderCommand =
                new RelayCommand(_ => BrowseRootFolder());

            AddPatientCommand =
                new AsyncRelayCommand(_ => AddPatientAsync());

            DeletePatientCommand =
                new AsyncRelayCommand(_ => DeletePatientAsync());

            LoadPatientsCommand =
                new AsyncRelayCommand(_ => LoadPatientsAsync());

            _ = LoadPatientsAsync();
        }

        public ObservableCollection<Patient> Patients { get; } = new();

        public string FirstName
        {
            get => _firstName;
            set => SetProperty(ref _firstName, value);
        }

        public string LastName
        {
            get => _lastName;
            set => SetProperty(ref _lastName, value);
        }

        public string PhoneNumber
        {
            get => _phoneNumber;
            set => SetProperty(ref _phoneNumber, value);
        }

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string LocalRootFolderPath
        {
            get => _localRootFolderPath;
            set => SetProperty(ref _localRootFolderPath, value);
        }

        public string CloudRootFolderId
        {
            get => _cloudRootFolderId;
            set => SetProperty(ref _cloudRootFolderId, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public Patient? SelectedPatient
        {
            get => _selectedPatient;
            set => SetProperty(ref _selectedPatient, value);
        }

        public ICommand BrowseRootFolderCommand { get; }

        public ICommand AddPatientCommand { get; }

        public ICommand DeletePatientCommand { get; }

        public ICommand LoadPatientsCommand { get; }

        private void BrowseRootFolder()
        {
            using var dialog =
                new System.Windows.Forms.FolderBrowserDialog
                {
                    Description =
                        "Select root folder for patient folders",

                    UseDescriptionForTitle = true
                };

            if (dialog.ShowDialog() ==
                System.Windows.Forms.DialogResult.OK)
            {
                LocalRootFolderPath =
                    dialog.SelectedPath;

                StatusMessage =
                    $"Selected root folder: {LocalRootFolderPath}";
            }
        }

        private async Task LoadPatientsAsync()
        {
            try
            {
                var patients =
                    await _patientRepository.GetAllAsync();

                Patients.Clear();

                foreach (var patient in patients)
                {
                    Patients.Add(patient);
                }

                StatusMessage =
                    $"Loaded {Patients.Count} patients.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Load patients failed: {GetExceptionMessage(ex)}";
            }
        }

        private async Task AddPatientAsync()
        {
            try
            {
                if (!ValidatePatientInput(
                        out var validationError))
                {
                    StatusMessage = validationError;
                    return;
                }

                var firstName =
                    FirstName.Trim();

                var lastName =
                    LastName.Trim();

                var phoneNumber =
                    PhoneNumber.Trim();

                var normalizedPhoneNumber =
                    NormalizePhoneNumber(phoneNumber);

                var email =
                    string.IsNullOrWhiteSpace(Email)
                        ? null
                        : Email.Trim();

                var localRootFolderPath =
                    LocalRootFolderPath.Trim();

                var cloudRootFolderId =
                    CloudRootFolderId.Trim();

                var folderName =
                    BuildPatientFolderName(
                        firstName,
                        lastName,
                        normalizedPhoneNumber);

                var localFolderPath =
                    Path.Combine(
                        localRootFolderPath,
                        folderName);

                Directory.CreateDirectory(
                    localFolderPath);

                var cloudFolderId =
                    await _cloudStorageService
                        .EnsureFolderPathExistsAsync(
                            cloudRootFolderId,
                            folderName);

                if (!string.IsNullOrWhiteSpace(email))
                {
                    await _cloudStorageService
                        .ShareFolderWithUserAsync(
                            cloudFolderId,
                            email);
                }

                var patient = new Patient
                {
                    FirstName = firstName,
                    LastName = lastName,

                    // Păstrat intern pentru compatibilitate cu
                    // baza de date și funcțiile existente.
                    PatientCode = normalizedPhoneNumber,

                    Email = email,
                    LocalFolderPath = localFolderPath,
                    CloudFolderId = cloudFolderId,
                    CreatedAt = DateTime.Now
                };

                await _patientRepository.AddAsync(
                    patient);

                var syncJob = new SyncJob
                {
                    Name =
                        $"Patient sync - " +
                        $"{patient.LastName} " +
                        $"{patient.FirstName}",

                    LocalFolderPath =
                        patient.LocalFolderPath,

                    CloudFolderId =
                        patient.CloudFolderId ??
                        string.Empty,

                    CloudFolderName =
                        folderName,

                    Direction =
                        SyncDirection.LocalToCloud,

                    CreatedAt =
                        DateTime.Now,

                    IsEnabled =
                        true
                };

                await _syncJobRepository.AddAsync(
                    syncJob);

                Patients.Insert(
                    0,
                    patient);

                SelectedPatient =
                    patient;

                FirstName =
                    string.Empty;

                LastName =
                    string.Empty;

                PhoneNumber =
                    string.Empty;

                Email =
                    string.Empty;

                StatusMessage =
                    "Patient added. Local and cloud folders, " +
                    "sync job and patient access were created.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Add patient failed: " +
                    $"{GetExceptionMessage(ex)}";
            }
        }

        private async Task DeletePatientAsync()
        {
            try
            {
                if (SelectedPatient == null)
                {
                    StatusMessage =
                        "Please select a patient first.";

                    return;
                }

                var patientId =
                    SelectedPatient.Id;

                await _patientRepository.DeleteAsync(
                    patientId);

                Patients.Remove(
                    SelectedPatient);

                SelectedPatient =
                    null;

                StatusMessage =
                    $"Patient {patientId} deleted from database.";
            }
            catch (Exception ex)
            {
                StatusMessage =
                    $"Delete patient failed: " +
                    $"{GetExceptionMessage(ex)}";
            }
        }

        private static string BuildPatientFolderName(
            string firstName,
            string lastName,
            string normalizedPhoneNumber)
        {
            var rawName =
                $"{lastName.Trim()}_" +
                $"{firstName.Trim()}_" +
                $"{normalizedPhoneNumber}";

            foreach (var invalidChar in
                     Path.GetInvalidFileNameChars())
            {
                rawName =
                    rawName.Replace(
                        invalidChar,
                        '_');
            }

            return rawName;
        }

        private bool ValidatePatientInput(
            out string errorMessage)
        {
            return ValidatePatientInput(
                FirstName,
                LastName,
                PhoneNumber,
                Email,
                LocalRootFolderPath,
                CloudRootFolderId,
                out errorMessage);
        }

        private static bool ValidatePatientInput(
            string firstName,
            string lastName,
            string phoneNumber,
            string email,
            string localRootFolderPath,
            string cloudRootFolderId,
            out string errorMessage)
        {
            errorMessage =
                string.Empty;

            firstName =
                firstName.Trim();

            lastName =
                lastName.Trim();

            phoneNumber =
                phoneNumber.Trim();

            email =
                email.Trim();

            localRootFolderPath =
                localRootFolderPath.Trim();

            cloudRootFolderId =
                cloudRootFolderId.Trim();

            if (!IsValidPersonName(firstName))
            {
                errorMessage =
                    "First name is required and must contain " +
                    "between 2 and 50 valid characters.";

                return false;
            }

            if (!IsValidPersonName(lastName))
            {
                errorMessage =
                    "Last name is required and must contain " +
                    "between 2 and 50 valid characters.";

                return false;
            }

            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                errorMessage =
                    "Phone number is required.";

                return false;
            }

            if (!IsValidPhoneNumber(phoneNumber))
            {
                errorMessage =
                    "Please enter a valid Romanian phone number.";

                return false;
            }

            if (!string.IsNullOrWhiteSpace(email) &&
                !IsValidEmail(email))
            {
                errorMessage =
                    "Invalid email address.";

                return false;
            }

            if (!IsValidLocalRootFolder(
                    localRootFolderPath,
                    out var folderError))
            {
                errorMessage =
                    folderError;

                return false;
            }

            if (!IsValidGoogleDriveFolderId(
                    cloudRootFolderId))
            {
                errorMessage =
                    "Google Drive root folder ID is required " +
                    "and must contain only letters, digits, '-' or '_'.";

                return false;
            }

            return true;
        }

        private static bool IsValidPersonName(
            string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            name =
                name.Trim();

            if (name.Length < 2 ||
                name.Length > 50)
            {
                return false;
            }

            if (name.Any(char.IsControl))
            {
                return false;
            }

            var invalidFileNameChars =
                Path.GetInvalidFileNameChars();

            if (name.Any(character =>
                    invalidFileNameChars.Contains(character)))
            {
                return false;
            }

            return true;
        }

        private static bool IsValidPhoneNumber(
            string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                return false;
            }

            var normalizedPhoneNumber =
                NormalizePhoneNumber(phoneNumber);

            return Regex.IsMatch(
                normalizedPhoneNumber,
                @"^(07\d{8}|407\d{8}|00407\d{8})$");
        }

        private static string NormalizePhoneNumber(
                string phoneNumber)
        {
            var compactPhoneNumber =
                Regex.Replace(
                    phoneNumber.Trim(),
                    @"[\s\-\(\)]",
                    string.Empty);

            if (compactPhoneNumber.StartsWith("+40"))
            {
                compactPhoneNumber =
                    "0" + compactPhoneNumber[3..];
            }
            else if (compactPhoneNumber.StartsWith("0040"))
            {
                compactPhoneNumber =
                    "0" + compactPhoneNumber[4..];
            }

            return compactPhoneNumber;
        }

        private static bool IsValidEmail(
            string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            email =
                email.Trim();

            try
            {
                var address =
                    new MailAddress(email);

                return string.Equals(
                    address.Address,
                    email,
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsValidLocalRootFolder(
            string folderPath,
            out string errorMessage)
        {
            errorMessage =
                string.Empty;

            if (string.IsNullOrWhiteSpace(folderPath))
            {
                errorMessage =
                    "Please select a local root folder " +
                    "for patient files.";

                return false;
            }

            folderPath =
                folderPath.Trim();

            if (!Directory.Exists(folderPath))
            {
                errorMessage =
                    "The selected local root folder does not exist.";

                return false;
            }

            try
            {
                Directory.GetFiles(folderPath);
            }
            catch (UnauthorizedAccessException)
            {
                errorMessage =
                    "The application does not have permission " +
                    "to access the selected local root folder.";

                return false;
            }
            catch (Exception ex)
            {
                errorMessage =
                    $"The selected local root folder is not valid: " +
                    $"{ex.Message}";

                return false;
            }

            return true;
        }

        private static bool IsValidGoogleDriveFolderId(
            string folderId)
        {
            if (string.IsNullOrWhiteSpace(folderId))
            {
                return false;
            }

            folderId =
                folderId.Trim();

            return Regex.IsMatch(
                folderId,
                @"^[A-Za-z0-9_-]{10,200}$");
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
