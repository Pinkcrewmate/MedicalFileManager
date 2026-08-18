using Microsoft.Extensions.DependencyInjection;
using Sync___Proiect_de_licenta.ViewModels;

namespace Sync___Proiect_de_licenta.Views
{
    public partial class PatientFilesView : System.Windows.Controls.UserControl
    {
        public PatientFilesView()
        {
            InitializeComponent();

            DataContext = App.Services.GetRequiredService<PatientFilesViewModel>();
        }
    }
}