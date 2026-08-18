using Sync___Proiect_de_licenta.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Data.Repositories
{
    public interface ISyncLogRepository
    {
        Task<List<SyncLog>> GetLogsForJobAsync(int syncJobId);

        Task AddAsync(SyncLog syncLog);

        Task<List<SyncLog>> GetRecentLogsAsync(int count = 50);
    }
}
