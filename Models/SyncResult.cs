namespace Sync___Proiect_de_licenta.Models
{
    public class SyncResult
    {
        public SyncStatus Status { get; set; } = SyncStatus.Pending;

        public int UploadedFiles { get; set; }

        public int DownloadedFiles { get; set; }

        public int SkippedFiles { get; set; }

        public int DeletedFiles { get; set; }

        public int FailedFiles { get; set; }

        public List<string> Errors { get; set; } = new();

        public string Message { get; set; } = string.Empty;

        public bool HasErrors => Errors.Any();
    }
}
