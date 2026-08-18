using Microsoft.EntityFrameworkCore;
using Sync___Proiect_de_licenta.Models;

namespace Sync___Proiect_de_licenta.Data.Repositories
{
    public class PatientRepository : IPatientRepository
    {
        private readonly AppDbContext _dbContext;

        public PatientRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Patient>> GetAllAsync()
        {
            return await _dbContext.Patients
                .OrderByDescending(patient => patient.CreatedAt)
                .ToListAsync();
        }

        public async Task<Patient?> GetByIdAsync(int id)
        {
            return await _dbContext.Patients
                .FirstOrDefaultAsync(patient => patient.Id == id);
        }

        public async Task AddAsync(Patient patient)
        {
            _dbContext.Patients.Add(patient);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var patient = await _dbContext.Patients.FindAsync(id);

            if (patient == null)
            {
                return;
            }

            _dbContext.Patients.Remove(patient);
            await _dbContext.SaveChangesAsync();
        }
    }
}