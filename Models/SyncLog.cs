namespace Sync___Proiect_de_licenta.Models
{
    public class SyncLog
    {
        public int Id { get; set; }

        public int SyncJobId { get; set; }

        public SyncJob? SyncJob { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.Now;

        public DateTime? FinishedAt { get; set; }

        public SyncStatus Status { get; set; } = SyncStatus.Pending;

        public int UploadedFiles { get; set; }

        public int DownloadedFiles { get; set; }

        public int SkippedFiles { get; set; }

        public int DeletedFiles { get; set; }

        public int FailedFiles { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
