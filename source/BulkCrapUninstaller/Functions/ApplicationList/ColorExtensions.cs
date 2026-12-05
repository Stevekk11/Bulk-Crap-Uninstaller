using System.Drawing;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    internal static class ColorExtensions
    {
        public static Windows.UI.Color ToWinUIColor(this Color color)
        {
            return Windows.UI.Color.FromArgb(color.A, color.R, color.G, color.B);
        }
    }
}
