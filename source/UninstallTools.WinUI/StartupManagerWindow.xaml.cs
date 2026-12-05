/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Klocman.Extensions;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using UninstallTools.Properties;
using UninstallTools.Startup;
using UninstallTools.Startup.Browser;
using UninstallTools.Startup.Normal;
using UninstallTools.Startup.Service;
using UninstallTools.Startup.Task;
using Windows.Storage.Pickers;

namespace UninstallTools.Dialogs
{
    public sealed class StartupEntryViewModel : INotifyPropertyChanged
    {
        public StartupEntryBase Entry { get; }
        public ImageSource Icon { get; set; }

        public StartupEntryViewModel(StartupEntryBase entry)
        {
            Entry = entry;
        }

        public string ProgramName => Entry.ProgramName;
        public string ParentShortName => Entry.ParentShortName;
        public string Command => Entry.Command;
        public string EnabledText => (!Entry.Disabled).ToYesNo();
        public double RowOpacity => Entry.Disabled ? 0.5 : 1.0;

        public event PropertyChangedEventHandler PropertyChanged;

        public void Refresh()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EnabledText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RowOpacity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Command)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ParentShortName)));
        }
    }

    public sealed partial class StartupManagerWindow : Window
    {
        private readonly ObservableCollection<StartupEntryViewModel> _displayedItems = new();
        private readonly Dictionary<string, ImageSource> _iconCache = new(StringComparer.OrdinalIgnoreCase);
        private List<StartupEntryBase> _allItems = new();
        private TaskCompletionSource<IEnumerable<StartupEntryBase>> _closeTcs;

        public StartupManagerWindow()
        {
            InitializeComponent();
            StartupListView.ItemsSource = _displayedItems;
            LoadingTextBlock.Text = Localisation.StartupManager_Loading;

            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(940, 560));
            this.SetWindowIconFromEntryExe();

            Closed += (_, _) => _closeTcs?.TrySetResult(_allItems);
            Activated += StartupManagerWindow_FirstActivated;
        }

        private bool _loadedOnce;
        private async void StartupManagerWindow_FirstActivated(object sender, WindowActivatedEventArgs args)
        {
            if (_loadedOnce) return;
            _loadedOnce = true;
            await ReloadItemsAsync();
        }

        private IEnumerable<StartupEntryBase> Selection =>
            StartupListView.SelectedItems.OfType<StartupEntryViewModel>().Select(x => x.Entry);

        public static async Task<IEnumerable<StartupEntryBase>> ShowManagerDialogAsync(Window owner)
        {
            var window = new StartupManagerWindow();
            window._closeTcs = new TaskCompletionSource<IEnumerable<StartupEntryBase>>();
            if (owner != null)
                window.CenterOnWindow(owner);
            window.Activate();
            return await window._closeTcs.Task;
        }

        public static StartupManagerWindow CreateStandaloneWindow()
        {
            return new StartupManagerWindow();
        }

        private async Task ReloadItemsAsync()
        {
            LoadingOverlay.Visibility = Visibility.Visible;
            RefreshButton.IsEnabled = false;
            try
            {
                _allItems = await Task.Run(() => StartupManager.GetAllStartupItems().ToList());

                foreach (var entry in _allItems)
                {
                    if (!string.IsNullOrEmpty(entry.CommandFilePath) && !_iconCache.ContainsKey(entry.CommandFilePath))
                    {
                        var bytes = UninstallToolsGlobalConfig.TryExtractAssociatedIconBytes(entry.CommandFilePath);
                        if (bytes != null)
                        {
                            var img = await WinUIWindowExtensions.LoadImageFromBytesAsync(bytes);
                            if (img != null)
                                _iconCache[entry.CommandFilePath] = img;
                        }
                    }
                }

                UpdateList();
            }
            finally
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                RefreshButton.IsEnabled = true;
            }
        }

        private void UpdateList()
        {
            _displayedItems.Clear();
            var filterIdx = FilterComboBox?.SelectedIndex ?? 0;
            var queryText = SearchTextBox?.Text?.Trim() ?? string.Empty;

            var query = _allItems.Where(item =>
                (filterIdx == 0 ||
                 (filterIdx == 1 && item is StartupEntry) ||
                 (filterIdx == 2 && item is TaskEntry) ||
                 (filterIdx == 3 && item is BrowserHelperEntry) ||
                 (filterIdx == 4 && item is ServiceEntry)) &&
                (string.IsNullOrEmpty(queryText) ||
                 (item.ProgramName?.Contains(queryText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (item.Command?.Contains(queryText, StringComparison.OrdinalIgnoreCase) ?? false)))
                .OrderBy(x => x.ProgramName);

            foreach (var item in query)
            {
                ImageSource icon = null;
                if (!string.IsNullOrEmpty(item.CommandFilePath))
                    _iconCache.TryGetValue(item.CommandFilePath, out icon);
                _displayedItems.Add(new StartupEntryViewModel(item) { Icon = icon });
            }
        }

        private void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_allItems.Count > 0) UpdateList();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_allItems.Count > 0) UpdateList();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await ReloadItemsAsync();

        private void StartupListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ExportButton.IsEnabled = StartupListView.SelectedItems.Count > 0;
        }

        private void StartupListView_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (StartupListView.SelectedItems.Count > 0)
                OpenFileLocationMenuItem_Click(sender, e);
        }

        private void StartupListView_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement fe && fe.DataContext is StartupEntryViewModel vm)
            {
                if (!StartupListView.SelectedItems.Contains(vm))
                {
                    StartupListView.SelectedItems.Clear();
                    StartupListView.SelectedItems.Add(vm);
                }
            }
        }

        private void EntryContextFlyout_Opening(object sender, object e)
        {
            MoveToRegistryMenuItem.IsEnabled = false;
            bool? enableState = null;
            bool? allUsersState = null;
            var any = false;

            foreach (var item in Selection)
            {
                any = true;
                var isEnabled = !item.Disabled;
                if (!enableState.HasValue) enableState = isEnabled;
                else if (enableState.Value != isEnabled) enableState = null;

                if (item is StartupEntry normal)
                {
                    if (!allUsersState.HasValue) allUsersState = normal.AllUsers;
                    else if (allUsersState.Value != normal.AllUsers) allUsersState = null;

                    if (!normal.IsRegKey) MoveToRegistryMenuItem.IsEnabled = true;
                }
            }

            EnableMenuItem.IsEnabled = any;
            EnableMenuItem.IsChecked = enableState == true;
            AllUsersMenuItem.IsEnabled = Selection.OfType<StartupEntry>().Any();
            AllUsersMenuItem.IsChecked = allUsersState == true;
            DeleteMenuItem.IsEnabled = any;
            RunCommandMenuItem.IsEnabled = any;
            OpenFileLocationMenuItem.IsEnabled = any;
            OpenLinkLocationMenuItem.IsEnabled = any;
            CopyMenuItem.IsEnabled = any;
            CreateBackupMenuItem.IsEnabled = any;
        }

        private void EnableMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var disable = !EnableMenuItem.IsChecked;
            foreach (var item in Selection)
            {
                try { item.Disabled = disable; }
                catch (Exception ex) { ShowSecurityOrGenericError(ex, "enabling/disabling entry", $"Entry: {item.ProgramName}"); }
            }
            UpdateList();
        }

        private void AllUsersMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var allUsers = AllUsersMenuItem.IsChecked;
            foreach (var item in Selection.OfType<StartupEntry>())
            {
                try { item.AllUsers = allUsers; }
                catch (Exception ex) { ShowSecurityOrGenericError(ex, "setting run for all users", $"Entry: {item.ProgramName}"); }
            }
            UpdateList();
        }

        private void MoveToRegistryMenuItem_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in Selection.OfType<StartupEntry>())
            {
                try { StartupEntryManager.MoveToRegistry(item); }
                catch (Exception ex) { ShowSecurityOrGenericError(ex, "moving to registry", $"Entry: {item.ProgramName}"); }
            }
            UpdateList();
        }

        private async void DeleteMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var res = await CustomMessageBox.ShowDialogAsync(this, new CmbBasicSettings(
                Localisation.StartupManager_Message_Delete_Title,
                Localisation.StartupManager_Message_Delete_Header,
                Localisation.StartupManager_Message_Delete_Details,
                CmbIconKind.Question,
                "Remove",
                "Cancel"));

            if (res == CustomMessageBox.PressedButton.Middle)
            {
                foreach (var item in Selection.ToList())
                {
                    try { item.Delete(); }
                    catch (Exception ex) { ShowSecurityOrGenericError(ex, "deleting startup entry", $"Entry: {item.ProgramName}"); }
                }
                await ReloadItemsAsync();
            }
        }

        private void RunCommandMenuItem_Click(object sender, RoutedEventArgs e)
        {
            foreach (var command in Selection)
            {
                if (!PremadeDialogs.StartProcessSafely(command.Command))
                    break;
            }
        }

        private void OpenFileLocationMenuItem_Click(object sender, RoutedEventArgs e)
        {
            foreach (var item in Selection)
            {
                try
                {
                    if (item.CommandFilePath == null)
                        throw new IOException(Localisation.Error_InvalidPath + "\n" + item.Command);
                    WindowsTools.OpenExplorerFocusedOnObject(item.CommandFilePath);
                }
                catch (Exception ex)
                {
                    ShowSecurityOrGenericError(ex, "opening file location", $"Path: {item.CommandFilePath}");
                }
            }
        }

        private void OpenLinkLocationMenuItem_Click(object sender, RoutedEventArgs e)
        {
            try { StartupManager.OpenStartupEntryLocations(Selection); }
            catch (Exception ex) { ShowSecurityOrGenericError(ex, "opening link location"); }
        }

        private void CopyMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var parts = Selection.Select(x => x.ToLongString()).ToArray();
            if (parts.Length > 0)
                PremadeDialogsWinUI.CopyText(string.Join(Environment.NewLine, parts));
        }

        private async void CreateBackupMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, this);
            var folder = await picker.PickSingleFolderAsync();
            if (folder == null || !Directory.Exists(folder.Path)) return;

            foreach (var item in Selection)
            {
                try { item.CreateBackup(folder.Path); }
                catch (Exception ex) { ShowSecurityOrGenericError(ex, "creating backup", $"Entry: {item.ProgramName}"); }
            }

            PremadeDialogs.StartProcessSafely(folder.Path);
            UpdateList();
        }

        private async void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            var parts = Selection.Select(x => x.ToLongString()).ToArray();
            if (parts.Length == 0) return;

            var picker = new FileSavePicker();
            picker.FileTypeChoices.Add("Text file", new List<string> { ".txt" });
            picker.SuggestedFileName = "startup_entries";
            WinUIWindowExtensions.InitializePicker(picker, this);
            var file = await picker.PickSaveFileAsync();
            if (file == null) return;

            try
            {
                File.WriteAllText(file.Path, string.Join(Environment.NewLine, parts));
            }
            catch (Exception ex)
            {
                ShowSecurityOrGenericError(ex, "saving file", $"File: {file.Path}");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void ShowSecurityOrGenericError(Exception ex, string context, string extraInfo = null)
        {
            if (ex is System.Security.SecurityException || ex is UnauthorizedAccessException)
            {
                PremadeDialogs.GenericError(
                    $"Access denied while {context}.",
                    (string.IsNullOrWhiteSpace(extraInfo) ? "" : $"{extraInfo}\n") + $"Error: {ex.Message}");
            }
            else
            {
                PremadeDialogs.GenericError(ex);
            }
        }
    }
}
