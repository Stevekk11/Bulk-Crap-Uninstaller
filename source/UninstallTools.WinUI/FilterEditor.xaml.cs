/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using Klocman.Controls;
using Klocman.Localising;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools.Lists;

namespace UninstallTools.Controls
{
    public sealed partial class FilterEditor : UserControl
    {
        public event EventHandler FocusSearchTarget
        {
            add => SearchBoxControl.FocusSearchTarget += value;
            remove => SearchBoxControl.FocusSearchTarget -= value;
        }

        public event EventHandler ComparisonMethodChanged;

        private static readonly LocalisedEnumWrapper[] FilteringOptions;
        private static readonly Dictionary<string, ComparisonTargetInfo> PropertyTargets;
        private static readonly List<string> TargetDisplayNames;
        private FilterCondition _targetFilterCondition;
        private IReadOnlyList<string> _possibleStrings = Array.Empty<string>();
        private bool _updatingUi;

        static FilterEditor()
        {
            FilteringOptions = Enum.GetValues(typeof(ComparisonMethod))
                .Cast<ComparisonMethod>()
                .Select(x => new LocalisedEnumWrapper(x))
                .ToArray();

            PropertyTargets = new Dictionary<string, ComparisonTargetInfo>();
            foreach (var comparisonTarget in ComparisonTargetInfo.ComparisonTargets.OrderBy(x => x.DisplayName))
                PropertyTargets.Add(comparisonTarget.DisplayName, comparisonTarget);

            TargetDisplayNames = new List<string> { ComparisonTargetInfo.AllTargetComparison.DisplayName };
            TargetDisplayNames.AddRange(PropertyTargets.Keys);
        }

        public FilterEditor()
        {
            InitializeComponent();

            CompareMethodComboBox.ItemsSource = FilteringOptions;
            CompareMethodComboBox.SelectedIndex = 0;

            TargetPropertyComboBox.ItemsSource = TargetDisplayNames;
            TargetPropertyComboBox.SelectedIndex = 0;
        }

        private ComparisonTargetInfo SelectedTargetInfo
        {
            get
            {
                var selection = TargetPropertyComboBox.SelectedItem?.ToString();
                if (string.IsNullOrEmpty(selection))
                    return ComparisonTargetInfo.AllTargetComparison;
                return PropertyTargets.TryGetValue(selection, out var c)
                    ? c
                    : ComparisonTargetInfo.AllTargetComparison;
            }
        }

        public FilterCondition TargetFilterCondition
        {
            get => _targetFilterCondition;
            set
            {
                _targetFilterCondition = value;
                RefreshEditor();
            }
        }

        public bool ShowAsSearch
        {
            get => SearchBoxControl.Visibility == Visibility.Visible;
            set
            {
                SearchBoxControl.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                SearchBoxControl.IsEnabled = value;
                FilterAutoSuggestBox.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
                FilterAutoSuggestBox.IsEnabled = !value;
            }
        }

        public void RefreshEditor()
        {
            _updatingUi = true;
            try
            {
                if (_targetFilterCondition == null)
                {
                    IsEnabled = false;
                    FilterAutoSuggestBox.Text = string.Empty;
                    SearchBoxControl.ClearSearchBox();
                    InvertCheckBox.IsChecked = false;
                    TargetPropertyComboBox.SelectedIndex = 0;
                    CompareMethodComboBox.SelectedIndex = 0;
                    return;
                }

                IsEnabled = true;

                var option = FilteringOptions.FirstOrDefault(x => _targetFilterCondition.ComparisonMethod.Equals(x.TargetEnum));
                CompareMethodComboBox.SelectedItem = option ?? FilteringOptions[0];

                if (string.IsNullOrEmpty(_targetFilterCondition.TargetPropertyId))
                {
                    TargetPropertyComboBox.SelectedIndex = 0;
                }
                else
                {
                    var match = PropertyTargets.FirstOrDefault(x => x.Value.Id.Equals(_targetFilterCondition.TargetPropertyId));
                    var idx = match.Key != null ? TargetDisplayNames.IndexOf(match.Key) : 0;
                    TargetPropertyComboBox.SelectedIndex = Math.Max(0, idx);
                }

                var filterText = _targetFilterCondition.FilterText ?? string.Empty;
                if (FilterAutoSuggestBox.Text != filterText)
                    FilterAutoSuggestBox.Text = filterText;
                if (SearchBoxControl.SearchString != filterText)
                    SearchBoxControl.Search(filterText);

                if (InvertCheckBox.IsChecked != _targetFilterCondition.InvertResults)
                    InvertCheckBox.IsChecked = _targetFilterCondition.InvertResults;
            }
            finally
            {
                _updatingUi = false;
            }
        }

        public void FocusSearchbox()
        {
            if (ShowAsSearch)
                SearchBoxControl.FocusSearchBox();
            else
                FilterAutoSuggestBox.Focus(FocusState.Programmatic);
        }

        public void Search(string searchStr, ComparisonMethod method, string targetPropertyName = null, bool negate = false)
        {
            if (_targetFilterCondition == null) return;
            _targetFilterCondition.ComparisonMethod = method;
            _targetFilterCondition.InvertResults = negate;
            _targetFilterCondition.FilterText = searchStr ?? string.Empty;
            _targetFilterCondition.TargetPropertyId = targetPropertyName;

            RefreshEditor();
            OnComparisonMethodChanged();
        }

        private void OnComparisonMethodChanged()
        {
            if (!_updatingUi && IsEnabled)
                ComparisonMethodChanged?.Invoke(this, EventArgs.Empty);
        }

        private void CompareMethodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingUi || _targetFilterCondition == null) return;
            if (CompareMethodComboBox.SelectedItem is not LocalisedEnumWrapper wrapper) return;

            var method = (ComparisonMethod)wrapper.TargetEnum;
            if (_targetFilterCondition.ComparisonMethod == method) return;

            _targetFilterCondition.ComparisonMethod = method;
            OnComparisonMethodChanged();
        }

        private void SearchBoxControl_SearchTextChanged(object sender, SearchBox.SearchEventArgs e)
        {
            if (_updatingUi || _targetFilterCondition == null) return;
            if (_targetFilterCondition.FilterText == e.SearchText) return;

            _targetFilterCondition.FilterText = e.SearchText;
            OnComparisonMethodChanged();
        }

        private void FilterAutoSuggestBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput && _possibleStrings.Count > 0)
            {
                var q = sender.Text ?? string.Empty;
                sender.ItemsSource = string.IsNullOrEmpty(q)
                    ? _possibleStrings
                    : _possibleStrings.Where(s => s.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (_updatingUi || _targetFilterCondition == null) return;
            var text = sender.Text ?? string.Empty;
            if (_targetFilterCondition.FilterText == text) return;

            _targetFilterCondition.FilterText = text;
            OnComparisonMethodChanged();
        }

        private void InvertCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingUi || _targetFilterCondition == null) return;
            var isChecked = InvertCheckBox.IsChecked == true;
            if (_targetFilterCondition.InvertResults == isChecked) return;

            _targetFilterCondition.InvertResults = isChecked;
            OnComparisonMethodChanged();
        }

        private void TargetPropertyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var targetInfo = SelectedTargetInfo;
            _possibleStrings = targetInfo?.PossibleStrings ?? Array.Empty<string>();
            SearchBoxControl.AutoCompleteSuggestions = _possibleStrings;

            if (_updatingUi || _targetFilterCondition == null || targetInfo == null) return;

            if (string.Equals(_targetFilterCondition.TargetPropertyId, targetInfo.Id, StringComparison.InvariantCultureIgnoreCase))
                return;

            _targetFilterCondition.TargetPropertyId = targetInfo.Id;
            OnComparisonMethodChanged();
        }
    }
}
