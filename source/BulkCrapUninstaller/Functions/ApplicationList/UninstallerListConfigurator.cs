/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using BulkCrapUninstaller.Functions.Ratings;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.Views;
using Klocman.Binding.Settings;
using Klocman.WinUI;
using Microsoft.UI.Dispatching;
using UninstallTools;
using UninstallTools.Lists;

namespace BulkCrapUninstaller.Functions.ApplicationList
{
    internal class UninstallerListConfigurator : IDisposable
    {
        private readonly FilterCondition _filteringFilterCondition = new() { FilterText = string.Empty };
        private readonly MainWindow _reference;
        private readonly DispatcherQueueTimer _updateThrottleTimer;
        private readonly SettingBinder<Settings> _settings = Settings.Default.SettingBinder;

        public UninstallerListConfigurator(MainWindow reference)
        {
            _reference = reference;

            _reference.SearchFilterEditor.TargetFilterCondition = _filteringFilterCondition;

            _updateThrottleTimer = _reference.DispatcherQueue.CreateTimer();
            _updateThrottleTimer.Interval = TimeSpan.FromMilliseconds(500);
            _updateThrottleTimer.IsRepeating = false;
            _updateThrottleTimer.Tick += (_, _) => _reference.UninstallerList.ApplyFilterAndSort();

            SetupListView();

            RatingManagerWrapper = new RatingManagerWrapper();
            RatingManagerWrapper.RatingsUpdated += (_, _) =>
                _reference.DispatcherQueue.SafeInvoke(() => _reference.UninstallerList.RefreshAllVisible());

            _reference.UninstallerList.RatingCellClicked += async (_, vm) =>
            {
                if (vm != null)
                    await RatingManagerWrapper.RateEntriesAsync(new[] { vm.Entry }, _reference);
            };

            _reference.Closed += (_, _) => RatingManagerWrapper.ProcessGatheredRatings();
            _settings.Subscribe((_, _) => RatingManagerWrapper.InitializeRatings(), x => x.MiscUserRatings, this);
        }

        public ITestEntry FilteringOverride { get; set; }
        public RatingManagerWrapper RatingManagerWrapper { get; }

        public void Dispose()
        {
            _updateThrottleTimer.Stop();
            _settings.RemoveHandlers(this);
        }

        public event EventHandler AfterFiltering;

        public IEnumerable<Filter> GenerateEquivalentFilter()
        {
            var results = new List<Filter>();

            if (string.IsNullOrEmpty(_filteringFilterCondition.FilterText))
                results.Add(new Filter("Include all", false, new FilterCondition("!",
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.IsOrphaned))
                { InvertResults = true }));
            else
                results.Add(new Filter(_filteringFilterCondition.FilterText, false,
                    (FilterCondition)_filteringFilterCondition.Clone()));

            if (_settings.Settings.FilterHideMicrosoft)
                results.Add(new Filter("Published by Microsoft", true, new FilterCondition("Microsoft",
                    ComparisonMethod.Contains, nameof(ApplicationUninstallerEntry.Publisher))));

            if (!_settings.Settings.FilterShowStoreApps)
                results.Add(new Filter("Store Apps", true, new FilterCondition(nameof(UninstallerType.StoreApp),
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.UninstallerKind))));

            if (!_settings.Settings.FilterShowWinFeatures)
                results.Add(new Filter("Windows Features", true,
                    new FilterCondition(nameof(UninstallerType.WindowsFeature),
                        ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.UninstallerKind))));

            if (!_settings.Settings.AdvancedDisplayOrphans)
                results.Add(new Filter("Orphaned apps", true, new FilterCondition(true.ToString(),
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.IsOrphaned))));

            if (!_settings.Settings.FilterShowProtected)
                results.Add(new Filter("Protected apps", true, new FilterCondition(true.ToString(),
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.IsProtected))));

            if (!_settings.Settings.FilterShowSystemComponents)
                results.Add(new Filter("System Components", true, new FilterCondition(true.ToString(),
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.SystemComponent))));

            if (!_settings.Settings.FilterShowUpdates)
                results.Add(new Filter("Updates", true, new FilterCondition(true.ToString(),
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.IsUpdate))));

            if (!_settings.Settings.FilterShowTweaks)
                results.Add(new Filter("Tweaks", true, new FilterCondition(true.ToString(),
                    ComparisonMethod.Equals, nameof(ApplicationUninstallerEntry.IsScriptTweak))));

            return results;
        }

        private bool ListViewFilter(ApplicationUninstallerEntry entry)
        {
            if (entry == null) return false;

            if (FilteringOverride != null) return FilteringOverride.TestEntry(entry) == true;

            if (_settings.Settings.FilterHideMicrosoft && !string.IsNullOrEmpty(entry.Publisher) &&
                entry.Publisher.Contains("Microsoft"))
                return false;

            if (!_settings.Settings.FilterShowStoreApps && entry.UninstallerKind == UninstallerType.StoreApp)
                return false;

            if (!_settings.Settings.FilterShowWinFeatures && entry.UninstallerKind == UninstallerType.WindowsFeature)
                return false;

            if (!_settings.Settings.AdvancedDisplayOrphans && entry.IsOrphaned) return false;
            if (!_settings.Settings.FilterShowProtected && entry.IsProtected) return false;
            if (!_settings.Settings.FilterShowSystemComponents && entry.SystemComponent) return false;
            if (!_settings.Settings.FilterShowUpdates && entry.IsUpdate) return false;
            if (!_settings.Settings.FilterShowTweaks && entry.IsScriptTweak) return false;

            if (string.IsNullOrEmpty(_filteringFilterCondition.FilterText)) return true;
            return _filteringFilterCondition.TestEntry(entry) == true;
        }

        public void SetupListView()
        {
            _reference.UninstallerList.SetFilterPredicate(ListViewFilter);
            _reference.UninstallerList.AfterFilteringOrSorting += (x, y) => AfterFiltering?.Invoke(x, y);
        }

        public void UpdateColumnFiltering(bool anyUninstallers)
        {
            _reference.UninstallerList.EmptyMessage = anyUninstallers
                ? Localisable.SearchNothingFoundMessage
                : string.Empty;

            _updateThrottleTimer.Stop();
            _updateThrottleTimer.Start();
        }
    }
}
