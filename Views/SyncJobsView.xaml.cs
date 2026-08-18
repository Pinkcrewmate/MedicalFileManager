using Microsoft.Extensions.DependencyInjection;
using Sync___Proiect_de_licenta.ViewModels;

namespace Sync___Proiect_de_licenta.Views
{
    public partial class SyncJobsView : System.Windows.Controls.UserControl
    {
        public SyncJobsView()
        {
            InitializeComponent();

            DataContext = App.Services.GetRequiredService<SyncJobsViewModel>();
        }
    }
}