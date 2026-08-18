using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Models
{
        public class FileMetadata
        {
            public int Id { get; set; }

            public int SyncJobId { get; set; }

            public SyncJob? SyncJob { get; set; }

            public string RelativePath { get; set; } = string.Empty;

            public string LocalPath { get; set; } = string.Empty;

            public string? CloudFileId { get; set; }

            public string? CloudParentFolderId { get; set; }

            public string Hash { get; set; } = string.Empty;

            public long Size { get; set; }

            public DateTime LastModifiedLocal { get; set; }

            public DateTime? LastModifiedCloud { get; set; }

            public DateTime LastSyncedAt { get; set; } = DateTime.Now;

            public bool IsDeleted { get; set; } = false;
        }
    }
