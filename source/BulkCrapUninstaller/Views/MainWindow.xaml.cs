/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Forms;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Functions.Tools;
using BulkCrapUninstaller.Functions.Tracking;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.Views.Controls;
using Klocman.Binding.Settings;
using Klocman.Extensions;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.IO;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using SimpleTreeMap.WinUI;
using UninstallTools;
using UninstallTools.Controls;
using UninstallTools.Dialogs;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;
using UninstallTools.WinUI;
using Windows.Storage.Pickers;
using Windows.System;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class MainWindow : Window
    {
        public static string CertificateCacheFilename { get; } =
            Path.Combine(Program.AssemblyLocation.FullName, "CertCache.xml");

        internal static CertificateCache CertificateCache { get; } = new(CertificateCacheFilename);

        private readonly SettingTools _setMan;
        private readonly UninstallerListConfigurator _listConfigurator;
        private readonly UninstallerListViewUpdater _listUpdater;
        private readonly AppUninstaller _appUninstaller;
        private readonly UsageTracker _usageTracker;

        private ListLegendWindow _legendWindow;
        private DebugWindow _debugWindow;
        private bool _isLocked;
        private bool _initializedOnce;
        private bool _sidebarVisible = true;
        private bool _treemapVisible = true;

        public FilterEditor SearchFilterEditor => SearchEditor;
        public UninstallerListView UninstallerList => ListView;

        public MainWindow()
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(1200, 760));
            this.SetWindowIconFromEntryExe();

            if (Settings.Default.CacheCertificates)
            {
                try { CertificateCache.LoadCertificateCache(); }
                catch (Exception ex) { Console.WriteLine(ex); }
            }

            _setMan = new SettingTools(Settings.Default.SettingBinder, this);
            _usageTracker = new UsageTracker();
            _listConfigurator = new UninstallerListConfigurator(this);
            _listUpdater = new UninstallerListViewUpdater(this, _listConfigurator.RatingManagerWrapper);
            _appUninstaller = new AppUninstaller(
                _listUpdater.InitiateListRefresh,
                LockApplication,
                visible =>
                {
                    if (!visible) return;
                    DispatcherQueue.SafeInvoke(() => Activate());
                });

            SearchEditor.ShowAsSearch = true;
            SearchEditor.TargetFilterCondition = null;
            FiltersPanel.OwnerWindow = this;
            FiltersPanel.SelectedEntryGetter = () => _listUpdater.SelectedUninstallers;

            SetupTreeMap();
            SetupListContextMenu();
            SetupListEvents();
            BindSettings();

            _setMan.LoadSettings();
            if (Program.EnableDebug)
            {
                var debugItem = new MenuFlyoutItem { Text = "Debug Tools..." };
                debugItem.Click += DebugWindow_Click;
                MenuTools.Items.Add(debugItem);
            }
            _listConfigurator.SetupListView();
            _setMan.LoadSorting();
            _listConfigurator.UpdateColumnFiltering(false);

            Activated += MainWindow_FirstActivated;
            Closed += MainWindow_Closed;
        }

        private void SetupTreeMap()
        {
            TreeMap.ObjectNameGetter = o => ((ApplicationUninstallerEntry)o).DisplayName;
            TreeMap.ObjectValueGetter = o => ((ApplicationUninstallerEntry)o).EstimatedSize.GetKbSize();
            TreeMap.ObjectColorGetter = o =>
                ApplicationListConstants.GetApplicationTreemapColor((ApplicationUninstallerEntry)o).ToWinUIColor();

            TreeMap.SliceClicked += (_, args) =>
            {
                var clicked = args.Objects.OfType<ApplicationUninstallerEntry>().ToList();
                if (clicked.Count == 0) return;

                if (args.AddToSelection)
                {
                    var combined = _listUpdater.SelectedUninstallers.Concat(clicked).Distinct().ToList();
                    ListView.SetSelectedEntries(combined);
                }
                else
                {
                    ListView.SetSelectedEntries(clicked);
                }
            };

            TreeMap.SliceHovered += (_, args) =>
            {
                var item = args.Objects.OfType<ApplicationUninstallerEntry>().FirstOrDefault();
                if (item != null && !_listUpdater.ListRefreshIsRunning)
                {
                    StatusTextBlock.Text = $"{item.DisplayName} ({item.EstimatedSize})";
                }
            };
        }

        private void SetupListContextMenu()
        {
            var menu = ListView.ItemContextFlyout;
            menu.Items.Clear();

            var miUninstall = new MenuFlyoutItem { Text = "Uninstall" };
            miUninstall.Click += Uninstall_Click;
            menu.Items.Add(miUninstall);

            var miQuiet = new MenuFlyoutItem { Text = "Uninstall quietly" };
            miQuiet.Click += UninstallQuiet_Click;
            menu.Items.Add(miQuiet);

            var miModify = new MenuFlyoutItem { Text = "Modify / Repair" };
            miModify.Click += Modify_Click;
            menu.Items.Add(miModify);

            menu.Items.Add(new MenuFlyoutSeparator());

            var miProps = new MenuFlyoutItem { Text = "Properties..." };
            miProps.Click += Properties_Click;
            menu.Items.Add(miProps);

            var miSearch = new MenuFlyoutItem { Text = "Search online" };
            miSearch.Click += SearchOnline_Click;
            menu.Items.Add(miSearch);

            var miUrl = new MenuFlyoutItem { Text = "Open homepage" };
            miUrl.Click += OpenHomepage_Click;
            menu.Items.Add(miUrl);

            var miFolder = new MenuFlyoutItem { Text = "Open install folder" };
            miFolder.Click += OpenInstallLocation_Click;
            menu.Items.Add(miFolder);

            var miReg = new MenuFlyoutItem { Text = "Open in Regedit" };
            miReg.Click += OpenRegedit_Click;
            menu.Items.Add(miReg);

            menu.Items.Add(new MenuFlyoutSeparator());

            var subCopy = new MenuFlyoutSubItem { Text = "Copy to clipboard" };
            var cNames = new MenuFlyoutItem { Text = "Names" }; cNames.Click += CopyNames_Click;
            var cReg = new MenuFlyoutItem { Text = "Registry keys" }; cReg.Click += CopyRegKeys_Click;
            var cUninst = new MenuFlyoutItem { Text = "Uninstall strings" }; cUninst.Click += CopyUninstallStrings_Click;
            var cGuid = new MenuFlyoutItem { Text = "GUIDs" }; cGuid.Click += CopyGuids_Click;
            var cFull = new MenuFlyoutItem { Text = "Full information" }; cFull.Click += CopyFullInfo_Click;
            var cCustom = new MenuFlyoutItem { Text = "Custom pattern..." }; cCustom.Click += CopyCustom_Click;
            subCopy.Items.Add(cNames);
            subCopy.Items.Add(cReg);
            subCopy.Items.Add(cUninst);
            subCopy.Items.Add(cGuid);
            subCopy.Items.Add(cFull);
            subCopy.Items.Add(new MenuFlyoutSeparator());
            subCopy.Items.Add(cCustom);
            menu.Items.Add(subCopy);

            menu.Items.Add(new MenuFlyoutSeparator());

            var miRename = new MenuFlyoutItem { Text = "Rename entry..." };
            miRename.Click += RenameSelected_Click;
            menu.Items.Add(miRename);

            var miNote = new MenuFlyoutItem { Text = "Edit custom note..." };
            miNote.Click += CustomNote_Click;
            menu.Items.Add(miNote);

            var miRate = new MenuFlyoutItem { Text = "Rate application..." };
            miRate.Click += RateSelected_Click;
            menu.Items.Add(miRate);

            var miExport = new MenuFlyoutItem { Text = "Export selected items..." };
            miExport.Click += ExportSelected_Click;
            menu.Items.Add(miExport);
        }

        private void SetupListEvents()
        {
            ListView.SelectionOrCheckedChanged += (_, _) =>
            {
                UpdateSelectionUi();
                if (_treemapVisible)
                    TreeMap.SetSelectedObjects(_listUpdater.SelectedUninstallers.Cast<object>());
            };

            _listConfigurator.AfterFiltering += (_, _) =>
            {
                UpdateStatusCounts();
                if (_treemapVisible)
                    TreeMap.Populate(_listUpdater.FilteredUninstallers.Cast<object>());
            };

            _listUpdater.ListRefreshIsRunningChanged += (_, args) =>
            {
                DispatcherQueue.SafeInvoke(() =>
                {
                    BackgroundRefreshRing.IsActive = args.RefreshIsRunning;
                    BackgroundRefreshRing.Visibility = args.RefreshIsRunning ? Visibility.Visible : Visibility.Collapsed;
                    StatusTextBlock.Text = args.RefreshIsRunning
                        ? Localisable.MainWindow_Statusbar_ProcessingUninstallers
                        : Localisable.MainWindow_Statusbar_StatusReady;

                    if (!args.RefreshIsRunning)
                    {
                        _listConfigurator.UpdateColumnFiltering(_listUpdater.AllUninstallers.Any());
                        UpdateStatusCounts();
                        if (_treemapVisible)
                            TreeMap.Populate(_listUpdater.FilteredUninstallers.Cast<object>());
                    }
                });
            };

            ListView.ItemDoubleClicked += async (_, vm) =>
            {
                if (vm?.Entry == null) return;
                switch (Settings.Default.UninstallerListDoubleClickAction)
                {
                    case UninstallerListDoubleClickAction.OpenProperties:
                        PropertiesWindow.ShowProperties(this, vm.Entry);
                        break;
                    case UninstallerListDoubleClickAction.Uninstall:
                        await _appUninstaller.RunUninstallAsync(
                            new[] { vm.Entry }, _listUpdater.AllUninstallers.ToList(), false);
                        break;
                }
            };

            ListView.InlineRenameRequested += (_, vm) =>
            {
                if (vm?.Entry != null)
                    _ = RenameEntryAsync(vm.Entry);
            };

            FiltersPanel.FiltersChanged += (_, _) =>
            {
                _listConfigurator.FilteringOverride = FiltersPanel.CurrentList;
                ListView.ApplyFilterAndSort();
            };

            FiltersPanel.CurrentListChanged += (_, _) =>
            {
                _listConfigurator.FilteringOverride = FiltersPanel.CurrentList;
                ListView.ApplyFilterAndSort();
            };
        }

        private void BindSettings()
        {
            var binder = Settings.Default.SettingBinder;

            binder.BindControl(MenuUseCheckboxes, x => x.UninstallerListUseCheckboxes, this);
            binder.BindControl(MenuUseGroups, x => x.UninstallerListUseGroups, this);
            binder.BindControl(MenuShowToolbar, x => x.ToolbarsShowToolbar, this);
            binder.BindControl(MenuShowSidebar, x => x.ToolbarsShowSettings, this);
            binder.BindControl(MenuShowStatusbar, x => x.ToolbarsShowStatusbar, this);
            binder.BindControl(MenuShowTreeMap, x => x.ShowTreeMap, this);
            binder.BindControl(MenuShowLegend, x => x.UninstallerListShowLegend, this);
            binder.BindControl(SidebarToggleButton, x => x.ToolbarsShowSettings, this);

            binder.Subscribe((_, args) =>
                ListView.UseCheckboxes = args.NewValue,
                x => x.UninstallerListUseCheckboxes, this);

            binder.Subscribe((_, args) =>
                ListView.ShowGroups = args.NewValue,
                x => x.UninstallerListUseGroups, this);

            binder.Subscribe((_, args) =>
                MainCommandBar.Visibility = args.NewValue ? Visibility.Visible : Visibility.Collapsed,
                x => x.ToolbarsShowToolbar, this);

            binder.Subscribe((_, args) =>
            {
                _sidebarVisible = args.NewValue;
                SidebarContainer.Visibility = _sidebarVisible ? Visibility.Visible : Visibility.Collapsed;
                SidebarColumn.Width = _sidebarVisible ? new GridLength(270) : new GridLength(0);
            }, x => x.ToolbarsShowSettings, this);

            binder.Subscribe((_, args) =>
                StatusBarGrid.Visibility = args.NewValue ? Visibility.Visible : Visibility.Collapsed,
                x => x.ToolbarsShowStatusbar, this);

            binder.Subscribe((_, args) =>
            {
                _treemapVisible = args.NewValue;
                TreeMapContainer.Visibility = _treemapVisible ? Visibility.Visible : Visibility.Collapsed;
                TreeMapRow.Height = _treemapVisible ? new GridLength(180) : new GridLength(0);
                if (_treemapVisible)
                    TreeMap.Populate(_listUpdater.FilteredUninstallers.Cast<object>());
            }, x => x.ShowTreeMap, this);

            binder.Subscribe((_, args) => UpdateLegendWindow(args.NewValue),
                x => x.UninstallerListShowLegend, this);

            binder.Subscribe((_, _) =>
            {
                var s = Settings.Default;
                SidebarView.SysCompEnabled = s.ScanRegistry;
                SidebarView.ProtectedEnabled = !s.AdvancedDisableProtection;
                SidebarView.UpdatesEnabled = s.ScanWinUpdates;
                SidebarView.OrphansEnabled = s.ScanDrives;
                SidebarView.StoreAppsEnabled = s.ScanStoreApps;
                SidebarView.InvalidEnabled = s.AdvancedTestInvalid;
                SidebarView.WinFeaturesEnabled = s.ScanWinFeatures;
                SidebarView.ShowTweaksEnabled = s.ScanPreDefined;
                _legendWindow?.SyncFromSettings();
            }, x => x.ScanRegistry, this);

            binder.SendUpdates(this);
        }

        private void UpdateLegendWindow(bool show)
        {
            if (show)
            {
                if (_legendWindow == null)
                {
                    _legendWindow = new ListLegendWindow();
                    _legendWindow.Closed += (_, _) =>
                    {
                        _legendWindow = null;
                        if (Settings.Default.UninstallerListShowLegend)
                            Settings.Default.UninstallerListShowLegend = false;
                    };
                    _legendWindow.Activate();
                }
                else
                {
                    _legendWindow.Activate();
                }
            }
            else
            {
                _legendWindow?.Close();
                _legendWindow = null;
            }
        }

        private async void MainWindow_FirstActivated(object sender, WindowActivatedEventArgs args)
        {
            if (_initializedOnce) return;
            _initializedOnce = true;

            try
            {
                await _listUpdater.InitiateListRefreshAsync();

                if (Settings.Default.MiscAutoLoadDefaultList)
                {
                    var defaultListPath = Path.Combine(
                        Program.AssemblyLocation.FullName,
                        Properties.Resources.DefaultUninstallListFilename);
                    if (File.Exists(defaultListPath))
                        FiltersPanel.LoadUninstallList(defaultListPath);
                }

                if (Settings.Default.MiscFirstRun)
                {
                    var openSettings = await FirstStartWizard.ShowFirstStartAsync(this);
                    if (openSettings)
                        await SettingsWindow.ShowSettingsAsync(this, _setMan);
                }
                else if (Program.IsAfterUpgrade)
                {
                    await NewsDialog.ShowNewsAsync(this);
                }

                Settings.Default.MiscVersion = Program.AssemblyVersion.ToString();

                UpdateGrabber.AutoUpdate(() => !_isLocked, version =>
                    DispatcherQueue.SafeInvoke(() => _ = UpdateGrabber.AskAndBeginUpdateAsync(version)));
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
            }
        }

        private void MainWindow_Closed(object sender, WindowEventArgs args)
        {
            _setMan.SaveSettings();
            if (Settings.Default.CacheCertificates)
            {
                try { CertificateCache.SaveCertificateCache(); }
                catch (Exception ex) { Console.WriteLine(ex); }
            }
            else
            {
                try { CertificateCache.ClearChache(); }
                catch (Exception ex) { Console.WriteLine(ex); }
            }

            _legendWindow?.Close();
            _debugWindow?.Close();
            _listConfigurator.RatingManagerWrapper.ProcessGatheredRatings();
            _usageTracker.Dispose();
        }

        public void LockApplication(bool value)
        {
            _isLocked = value;
            UpdateSelectionUi();
        }

        public void SetSplashOverlay(bool visible, string message)
        {
            SplashOverlay.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SplashOverlay.SetVisible(visible);
            if (!string.IsNullOrEmpty(message))
                SplashOverlay.SetProgress(message);
        }

        public void SetSplashProgress(string message, int? value, int? maximum)
        {
            SplashOverlay.SetProgress(message, value, maximum);
        }

        public static async Task OpenUrlsAsync(IEnumerable<Uri> urls)
        {
            var urlList = (urls ?? Array.Empty<Uri>()).Where(u => u != null).Distinct().ToList();
            if (urlList.Count == 0) return;

            if (!await MessageBoxes.OpenUrlsMessageBoxAsync(urlList.Count))
                return;

            foreach (var url in urlList)
            {
                try
                {
                    PremadeDialogs.StartProcessSafely(url.ToString());
                }
                catch (Exception e)
                {
                    await MessageBoxes.OpenUrlErrorAsync(e);
                }
            }
        }

        private void UpdateStatusCounts()
        {
            var filteredCount = _listUpdater.FilteredUninstallers.Count();
            var filteredSize = _listUpdater.GetFilteredSize();
            TotalCountTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                "{0}: {1} ({2})",
                Localisable.MainWindow_Statusbar_Total,
                filteredCount,
                filteredSize);
            UpdateSelectionUi();
        }

        private void UpdateSelectionUi()
        {
            var count = _listUpdater.SelectedUninstallerCount;
            var size = _listUpdater.GetSelectedSize();
            SelectionStatusTextBlock.Text = count > 0
                ? string.Format(CultureInfo.CurrentCulture, Localisable.MainWindow_Statusbar_StatusSelection, count, size)
                : string.Empty;

            var canAct = !_isLocked && count > 0;
            var singleSelected = !_isLocked && count == 1;

            MenuUninstall.IsEnabled = canAct;
            MenuUninstallQuiet.IsEnabled = canAct;
            MenuModify.IsEnabled = canAct;
            MenuProperties.IsEnabled = singleSelected;
            MenuOpenLocation.IsEnabled = singleSelected;
            MenuOpenRegedit.IsEnabled = singleSelected;
            MenuOpenHomepage.IsEnabled = canAct;
            MenuSearchOnline.IsEnabled = canAct;
            MenuCopySub.IsEnabled = canAct;
            MenuRate.IsEnabled = singleSelected;
            MenuRename.IsEnabled = singleSelected;
            MenuCustomNote.IsEnabled = canAct;
            MenuFindJunk.IsEnabled = canAct;
            MenuMsiUninstall.IsEnabled = canAct;
            MenuMsiQuiet.IsEnabled = canAct;
            MenuMsiRepair.IsEnabled = canAct;
            MenuExportSelected.IsEnabled = canAct;

            ToolbarUninstall.IsEnabled = canAct;
            ToolbarUninstallQuiet.IsEnabled = canAct;
            ToolbarModify.IsEnabled = canAct;
            ToolbarJunk.IsEnabled = canAct;
            ToolbarRefresh.IsEnabled = !_isLocked;
            MenuRefresh.IsEnabled = !_isLocked;
        }

        // Command handlers
        private async void RefreshList_Click(object sender, RoutedEventArgs e)
        {
            await _listUpdater.InitiateListRefreshAsync();
        }

        private async void Uninstall_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.RunUninstallAsync(
                _listUpdater.SelectedUninstallers.ToList(),
                _listUpdater.AllUninstallers.ToList(),
                false);
        }

        private async void UninstallQuiet_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.RunUninstallAsync(
                _listUpdater.SelectedUninstallers.ToList(),
                _listUpdater.AllUninstallers.ToList(),
                true);
        }

        private async void Modify_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.ModifyAsync(_listUpdater.SelectedUninstallers.ToList());
        }

        private async void UninstallFromDirectory_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.UninstallFromDirectoryAsync(_listUpdater.AllUninstallers.ToList());
        }

        private async void OpenUninstallList_Click(object sender, RoutedEventArgs e)
        {
            await FiltersPanel.LoadUninstallListAsync();
        }

        private void ClearUninstallList_Click(object sender, RoutedEventArgs e)
        {
            _listConfigurator.FilteringOverride = null;
            ListView.ApplyFilterAndSort();
        }

        private async void ExportSelected_Click(object sender, RoutedEventArgs e)
        {
            var selected = _listUpdater.SelectedUninstallers.ToList();
            if (selected.Count == 0) return;

            var picker = new FileSavePicker();
            picker.FileTypeChoices.Add("BCU Uninstall List", new[] { ".bcul" });
            picker.FileTypeChoices.Add("XML file", new[] { ".xml" });
            picker.SuggestedFileName = "UninstallList";
            WinUIWindowExtensions.InitializePicker(picker, this);

            var file = await picker.PickSaveFileAsync();
            if (file != null)
                await AppUninstaller.ExportUninstallersAsync(selected, file.Path);
        }

        private void RestartApp_Click(object sender, RoutedEventArgs e) => EntryPoint.Restart();
        private void Exit_Click(object sender, RoutedEventArgs e) => Close();

        private void SelectAll_Click(object sender, RoutedEventArgs e) => ListView.SelectAll();
        private void DeselectAll_Click(object sender, RoutedEventArgs e) => ListView.DeselectAll();
        private void InvertSelection_Click(object sender, RoutedEventArgs e) => ListView.InvertSelection();
        private void AutosizeColumns_Click(object sender, RoutedEventArgs e) => ListView.AutosizeAllColumns();
        private void ResetColumns_Click(object sender, RoutedEventArgs e) => ListView.ResetColumns();

        private void Properties_Click(object sender, RoutedEventArgs e)
        {
            var entry = _listUpdater.SelectedUninstallers.FirstOrDefault();
            if (entry != null)
                PropertiesWindow.ShowProperties(this, entry);
        }

        private void OpenInstallLocation_Click(object sender, RoutedEventArgs e)
        {
            var entry = _listUpdater.SelectedUninstallers.FirstOrDefault();
            var path = entry?.InstallLocation ?? entry?.UninstallerLocation;
            if (!string.IsNullOrEmpty(path))
            {
                try { WindowsTools.OpenExplorerFocusedOnObject(path); }
                catch (Exception ex) { PremadeDialogs.GenericError(ex); }
            }
        }

        private void OpenRegedit_Click(object sender, RoutedEventArgs e)
        {
            var entry = _listUpdater.SelectedUninstallers.FirstOrDefault();
            if (!string.IsNullOrEmpty(entry?.RegistryPath))
            {
                try { RegistryTools.OpenRegKeyInRegedit(entry.RegistryPath); }
                catch (Exception ex) { PremadeDialogs.GenericError(ex); }
            }
        }

        private async void OpenHomepage_Click(object sender, RoutedEventArgs e)
        {
            var urls = _listUpdater.SelectedUninstallers
                .Select(x => x.AboutUrl)
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) ? uri : null)
                .Where(u => u != null);
            await OpenUrlsAsync(urls);
        }

        private async void SearchOnline_Click(object sender, RoutedEventArgs e)
        {
            await OnlineSearchTools.SearchGoogleAsync(_listUpdater.SelectedUninstallers);
        }

        private async void CopyNames_Click(object sender, RoutedEventArgs e)
            => await ImportExport.CopyNamesToClipboardAsync(_listUpdater.SelectedUninstallers);

        private async void CopyRegKeys_Click(object sender, RoutedEventArgs e)
            => await ImportExport.CopyRegKeysToClipboardAsync(_listUpdater.SelectedUninstallers);

        private async void CopyUninstallStrings_Click(object sender, RoutedEventArgs e)
            => await ImportExport.CopyUninstallStringsToClipboardAsync(_listUpdater.SelectedUninstallers);

        private async void CopyGuids_Click(object sender, RoutedEventArgs e)
            => await ImportExport.CopyGuidsToClipboardAsync(_listUpdater.SelectedUninstallers);

        private async void CopyFullInfo_Click(object sender, RoutedEventArgs e)
            => await ImportExport.CopyFullInformationToClipboardAsync(_listUpdater.SelectedUninstallers);

        private async void CopyCustom_Click(object sender, RoutedEventArgs e)
            => await AdvancedClipboardCopyWindow.ShowCopyDialogAsync(this, _listUpdater.SelectedUninstallers);

        private async void RateSelected_Click(object sender, RoutedEventArgs e)
        {
            var entry = _listUpdater.SelectedUninstallers.FirstOrDefault();
            if (entry != null)
            {
                await _listConfigurator.RatingManagerWrapper.RateEntriesAsync(new[] { entry }, this);
                ListView.RefreshObjects(new[] { entry });
            }
        }

        private void RenameSelected_Click(object sender, RoutedEventArgs e)
        {
            var entry = _listUpdater.SelectedUninstallers.FirstOrDefault();
            if (entry != null)
                _ = RenameEntryAsync(entry);
        }

        private async Task RenameEntryAsync(ApplicationUninstallerEntry selected)
        {
            var newName = await StringEditDialog.ShowAsync(
                this,
                Localisable.MainWindow_Rename_Title,
                string.Format(CultureInfo.InvariantCulture, Localisable.MainWindow_Rename_Description, selected.DisplayName),
                selected.DisplayName);

            if (string.IsNullOrWhiteSpace(newName) || newName == selected.DisplayName)
                return;

            if (selected.Rename(newName))
            {
                ListView.RefreshObjects(new[] { selected });
            }
            else
            {
                await MessageBoxes.CantRenameUninstallerKindAsync(selected.DisplayName, selected.UninstallerKind);
            }
        }

        private async void CustomNote_Click(object sender, RoutedEventArgs e)
        {
            var selected = _listUpdater.SelectedUninstallers.ToList();
            if (selected.Count == 0) return;

            var first = selected[0];
            var updated = await CustomNoteDialog.ShowAsync(this, first.DisplayName, first.Comment);
            if (updated == null) return;

            foreach (var entry in selected)
                entry.Comment = updated;

            ListView.RefreshObjects(selected);
        }

        private async void FindJunk_Click(object sender, RoutedEventArgs e)
        {
            var selected = _listUpdater.SelectedUninstallers.ToList();
            if (selected.Count == 0) return;
            var other = _listUpdater.AllUninstallers.Except(selected).ToList();
            await _appUninstaller.AdvancedUninstallAsync(selected, other);
        }

        private async void CleanProgramFiles_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.SearchForAndRemoveProgramFilesJunkAsync(_listUpdater.AllUninstallers.ToList());
        }

        private async void MsiUninstall_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.UninstallUsingMsiAsync(
                MsiUninstallModes.Uninstall, _listUpdater.SelectedUninstallers.ToList());
        }

        private async void MsiQuietUninstall_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.UninstallUsingMsiAsync(
                MsiUninstallModes.QuietUninstall, _listUpdater.SelectedUninstallers.ToList());
        }

        private async void MsiRepair_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.UninstallUsingMsiAsync(
                MsiUninstallModes.InstallModify, _listUpdater.SelectedUninstallers.ToList());
        }

        private void CreateRestorePoint_Click(object sender, RoutedEventArgs e)
        {
            SysRestore.StartRestore($"BCUninstaller Manual Restore Point {DateTime.Now:g}", out _);
        }

        private async void SelfUninstall_Click(object sender, RoutedEventArgs e)
        {
            await _appUninstaller.AskToSelfUninstallAsync();
        }

        private async void StartupManager_Click(object sender, RoutedEventArgs e)
        {
            var updated = await StartupManagerWindow.ShowManagerDialogAsync(this);
            if (updated != null)
                _listUpdater.ReassignStartupEntries(true, updated);
        }

        private void RootGrid_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if ((int)e.Key == 188) // VK_OEM_COMMA (Ctrl+,)
            {
                var ctrlState = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control);
                if ((ctrlState & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down)
                {
                    e.Handled = true;
                    Settings_Click(this, null);
                }
            }
        }

        private async void Settings_Click(object sender, RoutedEventArgs e)
        {
            await SettingsWindow.ShowSettingsAsync(this, _setMan);
        }

        private async void FirstStartWizard_Click(object sender, RoutedEventArgs e)
        {
            var openSettings = await FirstStartWizard.ShowFirstStartAsync(this);
            if (openSettings)
                await SettingsWindow.ShowSettingsAsync(this, _setMan);
        }

        private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            await UpdateGrabber.LookForUpdatesAsync();
        }

        private void ClearCaches_Click(object sender, RoutedEventArgs e)
        {
            Program.ClearCaches(true);
        }

        private void DebugWindow_Click(object sender, RoutedEventArgs e)
        {
            if (_debugWindow == null)
            {
                _debugWindow = new DebugWindow(this, _appUninstaller);
                _debugWindow.Closed += (_, _) => _debugWindow = null;
            }
            _debugWindow.Activate();
        }

        private void Help_Click(object sender, RoutedEventArgs e) => MessageBoxes.DisplayHelp();
        private async void News_Click(object sender, RoutedEventArgs e) => await NewsDialog.ShowNewsAsync(this);
        private async void Feedback_Click(object sender, RoutedEventArgs e) => await FeedbackDialog.ShowFeedbackAsync(this, false);
        private void Privacy_Click(object sender, RoutedEventArgs e) => MessageBoxes.DisplayPrivacyPolicy();
        private void License_Click(object sender, RoutedEventArgs e) => MessageBoxes.DisplayLicense();
        private async void About_Click(object sender, RoutedEventArgs e) => await AboutDialog.ShowAsync(this);
    }
}
