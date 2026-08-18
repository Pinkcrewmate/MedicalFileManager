using Sync___Proiect_de_licenta.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Services
{
    public interface ISyncService
    {
        Task<SyncResult> RunSyncAsync(int syncJobId);
    }
}
