using Microsoft.Extensions.DependencyInjection;
using Sync___Proiect_de_licenta.ViewModels;

namespace Sync___Proiect_de_licenta.Views
{
    public partial class PatientsView : System.Windows.Controls.UserControl
    {
        public PatientsView()
        {
            InitializeComponent();

            DataContext = App.Services.GetRequiredService<PatientsViewModel>();
        }
    }
}