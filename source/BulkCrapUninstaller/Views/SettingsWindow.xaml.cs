/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Functions.Tools;
using BulkCrapUninstaller.Properties;
using Klocman;
using Klocman.Binding.Settings;
using Klocman.Forms;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class SettingsWindow : Window
    {
        private readonly SettingTools _settingTools;
        private readonly ObservableCollection<string> _customFolders = new();
        private bool _loading = true;
        private TaskCompletionSource _tcs;

        internal SettingsWindow(SettingTools settingTools)
        {
            InitializeComponent();
            _settingTools = settingTools;
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(840, 620));
            this.SetWindowIconFromEntryExe();

            LoadControls();
            _loading = false;

            Closed += (_, _) =>
            {
                SaveNonBoundControls();
                Settings.Default.SettingBinder.RemoveHandlers(this);
                Settings.Default.Save();
                _tcs?.TrySetResult();
            };
        }

        internal static Task ShowSettingsAsync(Window owner, SettingTools settingTools)
        {
            var win = new SettingsWindow(settingTools);
            win._tcs = new TaskCompletionSource();
            if (owner != null)
                win.CenterOnWindow(owner);
            win.Activate();
            return win._tcs.Task;
        }

        private void LoadControls()
        {
            var binder = Settings.Default.SettingBinder;

            // General
            var langs = CultureConfigurator.SupportedLanguages.ToList();
            LanguageComboBox.ItemsSource = langs;
            LanguageComboBox.DisplayMemberPath = nameof(CultureInfo.DisplayName);
            LanguageComboBox.SelectedItem = langs.FirstOrDefault(x =>
                string.Equals(x.Name, Settings.Default.Language, StringComparison.OrdinalIgnoreCase))
                ?? langs.FirstOrDefault(x => x.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase));

            DoubleClickComboBox.ItemsSource = Enum.GetValues<UninstallerListDoubleClickAction>();
            DoubleClickComboBox.SelectedItem = Settings.Default.UninstallerListDoubleClickAction;

            binder.BindControl(AutoLoadDefaultListCheckBox, x => x.MiscAutoLoadDefaultList, this);
            binder.BindControl(CheckForUpdatesCheckBox, x => x.MiscCheckForUpdates, this);
            binder.BindControl(SendStatisticsCheckBox, x => x.MiscSendStatistics, this);
            binder.BindControl(FeedbackNagNeverShowCheckBox, x => x.MiscFeedbackNagNeverShow, this);
            binder.BindControl(DebugModeCheckBox, x => x.Debug, this);

            // UI
            binder.BindControl(UseSystemThemeCheckBox, x => x.WindowUseSystemTheme, this);
            binder.BindControl(ColorblindCheckBox, x => x.MiscColorblind, this);
            binder.BindControl(HighlightSpecialCheckBox, x => x.AdvancedHighlightSpecial, this);
            binder.BindControl(UseCheckboxesCheckBox, x => x.UninstallerListUseCheckboxes, this);
            binder.BindControl(UseGroupsCheckBox, x => x.UninstallerListUseGroups, this);
            binder.BindControl(ShowToolbarCheckBox, x => x.ToolbarsShowToolbar, this);
            binder.BindControl(ShowSettingsSidebarCheckBox, x => x.ToolbarsShowSettings, this);
            binder.BindControl(ShowStatusbarCheckBox, x => x.ToolbarsShowStatusbar, this);
            binder.BindControl(ShowTreeMapCheckBox, x => x.ShowTreeMap, this);
            binder.BindControl(ShowLegendCheckBox, x => x.UninstallerListShowLegend, this);
            binder.BindControl(DpiAwareCheckBox, x => x.WindowDpiAware, this);

            // Scanning
            binder.BindControl(ScanRegistryCheckBox, x => x.ScanRegistry, this);
            binder.BindControl(ScanDrivesCheckBox, x => x.ScanDrives, this);
            binder.BindControl(FoldersAutoDetectCheckBox, x => x.FoldersAutoDetect, this);
            binder.BindControl(FoldersScanRemovableCheckBox, x => x.FoldersScanRemovable, this);
            binder.BindControl(ScanPreDefinedCheckBox, x => x.ScanPreDefined, this);
            binder.BindControl(ScanStoreAppsCheckBox, x => x.ScanStoreApps, this);
            binder.BindControl(ScanWinFeaturesCheckBox, x => x.ScanWinFeatures, this);
            binder.BindControl(ScanWinUpdatesCheckBox, x => x.ScanWinUpdates, this);
            binder.BindControl(ScanSteamCheckBox, x => x.ScanSteam, this);
            binder.BindControl(ScanOculusCheckBox, x => x.ScanOculus, this);
            binder.BindControl(ScanChocolateyCheckBox, x => x.ScanChocolatey, this);
            binder.BindControl(ScanScoopCheckBox, x => x.ScanScoop, this);
            binder.BindControl(TestCertsCheckBox, x => x.AdvancedTestCertificates, this);
            binder.BindControl(TestInvalidCheckBox, x => x.AdvancedTestInvalid, this);
            binder.BindControl(DisplayOrphansCheckBox, x => x.AdvancedDisplayOrphans, this);

            // Uninstall
            binder.BindControl(DisableProtectionCheckBox, x => x.AdvancedDisableProtection, this);
            binder.BindControl(SimulateCheckBox, x => x.AdvancedSimulate, this);
            binder.BindControl(IntelligentSortingCheckBox, x => x.AdvancedIntelligentUninstallerSorting, this);
            binder.BindControl(PreventShutdownCheckBox, x => x.UninstallPreventShutdown, this);
            binder.BindControl(QuietAutomatizationCheckBox, x => x.QuietAutomatization, this);
            binder.BindControl(UseDaemonCheckBox, x => x.QuietUseDaemon, this);
            binder.BindControl(QuietAutoKillStuckCheckBox, x => x.QuietAutoKillStuck, this);
            binder.BindControl(QuietRetryFailedCheckBox, x => x.QuietRetryFailedOnce, this);
            binder.BindControl(AutomatizationKillStuckCheckBox, x => x.QuietAutomatizationKillStuck, this);
            binder.BindControl(ConcurrencyCheckBox, x => x.UninstallConcurrency, this);
            MaxConcurrentNumberBox.Value = Settings.Default.UninstallConcurrentMaxCount;
            binder.BindControl(OneLoudLimitCheckBox, x => x.UninstallConcurrentOneLoud, this);
            binder.BindControl(DisableCollisionCheckBox, x => x.UninstallConcurrentDisableManualCollisionProtection, this);
            binder.BindControl(BackupDirTextBox, x => x.BackupLeftoversDirectory, this);

            binder.BindControl(ShowBadJunkCheckBox, x => x.MessagesShowAllBadJunk, this);
            binder.BindControl(AskRemoveLoudCheckBox, x => x.MessagesAskRemoveLoudItems, this);

            var yesNoAsk = Enum.GetValues<YesNoAsk>();
            RemoveJunkComboBox.ItemsSource = yesNoAsk;
            RemoveJunkComboBox.SelectedItem = Settings.Default.MessagesRemoveJunk;
            RestorePointsComboBox.ItemsSource = yesNoAsk;
            RestorePointsComboBox.SelectedItem = Settings.Default.MessagesRestorePoints;
            BackupLeftoversComboBox.ItemsSource = yesNoAsk;
            BackupLeftoversComboBox.SelectedItem = Settings.Default.BackupLeftovers;

            // External
            binder.BindControl(ExternalEnableCheckBox, x => x.ExternalEnable, this);
            binder.BindControl(ExternalPreTextBox, x => x.ExternalPreCommands, this);
            binder.BindControl(ExternalPostTextBox, x => x.ExternalPostCommands, this);

            // Caching
            binder.BindControl(CacheAppInfoCheckBox, x => x.CacheAppInfo, this);
            binder.BindControl(CacheCertificatesCheckBox, x => x.CacheCertificates, this);
            binder.BindControl(UserRatingsCheckBox, x => x.MiscUserRatings, this);

            // Custom folders
            _customFolders.Clear();
            if (!string.IsNullOrWhiteSpace(Settings.Default.FoldersCustomProgramDirs))
            {
                foreach (var dir in Settings.Default.FoldersCustomProgramDirs
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    _customFolders.Add(dir);
            }
            CustomFoldersListView.ItemsSource = _customFolders;

            binder.SendUpdates(this);
        }

        private void SaveNonBoundControls()
        {
            var s = Settings.Default;
            if (!double.IsNaN(MaxConcurrentNumberBox.Value))
                s.UninstallConcurrentMaxCount = Math.Clamp((int)MaxConcurrentNumberBox.Value, 1, 16);

            if (RemoveJunkComboBox.SelectedItem is YesNoAsk rj) s.MessagesRemoveJunk = rj;
            if (RestorePointsComboBox.SelectedItem is YesNoAsk rp) s.MessagesRestorePoints = rp;
            if (BackupLeftoversComboBox.SelectedItem is YesNoAsk bl) s.BackupLeftovers = bl;

            s.FoldersCustomProgramDirs = string.Join(Environment.NewLine, _customFolders);
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItem is not NavigationViewItem item) return;
            var tag = item.Tag as string;

            PanelGeneral.Visibility = tag == "General" ? Visibility.Visible : Visibility.Collapsed;
            PanelUI.Visibility = tag == "UI" ? Visibility.Visible : Visibility.Collapsed;
            PanelScanning.Visibility = tag == "Scanning" ? Visibility.Visible : Visibility.Collapsed;
            PanelUninstall.Visibility = tag == "Uninstall" ? Visibility.Visible : Visibility.Collapsed;
            PanelExternal.Visibility = tag == "External" ? Visibility.Visible : Visibility.Collapsed;
            PanelCaching.Visibility = tag == "Caching" ? Visibility.Visible : Visibility.Collapsed;
            PanelFolders.Visibility = tag == "Folders" ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            if (LanguageComboBox.SelectedItem is CultureInfo ci)
                Settings.Default.Language = ci.Name;
        }

        private void DoubleClickComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading) return;
            if (DoubleClickComboBox.SelectedItem is UninstallerListDoubleClickAction action)
                Settings.Default.UninstallerListDoubleClickAction = action;
        }

        private void Theme_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            App.ApplyConfiguredTheme();
        }

        private async void ResetSettings_Click(object sender, RoutedEventArgs e)
        {
            if (_settingTools != null)
            {
                await _settingTools.ResetSettingsDialogAsync();
                Settings.Default.SettingBinder.SendUpdates(this);
            }
        }

        private void RestartApp_Click(object sender, RoutedEventArgs e)
        {
            SaveNonBoundControls();
            Settings.Default.Save();
            EntryPoint.Restart();
        }

        private async void BrowseBackupDir_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, this);
            var folder = await picker.PickSingleFolderAsync();
            if (folder != null)
            {
                BackupDirTextBox.Text = folder.Path;
            }
        }

        private async void ClearCaches_Click(object sender, RoutedEventArgs e)
        {
            Program.ClearCaches(true);
            await CustomMessageBox.ShowDialogAsync(this,
                new CmbBasicSettings("Cache Cleared", "All application caches have been cleared.", string.Empty, CmbIconKind.Information, "OK"));
        }

        private async void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, this);
            var folder = await picker.PickSingleFolderAsync();
            if (folder != null && !_customFolders.Contains(folder.Path, StringComparer.OrdinalIgnoreCase))
                _customFolders.Add(folder.Path);
        }

        private void RemoveFolder_Click(object sender, RoutedEventArgs e)
        {
            if (CustomFoldersListView.SelectedItem is string path)
                _customFolders.Remove(path);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
