using Google.Apis.Drive.v3;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Services
{
    public interface IGoogleDriveAuthService
    {
        Task<DriveService> CreateDriveServiceAsync();
    }
}
