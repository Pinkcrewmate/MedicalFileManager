using Microsoft.EntityFrameworkCore;
using Sync___Proiect_de_licenta.Models;

namespace Sync___Proiect_de_licenta.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<SyncJob> SyncJobs { get; set; }
        public DbSet<FileMetadata> FileMetadataEntries { get; set; }
        public DbSet<SyncLog> SyncLogs { get; set; }
        public DbSet<Patient> Patients { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureSyncJob(modelBuilder);
            ConfigureFileMetadata(modelBuilder);
            ConfigureSyncLog(modelBuilder);
            ConfigurePatient(modelBuilder);
        }

        private static void ConfigureSyncJob(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SyncJob>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.LocalFolderPath)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.CloudFolderId)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.CloudFolderName)
                    .HasMaxLength(200);

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.Property(e => e.IsEnabled)
                    .IsRequired();

                entity.HasMany(e => e.FileMetadataEntries)
                    .WithOne(e => e.SyncJob)
                    .HasForeignKey(e => e.SyncJobId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Logs)
                    .WithOne(e => e.SyncJob)
                    .HasForeignKey(e => e.SyncJobId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureFileMetadata(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<FileMetadata>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.RelativePath)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.LocalPath)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.CloudFileId)
                    .HasMaxLength(200);

                entity.Property(e => e.CloudParentFolderId)
                    .HasMaxLength(200);

                entity.Property(e => e.Hash)
                    .HasMaxLength(100);

                entity.Property(e => e.Size)
                    .IsRequired();

                entity.Property(e => e.LastModifiedLocal)
                    .IsRequired();

                entity.Property(e => e.LastSyncedAt)
                    .IsRequired();

                entity.HasIndex(e => new { e.SyncJobId, e.RelativePath })
                    .IsUnique();
            });
        }

        private static void ConfigureSyncLog(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SyncLog>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.StartedAt)
                    .IsRequired();

                entity.Property(e => e.Status)
                    .IsRequired();

                entity.Property(e => e.Message)
                    .HasMaxLength(1000);
            });
        }

        private static void ConfigurePatient(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Patient>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.PatientCode)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.PhoneNumber)
                    .HasMaxLength(50);

                entity.Property(e => e.Email)
                    .HasMaxLength(150);

                entity.Property(e => e.LocalFolderPath)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.CloudFolderId)
                    .HasMaxLength(200);

                entity.Property(e => e.CreatedAt)
                    .IsRequired();

                entity.HasIndex(e => e.PatientCode)
                    .IsUnique();
            });
        }
    }
}