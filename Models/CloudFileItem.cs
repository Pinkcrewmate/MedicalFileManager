using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Models
{
        public class CloudFileItem
        {
            public string Id { get; set; } = string.Empty;

            public string? ParentId { get; set; }

            public string Name { get; set; } = string.Empty;

            public string RelativePath { get; set; } = string.Empty;

            public bool IsFolder { get; set; }

            public string MimeType { get; set; } = string.Empty;

            public long? Size { get; set; }

            public DateTime? ModifiedTime { get; set; }

            public string? WebViewLink { get; set; }
        }
    }
