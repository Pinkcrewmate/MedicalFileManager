using Microsoft.EntityFrameworkCore;
using Sync___Proiect_de_licenta.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Data.Repositories
{
    public class SyncJobRepository : ISyncJobRepository
    {
        private readonly AppDbContext _dbContext;

        public SyncJobRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<SyncJob>> GetAllAsync()
        {
            return await _dbContext.SyncJobs
                .OrderByDescending(job => job.CreatedAt)
                .ToListAsync();
        }

        public async Task<SyncJob?> GetByIdAsync(int id)
        {
            return await _dbContext.SyncJobs
                .Include(job => job.FileMetadataEntries)
                .Include(job => job.Logs)
                .FirstOrDefaultAsync(job => job.Id == id);
        }

        public async Task AddAsync(SyncJob syncJob)
        {
            _dbContext.SyncJobs.Add(syncJob);
            await _dbContext.SaveChangesAsync();
        }

        public async Task UpdateAsync(SyncJob syncJob)
        {
            _dbContext.SyncJobs.Update(syncJob);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var syncJob = await _dbContext.SyncJobs.FindAsync(id);

            if (syncJob == null)
            {
                return;
            }

            _dbContext.SyncJobs.Remove(syncJob);
            await _dbContext.SaveChangesAsync();
        }
    }
}
