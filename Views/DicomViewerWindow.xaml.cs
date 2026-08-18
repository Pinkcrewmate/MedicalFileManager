using Sync___Proiect_de_licenta.ViewModels;
using System.Windows;

namespace Sync___Proiect_de_licenta.Views
{
    public partial class DicomViewerWindow : Window
    {
        private readonly DicomViewerViewModel _viewModel;

        public DicomViewerWindow(string dicomFilePath)
        {
            InitializeComponent();

            _viewModel = new DicomViewerViewModel();

            DataContext = _viewModel;

            Loaded += (_, _) =>
            {
                _viewModel.LoadDicomFile(dicomFilePath);
            };
        }
    }
}