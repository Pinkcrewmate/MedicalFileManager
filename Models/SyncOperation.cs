namespace Sync___Proiect_de_licenta.Models
{
    public class SyncOperation
    {
        public SyncOperationType OperationType { get; set; }

        public string RelativePath { get; set; } = string.Empty;

        public LocalFileItem? LocalFile { get; set; }

        public CloudFileItem? CloudFile { get; set; }

        public string Description { get; set; } = string.Empty;
    }
}
