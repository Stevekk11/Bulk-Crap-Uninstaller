using System.Collections.Generic;
using System.Text.Json;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    public enum UninstallerColumnId
    {
        DisplayName = 0,
        CustomNote = 1,
        Publisher = 2,
        Certificate = 3,
        Rating = 4,
        DisplayVersion = 5,
        InstallDate = 6,
        Size = 7,
        Startup = 8,
        Is64Bit = 9,
        UninstallString = 10,
        About = 11,
        InstallSource = 12,
        InstallLocation = 13,
        UninstallerKind = 14,
        SystemComponent = 15,
        IsProtected = 16,
        Integrity = 17,
        RegistryKeyName = 18,
        Guid = 19,
        QuietUninstallString = 20
    }

    public sealed class ColumnLayoutEntry
    {
        public UninstallerColumnId Id { get; set; }
        public double Width { get; set; }
        public bool Visible { get; set; } = true;
        public int DisplayOrder { get; set; }
    }

    public sealed class ListViewColumnState
    {
        public List<ColumnLayoutEntry> Columns { get; set; } = new();

        public string ToJson() => JsonSerializer.Serialize(this);

        public static ListViewColumnState FromJson(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw[0] != '{')
                return null;
            try
            {
                return JsonSerializer.Deserialize<ListViewColumnState>(raw);
            }
            catch
            {
                return null;
            }
        }
    }
}
