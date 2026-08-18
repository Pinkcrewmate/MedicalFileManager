using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Models
{
        public class LocalFileItem
        {
            public string Name { get; set; } = string.Empty;

            public string FullPath { get; set; } = string.Empty;

            public string RelativePath { get; set; } = string.Empty;

            public string DirectoryPath { get; set; } = string.Empty;

            public long Size { get; set; }

            public DateTime LastModified { get; set; }

            public string Hash { get; set; } = string.Empty;

            public bool IsFolder { get; set; } = false;
        }
    }
