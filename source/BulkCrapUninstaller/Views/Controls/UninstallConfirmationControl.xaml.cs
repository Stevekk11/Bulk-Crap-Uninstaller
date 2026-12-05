using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using BulkCrapUninstaller.Functions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed class ConfirmationEntry
    {
        public ConfirmationEntry(BulkUninstallEntry entry)
        {
            Entry = entry;
            Enabled = true;
        }

        public bool Enabled { get; set; }
        public BulkUninstallEntry Entry { get; }
        public bool CanBeSilent => Entry.UninstallerEntry.QuietUninstallPossible;
        public string DisplayName => Entry.UninstallerEntry.DisplayName;
        public string InstallLocation => Entry.UninstallerEntry.InstallLocation ?? string.Empty;

        public bool IsSilent
        {
            get => Entry.IsSilentPossible;
            set => Entry.IsSilentPossible = value && Entry.UninstallerEntry.QuietUninstallPossible;
        }
    }

    public sealed partial class UninstallConfirmationControl : UserControl
    {
        private readonly ObservableCollection<ConfirmationEntry> _entries = new();

        public UninstallConfirmationControl()
        {
            InitializeComponent();
            ConfirmListView.ItemsSource = _entries;
        }

        public IEnumerable<BulkUninstallEntry> GetResults() =>
            _entries.Where(x => x.Enabled).Select(x => x.Entry);

        public void SetRelatedApps(IEnumerable<BulkUninstallEntry> items)
        {
            _entries.Clear();
            foreach (var item in items)
                _entries.Add(new ConfirmationEntry(item));
        }

        private void SortIntelligentlyButton_Click(object sender, RoutedEventArgs e)
        {
            var sorted = AppUninstaller.SortIntelligently(_entries, x => x.Entry).ToList();
            _entries.Clear();
            foreach (var item in sorted)
                _entries.Add(item);
        }
    }
}
