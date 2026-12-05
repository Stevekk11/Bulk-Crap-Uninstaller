using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using UninstallTools;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed class RelatedApplicationEntry
    {
        public RelatedApplicationEntry(ApplicationUninstallerEntry entry, IEnumerable<ApplicationUninstallerEntry> relatedEntries)
        {
            Entry = entry;
            RelatedEntries = relatedEntries.OrderBy(x => x.DisplayName).ToList();
            RelatedNames = string.Join(", ", RelatedEntries.Select(x => x.DisplayName));
        }

        public bool Enabled { get; set; }
        public ApplicationUninstallerEntry Entry { get; }
        public IEnumerable<ApplicationUninstallerEntry> RelatedEntries { get; }
        public string Name => Entry.DisplayName;
        public string RelatedNames { get; }
    }

    public sealed partial class RelatedUninstallerAdderControl : UserControl
    {
        private readonly ObservableCollection<RelatedApplicationEntry> _entries = new();

        public RelatedUninstallerAdderControl()
        {
            InitializeComponent();
            RelatedListView.ItemsSource = _entries;
        }

        public IEnumerable<ApplicationUninstallerEntry> GetResults() =>
            _entries.Where(x => x.Enabled).Select(x => x.Entry);

        public void SetRelatedApps(IEnumerable<RelatedApplicationEntry> items)
        {
            _entries.Clear();
            foreach (var item in items
                         .OrderBy(x => x.RelatedEntries.FirstOrDefault()?.DisplayName ?? string.Empty)
                         .ThenBy(x => x.Entry.DisplayName))
            {
                _entries.Add(item);
            }
        }
    }
}
