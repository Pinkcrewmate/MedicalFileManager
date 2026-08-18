using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Models
{
        public enum SyncStatus
        {
            Pending = 1,
            InProgress = 2,
            Success = 3,
            PartialSuccess = 4,
            Failed = 5,
            Cancelled = 6
        }
    }
