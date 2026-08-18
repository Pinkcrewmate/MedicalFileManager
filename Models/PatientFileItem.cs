namespace Sync___Proiect_de_licenta.Models
{
    public class PatientFileItem
    {
        public string Name { get; set; } = string.Empty;

        public string RelativePath { get; set; } = string.Empty;

        public long? Size { get; set; }

        public DateTime? ModifiedAt { get; set; }

        public string Location { get; set; } = string.Empty;

        public string? LocalPath { get; set; }

        public string? CloudFileId { get; set; }

        public bool ExistsLocally { get; set; }

        public bool ExistsInCloud { get; set; }
    }
}