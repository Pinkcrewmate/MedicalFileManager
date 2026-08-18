using FellowOakDicom;
using FellowOakDicom.Imaging;
using Sync___Proiect_de_licenta.Helpers;
using System.IO;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sync___Proiect_de_licenta.ViewModels
{
    public class DicomViewerViewModel : BaseViewModel
    {
        private DicomImage? _dicomImage;

        private ImageSource? _imageSource;
        private string _fileName = string.Empty;
        private string _patientName = "Unknown";
        private string _patientId = "Unknown";
        private string _modality = "Unknown";
        private string _studyDate = "Unknown";
        private string _studyDescription = "Unknown";
        private string _seriesDescription = "Unknown";
        private string _statusMessage = "No DICOM file loaded.";

        private int _currentFrameIndex;
        private int _frameCount;

        public DicomViewerViewModel()
        {
            PreviousFrameCommand =
                new RelayCommand(_ => ShowPreviousFrame());

            NextFrameCommand =
                new RelayCommand(_ => ShowNextFrame());
        }

        public ImageSource? ImageSource
        {
            get => _imageSource;
            private set => SetProperty(ref _imageSource, value);
        }

        public string FileName
        {
            get => _fileName;
            private set => SetProperty(ref _fileName, value);
        }

        public string PatientName
        {
            get => _patientName;
            private set => SetProperty(ref _patientName, value);
        }

        public string PatientId
        {
            get => _patientId;
            private set => SetProperty(ref _patientId, value);
        }

        public string Modality
        {
            get => _modality;
            private set => SetProperty(ref _modality, value);
        }

        public string StudyDate
        {
            get => _studyDate;
            private set => SetProperty(ref _studyDate, value);
        }

        public string StudyDescription
        {
            get => _studyDescription;
            private set => SetProperty(ref _studyDescription, value);
        }

        public string SeriesDescription
        {
            get => _seriesDescription;
            private set => SetProperty(ref _seriesDescription, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public int CurrentFrameNumber
        {
            get => _frameCount == 0
                ? 0
                : _currentFrameIndex + 1;
        }

        public int FrameCount
        {
            get => _frameCount;

            private set
            {
                if (SetProperty(ref _frameCount, value))
                {
                    OnPropertyChanged(nameof(CurrentFrameNumber));
                    OnPropertyChanged(nameof(FrameInformation));
                    OnPropertyChanged(nameof(HasMultipleFrames));
                }
            }
        }

        public string FrameInformation =>
            FrameCount == 0
                ? "No frames"
                : $"Frame {CurrentFrameNumber} of {FrameCount}";

        public bool HasMultipleFrames => FrameCount > 1;

        public ICommand PreviousFrameCommand { get; }

        public ICommand NextFrameCommand { get; }

        public void LoadDicomFile(string filePath)
        {
            try
            {
                ClearViewer();

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    StatusMessage = "The DICOM file path is empty.";
                    return;
                }

                if (!File.Exists(filePath))
                {
                    StatusMessage =
                        "The selected DICOM file does not exist locally.";
                    return;
                }

                if (!string.Equals(
                        Path.GetExtension(filePath),
                        ".dcm",
                        StringComparison.OrdinalIgnoreCase))
                {
                    StatusMessage =
                        "The selected file does not have the .dcm extension.";
                    return;
                }

                StatusMessage = "Loading DICOM file...";

                var dicomFile = DicomFile.Open(filePath);
                var dataset = dicomFile.Dataset;

                _dicomImage = new DicomImage(dataset);

                FileName = Path.GetFileName(filePath);

                PatientName = GetStringValue(
                    dataset,
                    DicomTag.PatientName);

                PatientId = GetStringValue(
                    dataset,
                    DicomTag.PatientID);

                Modality = GetStringValue(
                    dataset,
                    DicomTag.Modality);

                StudyDate = FormatDicomDate(
                    GetStringValue(
                        dataset,
                        DicomTag.StudyDate));

                StudyDescription = GetStringValue(
                    dataset,
                    DicomTag.StudyDescription);

                SeriesDescription = GetStringValue(
                    dataset,
                    DicomTag.SeriesDescription);

                FrameCount = Math.Max(
                    1,
                    _dicomImage.NumberOfFrames);

                _currentFrameIndex = 0;

                RenderCurrentFrame();

                StatusMessage =
                    $"DICOM file '{FileName}' loaded successfully.";
            }
            catch (Exception ex)
            {
                ClearViewer();

                StatusMessage =
                    $"Could not load DICOM file: " +
                    $"{GetExceptionMessage(ex)}";
            }
        }

        private void ShowPreviousFrame()
        {
            if (_dicomImage == null ||
                FrameCount <= 1)
            {
                return;
            }

            if (_currentFrameIndex <= 0)
            {
                _currentFrameIndex = FrameCount - 1;
            }
            else
            {
                _currentFrameIndex--;
            }

            RenderCurrentFrame();
        }

        private void ShowNextFrame()
        {
            if (_dicomImage == null ||
                FrameCount <= 1)
            {
                return;
            }

            if (_currentFrameIndex >= FrameCount - 1)
            {
                _currentFrameIndex = 0;
            }
            else
            {
                _currentFrameIndex++;
            }

            RenderCurrentFrame();
        }

        private void RenderCurrentFrame()
        {
            if (_dicomImage == null)
            {
                ImageSource = null;
                return;
            }

            try
            {
                using var renderedImage =
                    _dicomImage.RenderImage(
                        _currentFrameIndex);

                var bitmap =
                    renderedImage.As<WriteableBitmap>();

                if (bitmap.CanFreeze)
                {
                    bitmap.Freeze();
                }

                ImageSource = bitmap;

                OnPropertyChanged(
                    nameof(CurrentFrameNumber));

                OnPropertyChanged(
                    nameof(FrameInformation));
            }
            catch (Exception ex)
            {
                ImageSource = null;

                StatusMessage =
                    $"Could not render DICOM frame: " +
                    $"{GetExceptionMessage(ex)}";
            }
        }

        private void ClearViewer()
        {
            _dicomImage = null;
            _currentFrameIndex = 0;

            ImageSource = null;
            FileName = string.Empty;
            PatientName = "Unknown";
            PatientId = "Unknown";
            Modality = "Unknown";
            StudyDate = "Unknown";
            StudyDescription = "Unknown";
            SeriesDescription = "Unknown";
            FrameCount = 0;
        }

        private static string GetStringValue(
            DicomDataset dataset,
            DicomTag tag)
        {
            return dataset.GetSingleValueOrDefault(
                tag,
                "Unknown");
        }

        private static string FormatDicomDate(
            string value)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                value == "Unknown")
            {
                return "Unknown";
            }

            if (DateTime.TryParseExact(
                    value,
                    "yyyyMMdd",
                    null,
                    System.Globalization.DateTimeStyles.None,
                    out var parsedDate))
            {
                return parsedDate.ToString("dd.MM.yyyy");
            }

            return value;
        }

        private static string GetExceptionMessage(
            Exception exception)
        {
            var currentException = exception;

            while (currentException.InnerException != null)
            {
                currentException =
                    currentException.InnerException;
            }

            return currentException.Message;
        }
    }
}
