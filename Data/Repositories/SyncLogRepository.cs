using Microsoft.EntityFrameworkCore;
using Sync___Proiect_de_licenta.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Data.Repositories
{
    public class SyncLogRepository : ISyncLogRepository
    {
        private readonly AppDbContext _dbContext;

        public SyncLogRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<SyncLog>> GetLogsForJobAsync(int syncJobId)
        {
            return await _dbContext.SyncLogs
                .Where(log => log.SyncJobId == syncJobId)
                .OrderByDescending(log => log.StartedAt)
                .ToListAsync();
        }

        public async Task AddAsync(SyncLog syncLog)
        {
            _dbContext.SyncLogs.Add(syncLog);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<List<SyncLog>> GetRecentLogsAsync(int count = 50)
        {
            return await _dbContext.SyncLogs
                .Include(log => log.SyncJob)
                .OrderByDescending(log => log.StartedAt)
                .Take(count)
                .ToListAsync();
        }
    }
}
