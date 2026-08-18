using Sync___Proiect_de_licenta.Models;
using System.IO;

namespace Sync___Proiect_de_licenta.Services
{
    public interface ILocalStorageService
    {
        Task<List<LocalFileItem>> GetFilesRecursivelyAsync(string rootFolderPath);

        Task<Stream> OpenFileReadAsync(string filePath);

        bool FileExists(string filePath);
    }
}
