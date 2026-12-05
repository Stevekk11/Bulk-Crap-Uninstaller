/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions.Ratings;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.ViewModels;
using BulkCrapUninstaller.Views;
using Klocman;
using Klocman.Binding.Settings;
using Klocman.Forms.Tools;
using Klocman.IO;
using Klocman.Tools;
using Klocman.WinUI;
using UninstallTools;
using UninstallTools.Controls;
using UninstallTools.Factory;
using UninstallTools.Startup;
using Windows.System;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    internal class UninstallerListViewUpdater : IDisposable
    {
        private readonly UninstallerIconCache _iconCache = new();
        private readonly MainWindow _reference;
        private readonly RatingManagerWrapper _ratingManager;
        private readonly SettingBinder<Settings> _settings = Settings.Default.SettingBinder;
        private IEnumerable<ApplicationUninstallerEntry> _allUninstallers;
        private bool _firstRefresh = true;
        private bool _listRefreshIsRunning;
        private bool _isClosed;

        internal UninstallerListViewUpdater(MainWindow reference, RatingManagerWrapper ratingManager)
        {
            _reference = reference;
            _ratingManager = ratingManager;
            _reference.Closed += (_, _) => _isClosed = true;

            _settings.Subscribe((_, _) =>
            {
                if (CheckIsAppDisposed()) return;
                if (!_firstRefresh)
                    _reference.UninstallerList.RefreshObjects(AllUninstallers.Where(u => !u.IsValid));
            }, x => x.AdvancedTestInvalid, this);

            _settings.Subscribe((_, _) =>
            {
                if (CheckIsAppDisposed()) return;
                if (!_firstRefresh)
                    _reference.UninstallerList.ApplyFilterAndSort();
            }, x => x.AdvancedDisplayOrphans, this);
        }

        public IEnumerable<ApplicationUninstallerEntry> AllUninstallers
        {
            get => _allUninstallers ?? Enumerable.Empty<ApplicationUninstallerEntry>();
            private set => _allUninstallers = value;
        }

        public IEnumerable<ApplicationUninstallerEntry> FilteredUninstallers =>
            CheckIsAppDisposed()
                ? AllUninstallers
                : _reference.UninstallerList.FilteredEntries;

        public bool FirstRefreshCompleted => !_firstRefresh;

        public bool ListRefreshIsRunning
        {
            get => _listRefreshIsRunning;
            private set
            {
                if (value == _listRefreshIsRunning) return;
                _listRefreshIsRunning = value;
                ListRefreshIsRunningChanged?.Invoke(this, new ListRefreshEventArgs(value, !FirstRefreshCompleted));
            }
        }

        public int SelectedUninstallerCount => _reference.UninstallerList.SelectedCount;

        public IEnumerable<ApplicationUninstallerEntry> SelectedUninstallers =>
            _reference.UninstallerList.SelectedEntries.Where(e => e != null && AllUninstallers.Contains(e));

        public void Dispose()
        {
            _settings.RemoveHandlers(this);
        }

        public event EventHandler<ListRefreshEventArgs> ListRefreshIsRunningChanged;

        public bool CheckIsAppDisposed() => _isClosed;

        public void SelectAllItems(object sender, EventArgs e) => _reference.UninstallerList.SelectAll();
        public void DeselectAllItems(object sender, EventArgs e) => _reference.UninstallerList.DeselectAll();
        public void InvertSelectedItems(object sender, EventArgs e) => _reference.UninstallerList.InvertSelection();

        public FileSize GetFilteredSize() =>
            FilteredUninstallers.Select(x => x.EstimatedSize).DefaultIfEmpty(FileSize.Empty)
                .Aggregate((size1, size2) => size1 + size2);

        public FileSize GetSelectedSize() =>
            SelectedUninstallers.Select(x => x.EstimatedSize).DefaultIfEmpty(FileSize.Empty)
                .Aggregate((size1, size2) => size1 + size2);

        public void InitiateListRefresh()
        {
            _ = InitiateListRefreshAsync();
        }

        public async Task InitiateListRefreshAsync()
        {
            if (ListRefreshIsRunning || CheckIsAppDisposed())
                return;

            ListRefreshIsRunning = true;
            _reference.LockApplication(true);
            _reference.SetSplashOverlay(true, Localisable.LoadingDialogTitlePopulatingList);

            try
            {
                var uninstallerEntries = await Task.Run(() =>
                {
                    var progressMax = 0;
                    var entries = ApplicationUninstallerFactory.GetUninstallerEntries(x =>
                    {
                        progressMax = x.TotalCount + 1;
                        var msg = string.IsNullOrEmpty(x.Inner?.Message)
                            ? x.Message
                            : $"{x.Message}\n{x.Inner.Message}";
                        _reference.DispatcherQueue.SafeInvoke(() =>
                            _reference.SetSplashProgress(msg, x.CurrentCount, progressMax));
                    });

                    if (!string.IsNullOrEmpty(Program.InstalledRegistryKeyName))
                    {
                        for (var i = entries.Count - 1; i >= 0; i--)
                        {
                            if (PathTools.PathsEqual(entries[i].RegistryKeyName, Program.InstalledRegistryKeyName))
                                entries.RemoveAt(i);
                        }
                    }

                    return entries;
                });

                if (CheckIsAppDisposed()) return;

                AllUninstallers = uninstallerEntries;

                _reference.SetSplashProgress(Localisable.Progress_Finishing_Icons, null, null);
                _iconCache.ClearCustomIcons();
                try
                {
                    await _iconCache.PopulateCacheAsync(AllUninstallers);
                }
                catch (Exception ex)
                {
                    PremadeDialogs.GenericError(ex);
                }

                if (CheckIsAppDisposed()) return;

                var vms = AllUninstallers
                    .Select(e => new UninstallerItemViewModel(e, _ratingManager, _iconCache))
                    .ToList();

                _reference.UninstallerList.SetItems(vms);
                _reference.LockApplication(false);
                ListRefreshIsRunning = false;
                _firstRefresh = false;
            }
            catch (OperationCanceledException)
            {
                _reference.LockApplication(false);
                ListRefreshIsRunning = false;
            }
            catch (Exception ex)
            {
                _reference.LockApplication(false);
                ListRefreshIsRunning = false;
                PremadeDialogs.GenericError(ex);
            }
            finally
            {
                _reference.SetSplashOverlay(false, string.Empty);
            }
        }

        internal void ReassignStartupEntries(bool refreshListView, IEnumerable<StartupEntryBase> items)
        {
            ApplicationUninstallerFactory.AttachStartupEntries(AllUninstallers, items);
            if (refreshListView)
                RefreshList();
        }

        public void RefreshList()
        {
            if (CheckIsAppDisposed()) return;
            _reference.UninstallerList.RefreshAllVisible();
        }

        public bool SelectItemFromKeystroke(VirtualKey key) =>
            _reference.UninstallerList.SelectItemFromKeystroke(key);

        public sealed class ListRefreshEventArgs : EventArgs
        {
            public ListRefreshEventArgs(bool refreshIsRunning, bool firstRefresh)
            {
                RefreshIsRunning = refreshIsRunning;
                FirstRefresh = firstRefresh;
            }

            public bool FirstRefresh { get; }
            public bool RefreshIsRunning { get; }
        }
    }
}
