using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BulkCrapUninstaller.Controls;
using BulkCrapUninstaller.Functions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed partial class AdvancedClipboardCopyControl : UserControl
    {
        private IEnumerable<ApplicationUninstallerEntry> _targets = Enumerable.Empty<ApplicationUninstallerEntry>();

        public IEnumerable<ApplicationUninstallerEntry> Targets
        {
            get => _targets;
            set
            {
                _targets = value ?? Enumerable.Empty<ApplicationUninstallerEntry>();
                RefreshResult();
            }
        }

        public string PatternText
        {
            get => PatternTextBox.Text;
            set => PatternTextBox.Text = value ?? string.Empty;
        }

        public string Result => ResultsTextBox.Text;

        public AdvancedClipboardCopyControl()
        {
            InitializeComponent();
            InsertComboBox.Items.Add("Insert field...");
            foreach (var item in ClipboardCopyItem.Items)
                InsertComboBox.Items.Add(item);
            InsertComboBox.SelectedIndex = 0;
        }

        private void RefreshResult(object sender = null, RoutedEventArgs e = null)
        {
            RefreshResult();
        }

        private void RefreshResult(object sender, TextChangedEventArgs e)
        {
            RefreshResult();
        }

        private void RefreshResult()
        {
            try
            {
                var pattern = UnescapeCheckBox.IsChecked == true
                    ? Regex.Unescape(PatternTextBox.Text)
                    : PatternTextBox.Text;
                ResultsTextBox.Text = string.Join(Environment.NewLine,
                    Targets.Select(x => ClipboardCopyItem.GetStringFromPattern(pattern, x)).ToArray());
            }
            catch (Exception ex)
            {
                ResultsTextBox.Text = ex.Message;
            }
        }

        private void InsertComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (InsertComboBox.SelectedIndex <= 0) return;
            if (InsertComboBox.SelectedItem is ClipboardCopyItem x)
                PatternTextBox.SelectedText = x.Name;
            InsertComboBox.SelectedIndex = 0;
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e) => MessageBoxes.DisplayHelp();
    }
}
