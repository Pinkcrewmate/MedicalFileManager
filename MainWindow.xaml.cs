using Sync___Proiect_de_licenta.Views;
using System.Windows;

namespace Sync___Proiect_de_licenta
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            MainContent.Content = new PatientsView();
        }

        private void PatientsButton_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new PatientsView();
        }

        private void SyncJobsButton_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new SyncJobsView();
        }

        private void PatientFilesButton_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new PatientFilesView();
        }
    }
}