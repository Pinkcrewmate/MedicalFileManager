using Sync___Proiect_de_licenta.Models;
using System.Globalization;
using System.Windows.Data;

namespace Sync___Proiect_de_licenta.Helpers
{
    public class SyncDirectionDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                SyncDirection.LocalToCloud => "Local folder → Google Drive",
                SyncDirection.CloudToLocal => "Google Drive → Local folder",
                SyncDirection.Bidirectional => "Bidirectional synchronization",
                _ => value?.ToString() ?? string.Empty
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "Local folder → Google Drive" => SyncDirection.LocalToCloud,
                "Google Drive → Local folder" => SyncDirection.CloudToLocal,
                "Bidirectional synchronization" => SyncDirection.Bidirectional,
                _ => System.Windows.Data.Binding.DoNothing
            };
        }
    }
}