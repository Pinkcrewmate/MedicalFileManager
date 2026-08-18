using Sync___Proiect_de_licenta.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Data.Repositories
{
    public interface ISyncJobRepository
    {
        Task<List<SyncJob>> GetAllAsync();

        Task<SyncJob?> GetByIdAsync(int id);

        Task AddAsync(SyncJob syncJob);

        Task UpdateAsync(SyncJob syncJob);

        Task DeleteAsync(int id);
    }
}
