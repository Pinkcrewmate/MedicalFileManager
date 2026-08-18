using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sync___Proiect_de_licenta.Models
{
    public enum SyncOperationType
    {
        Upload = 1,
        Download = 2,
        UpdateCloud = 3,
        UpdateLocal = 4,
        DeleteCloud = 5,
        DeleteLocal = 6,
        Skip = 7,
        Conflict = 8
    }
}
