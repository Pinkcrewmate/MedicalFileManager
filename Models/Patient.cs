namespace Sync___Proiect_de_licenta.Models
{
    public class Patient
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string PatientCode { get; set; } = string.Empty;

        public DateTime? DateOfBirth { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Email { get; set; }

        public string LocalFolderPath { get; set; } = string.Empty;

        public string? CloudFolderId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}