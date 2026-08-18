namespace Sync___Proiect_de_licenta.Models
{
    public class SyncJob
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string LocalFolderPath { get; set; } = string.Empty;

        public string CloudFolderId { get; set; } = string.Empty;

        public string CloudFolderName { get; set; } = string.Empty;

        public SyncDirection Direction { get; set; } = SyncDirection.LocalToCloud;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastRunAt { get; set; }

        public bool IsEnabled { get; set; } = true;

        public ICollection<FileMetadata> FileMetadataEntries { get; set; } = new List<FileMetadata>();

        public ICollection<SyncLog> Logs { get; set; } = new List<SyncLog>();
    }
}