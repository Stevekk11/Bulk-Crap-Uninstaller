/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Localising;
using Klocman.WinUI;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using Windows.UI;

namespace BulkCrapUninstaller.Views
{
    public sealed class JunkItemViewModel : INotifyPropertyChanged
    {
        private bool _isChecked;

        public IJunkResult Junk { get; }
        public ConfidenceLevel ConfidenceLevel { get; }
        public string ConfidenceText { get; }
        public Brush ConfidenceBrush { get; }
        public string ApplicationName { get; }
        public string SourceName { get; }
        public string DisplayName { get; }

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            }
        }

        public JunkItemViewModel(IJunkResult junk)
        {
            Junk = junk;
            ConfidenceLevel = junk.Confidence.GetConfidence();
            ConfidenceText = ConfidenceLevel.GetLocalisedName();
            ConfidenceBrush = new SolidColorBrush(GetConfidenceColor(ConfidenceLevel));
            ApplicationName = junk.Application?.DisplayName ?? string.Empty;
            SourceName = junk.Source?.CategoryName ?? string.Empty;
            DisplayName = junk.GetDisplayName();
            _isChecked = ConfidenceLevel >= ConfidenceLevel.Good;
        }

        private static Color GetConfidenceColor(ConfidenceLevel level) => level switch
        {
            ConfidenceLevel.VeryGood => Colors.ForestGreen,
            ConfidenceLevel.Good => Colors.Teal,
            ConfidenceLevel.Questionable => Colors.DarkOrange,
            ConfidenceLevel.Bad => Colors.Crimson,
            _ => Colors.Gray
        };

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public sealed partial class JunkRemoveWindow : Window
    {
        private readonly List<JunkItemViewModel> _allItems;
        private readonly TaskCompletionSource<IEnumerable<IJunkResult>> _tcs = new();

        public JunkRemoveWindow(IEnumerable<IJunkResult> junk)
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(920, 580));
            this.SetWindowIconFromEntryExe();

            SelectionInfoTextBlock.Text = Localisable.JunkRemove_SelectionBoxText;

            _allItems = (junk ?? Array.Empty<IJunkResult>())
                .Select(x => new JunkItemViewModel(x))
                .OrderByDescending(x => x.ConfidenceLevel)
                .ThenBy(x => x.ApplicationName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            foreach (var item in _allItems)
                item.PropertyChanged += (_, _) => UpdateCounts();

            CreateBackupCheckBox.IsChecked = Settings.Default.BackupLeftovers != YesNoAsk.No;
            BackupDirTextBox.Text = string.IsNullOrWhiteSpace(Settings.Default.BackupLeftoversDirectory)
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : Settings.Default.BackupLeftoversDirectory;

            ShowLowConfidenceToggle.IsChecked = Settings.Default.MessagesShowAllBadJunk;
            RefreshDisplayedList();

            Closed += (_, _) => _tcs.TrySetResult(Array.Empty<IJunkResult>());
        }

        public static Task<IEnumerable<IJunkResult>> ShowJunkDialogAsync(Window owner, IEnumerable<IJunkResult> junk)
        {
            var win = new JunkRemoveWindow(junk);
            if (owner != null)
                win.CenterOnWindow(owner);
            win.Activate();
            return win._tcs.Task;
        }

        private void RefreshDisplayedList()
        {
            var showLow = ShowLowConfidenceToggle.IsChecked == true;
            var filtered = showLow
                ? _allItems
                : _allItems.Where(x => x.ConfidenceLevel >= ConfidenceLevel.Good).ToList();

            JunkListView.ItemsSource = filtered;
            UpdateCounts();
        }

        private void UpdateCounts()
        {
            var checkedCount = _allItems.Count(x => x.IsChecked);
            DeleteButton.Content = $"Delete Selected ({checkedCount})";
            DeleteButton.IsEnabled = checkedCount > 0;
        }

        private async void ShowLowConfidence_Click(object sender, RoutedEventArgs e)
        {
            if (ShowLowConfidenceToggle.IsChecked == true && !Settings.Default.MessagesShowAllBadJunk)
            {
                var res = await CustomMessageBox.ShowDialogAsync(this,
                    new CmbBasicSettings("Low-confidence leftovers",
                        "Show low-confidence leftovers?",
                        "Low-confidence items have a higher chance of being false positives or shared components. Review them carefully before removing.",
                        CmbIconKind.Warning,
                        Buttons.ButtonYes,
                        Buttons.ButtonNo));
                if (res != CustomMessageBox.PressedButton.Middle)
                {
                    ShowLowConfidenceToggle.IsChecked = false;
                    return;
                }
            }
            RefreshDisplayedList();
        }

        private void SelectGood_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _allItems)
                item.IsChecked = item.ConfidenceLevel >= ConfidenceLevel.Good;
            UpdateCounts();
        }

        private void SelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (JunkListView.ItemsSource is IEnumerable<JunkItemViewModel> visible)
            {
                foreach (var item in visible)
                    item.IsChecked = true;
            }
            UpdateCounts();
        }

        private void SelectNone_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in _allItems)
                item.IsChecked = false;
            UpdateCounts();
        }

        private void CheckHighlighted_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in JunkListView.SelectedItems.OfType<JunkItemViewModel>())
                item.IsChecked = true;
            UpdateCounts();
        }

        private void UncheckHighlighted_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in JunkListView.SelectedItems.OfType<JunkItemViewModel>())
                item.IsChecked = false;
            UpdateCounts();
        }

        private void OpenSelected_Click(object sender, RoutedEventArgs e)
        {
            if (JunkListView.SelectedItem is JunkItemViewModel vm)
            {
                try { vm.Junk.Open(); }
                catch (Exception ex) { PremadeDialogs.GenericError(ex); }
            }
        }

        private async void DetailsSelected_Click(object sender, RoutedEventArgs e)
        {
            if (JunkListView.SelectedItem is JunkItemViewModel vm)
            {
                await CustomMessageBox.ShowDialogAsync(this,
                    new CmbBasicSettings(Localisable.JunkRemove_Details_Title,
                        Localisable.JunkRemove_Details_Message,
                        vm.Junk.ToLongString(),
                        CmbIconKind.Information,
                        Buttons.ButtonClose));
            }
        }

        private void CopySelected_Click(object sender, RoutedEventArgs e)
        {
            var items = JunkListView.SelectedItems.OfType<JunkItemViewModel>().Select(x => x.DisplayName).ToList();
            if (items.Count == 0) return;
            var dp = new DataPackage();
            dp.SetText(string.Join(Environment.NewLine, items));
            Clipboard.SetContent(dp);
        }

        private void JunkListView_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e) => DetailsSelected_Click(sender, e);

        private async void BrowseBackupDir_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, this);
            var folder = await picker.PickSingleFolderAsync();
            if (folder != null)
            {
                BackupDirTextBox.Text = folder.Path;
                Settings.Default.BackupLeftoversDirectory = folder.Path;
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _allItems.Where(x => x.IsChecked).Select(x => x.Junk).ToList();
            if (selected.Count == 0) return;

            var wantBackup = CreateBackupCheckBox.IsChecked == true;
            if (wantBackup && Settings.Default.BackupLeftovers == YesNoAsk.Ask)
            {
                var backupAnswer = await MessageBoxes.BackupRegistryQuestionAsync(this);
                if (backupAnswer == MessageBoxes.PressedButton.Cancel) return;
                wantBackup = backupAnswer == MessageBoxes.PressedButton.Yes;
            }

            if (wantBackup)
            {
                var backupDir = Path.Combine(
                    BackupDirTextBox.Text.Trim(),
                    $"BCU_Backup_{DateTime.Now:yyyyMMdd_HHmmss}");
                try
                {
                    Directory.CreateDirectory(backupDir);
                    foreach (var item in selected)
                        item.Backup(backupDir);
                }
                catch (Exception ex)
                {
                    if (await MessageBoxes.BackupFailedQuestionAsync(ex.Message, this) == MessageBoxes.PressedButton.Cancel)
                        return;
                }
            }

            _tcs.TrySetResult(selected);
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            _tcs.TrySetResult(Array.Empty<IJunkResult>());
            Close();
        }
    }
}
