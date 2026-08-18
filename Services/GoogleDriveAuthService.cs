using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using System.IO;

namespace Sync___Proiect_de_licenta.Services
{
    public class GoogleDriveAuthService : IGoogleDriveAuthService
    {
        private static readonly string[] Scopes =
        {
            DriveService.Scope.Drive
        };

        private const string ApplicationName = "Medical Sync App";

        public async Task<DriveService> CreateDriveServiceAsync()
        {
            var credentialsPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Resources",
                "credentials.json");

            if (!File.Exists(credentialsPath))
            {
                throw new FileNotFoundException(
                    "Credentials file was not found.",
                    credentialsPath);
            }

            UserCredential credential;

            await using (var stream = new FileStream(credentialsPath, FileMode.Open, FileAccess.Read))
            {
                var tokenPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "GoogleDriveToken");

                credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                    GoogleClientSecrets.FromStream(stream).Secrets,
                    Scopes,
                    "user",
                    CancellationToken.None,
                    new FileDataStore(tokenPath, true));
            }

            return new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = ApplicationName
            });
        }
    }
}