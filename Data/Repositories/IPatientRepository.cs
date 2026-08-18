using Sync___Proiect_de_licenta.Models;

namespace Sync___Proiect_de_licenta.Data.Repositories
{
    public interface IPatientRepository
    {
        Task<List<Patient>> GetAllAsync();

        Task<Patient?> GetByIdAsync(int id);

        Task AddAsync(Patient patient);

        Task DeleteAsync(int id);
    }
}