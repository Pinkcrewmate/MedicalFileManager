using FellowOakDicom;
using FellowOakDicom.Imaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sync___Proiect_de_licenta.Data;
using Sync___Proiect_de_licenta.Data.Repositories;
using Sync___Proiect_de_licenta.Services;
using Sync___Proiect_de_licenta.ViewModels;

namespace Sync___Proiect_de_licenta
{
    public partial class App : System.Windows.Application
    {
        public static ServiceProvider Services { get; private set; } = null!;

        protected override void OnStartup(
            System.Windows.StartupEventArgs e)
        {
            var serviceCollection = new ServiceCollection();

            ConfigureServices(serviceCollection);

            Services = serviceCollection.BuildServiceProvider();

            // Tell fo-dicom to use the application's DI container.
            DicomSetupBuilder.UseServiceProvider(Services);

            using (var scope = Services.CreateScope())
            {
                var dbContext =
                    scope.ServiceProvider
                        .GetRequiredService<AppDbContext>();

                dbContext.Database.Migrate();
            }

            var mainWindow =
                Services.GetRequiredService<MainWindow>();

            mainWindow.Show();

            base.OnStartup(e);
        }

        private void ConfigureServices(
            IServiceCollection services)
        {
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite(
                    "Data Source=medical_sync.db");
            });

            // fo-dicom services and WPF image rendering.
            services.AddFellowOakDicom();
            services.AddImageManager<WPFImageManager>();

            services.AddScoped<
                ISyncJobRepository,
                SyncJobRepository>();

            services.AddScoped<
                ISyncLogRepository,
                SyncLogRepository>();

            services.AddScoped<
                IPatientRepository,
                PatientRepository>();

            services.AddSingleton<MainWindow>();

            services.AddSingleton<
                IGoogleDriveAuthService,
                GoogleDriveAuthService>();

            services.AddScoped<
                ILocalStorageService,
                LocalStorageService>();

            services.AddScoped<
                ICloudStorageService,
                GoogleDriveService>();

            services.AddScoped<
                ISyncService,
                SyncService>();

            services.AddTransient<SyncJobsViewModel>();
            services.AddTransient<PatientsViewModel>();
            services.AddTransient<PatientFilesViewModel>();
        }
    }
}
