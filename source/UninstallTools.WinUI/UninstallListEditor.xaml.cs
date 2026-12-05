/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools.Lists;
using UninstallTools.Properties;
using Windows.Storage.Pickers;

namespace UninstallTools.Controls
{
    public sealed class FilterListItemViewModel : INotifyPropertyChanged
    {
        public Filter Filter { get; }

        public FilterListItemViewModel(Filter filter)
        {
            Filter = filter;
        }

        public string Name => Filter.Name;
        public string ModeText => Filter.ExcludeToString(Filter.Exclude);
        public string ConditionCountText => $"({Filter.ComparisonEntries.Count})";

        public event PropertyChangedEventHandler PropertyChanged;

        public void Refresh()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ModeText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ConditionCountText)));
        }
    }

    public sealed partial class UninstallListEditor : UserControl
    {
        private UninstallList _currentList;
        private readonly ObservableCollection<FilterListItemViewModel> _filterItems = new();
        private bool _updatingUi;

        public UninstallListEditor()
        {
            InitializeComponent();
            FiltersListView.ItemsSource = _filterItems;
            FilterTypeComboBox.SelectedIndex = 0;

            FilterEditorControl.ComparisonMethodChanged += OnFiltersChanged;
            FilterEditorControl.LostFocus += (_, _) => RefreshSelectedFilter();
            FilterEditorControl.TargetFilterCondition = null;
            SetDetailsEnabled(false);
        }

        public Window OwnerWindow { get; set; }

        public UninstallList CurrentList
        {
            get => _currentList;
            set
            {
                _currentList = value;
                IsEnabled = _currentList != null;
                PopulateList();
                OnCurrentListChanged(this, EventArgs.Empty);
            }
        }

        private FilterListItemViewModel SelectedFilterVm => FiltersListView.SelectedItem as FilterListItemViewModel;
        private Filter CurrentlySelected => SelectedFilterVm?.Filter;

        public event EventHandler CurrentListChanged;
        public event EventHandler FiltersChanged;

        private void SetDetailsEnabled(bool enabled)
        {
            FilterNameTextBox.IsEnabled = enabled;
            FilterTypeComboBox.IsEnabled = enabled;
            AddConditionButton.IsEnabled = enabled;
            RemoveConditionButton.IsEnabled = enabled && ConditionsListView.SelectedItem != null;
            ConditionsListView.IsEnabled = enabled;
            if (!enabled)
                FilterEditorControl.TargetFilterCondition = null;
        }

        private void OnCurrentListChanged(object sender, EventArgs e)
        {
            OnFiltersChanged(sender, EventArgs.Empty);
            CurrentListChanged?.Invoke(sender, e);
        }

        private void OnFiltersChanged(object sender, EventArgs e)
        {
            RefreshSelectedFilter();
            RefreshConditionsDisplay();
            FiltersChanged?.Invoke(sender, e);
        }

        public void PopulateList()
        {
            _filterItems.Clear();
            ConditionsListView.Items.Clear();
            FilterNameTextBox.Text = string.Empty;
            FilterTypeComboBox.SelectedIndex = 0;
            SetDetailsEnabled(false);

            if (CurrentList == null)
                return;

            foreach (var f in CurrentList.Filters)
                _filterItems.Add(new FilterListItemViewModel(f));
        }

        private void RefreshSelectedFilter()
        {
            SelectedFilterVm?.Refresh();
        }

        private void PopulateConditions()
        {
            ConditionsListView.Items.Clear();
            var selection = CurrentlySelected;
            if (selection?.ComparisonEntries != null)
            {
                foreach (var c in selection.ComparisonEntries.AsEnumerable().Reverse())
                    ConditionsListView.Items.Add(c);
            }
            RemoveConditionButton.IsEnabled = ConditionsListView.SelectedItem != null;
        }

        private void RefreshConditionsDisplay()
        {
            var selected = ConditionsListView.SelectedItem;
            if (selected == null) return;
            var idx = ConditionsListView.SelectedIndex;
            if (idx >= 0 && idx < ConditionsListView.Items.Count)
            {
                ConditionsListView.Items[idx] = selected;
                ConditionsListView.SelectedIndex = idx;
            }
        }

        private void AddFilterButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentList == null) return;
            Filter newItem;
            try
            {
                newItem = new Filter(Localisation.UninstallListEditor_NewFilter, Localisation.UninstallListEditor_NewFilter);
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
                return;
            }

            CurrentList.Add(newItem);
            PopulateList();
            FiltersListView.SelectedItem = _filterItems.FirstOrDefault(x => ReferenceEquals(x.Filter, newItem));
            OnFiltersChanged(sender, EventArgs.Empty);
        }

        private void RemoveFilterButton_Click(object sender, RoutedEventArgs e)
        {
            var item = CurrentlySelected;
            if (item == null || CurrentList == null) return;

            CurrentList.Remove(item);
            PopulateList();
            OnFiltersChanged(sender, EventArgs.Empty);
        }

        private async void ImportFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentList == null) return;

            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(".bcul");
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, OwnerWindow ?? CustomMessageBox.DefaultOwner);
            var file = await picker.PickSingleFileAsync();
            if (file == null) return;

            try
            {
                CurrentList.AddItems(UninstallList.ReadFromFile(file.Path).Filters);
                PopulateList();
                OnFiltersChanged(sender, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
            }
        }

        private void FiltersListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _updatingUi = true;
            try
            {
                var selection = CurrentlySelected;
                if (selection != null)
                {
                    FilterNameTextBox.Text = selection.Name ?? string.Empty;
                    FilterTypeComboBox.SelectedIndex = selection.Exclude ? 1 : 0;
                    SetDetailsEnabled(true);
                }
                else
                {
                    SetDetailsEnabled(false);
                }

                PopulateConditions();
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private void FilterNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_updatingUi || CurrentlySelected == null) return;
            CurrentlySelected.Name = FilterNameTextBox.Text ?? string.Empty;
            RefreshSelectedFilter();
        }

        private void FilterTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingUi || CurrentlySelected == null) return;
            CurrentlySelected.Exclude = FilterTypeComboBox.SelectedIndex != 0;
            RefreshSelectedFilter();
            OnFiltersChanged(sender, EventArgs.Empty);
        }

        private void ConditionsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RemoveConditionButton.IsEnabled = ConditionsListView.SelectedItem != null;
            if (ConditionsListView.SelectedItem is not FilterCondition item)
                FilterEditorControl.TargetFilterCondition = null;
            else if (!ReferenceEquals(FilterEditorControl.TargetFilterCondition, item))
                FilterEditorControl.TargetFilterCondition = item;
        }

        private void AddConditionButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentlySelected == null) return;
            FilterEditorControl.TargetFilterCondition = null;
            CurrentlySelected.ComparisonEntries.Add(new FilterCondition());
            PopulateConditions();
            OnFiltersChanged(sender, EventArgs.Empty);
        }

        private void RemoveConditionButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentlySelected == null || ConditionsListView.SelectedItem is not FilterCondition item) return;
            FilterEditorControl.TargetFilterCondition = null;
            CurrentlySelected.ComparisonEntries.Remove(item);
            PopulateConditions();
            OnFiltersChanged(sender, EventArgs.Empty);
        }
    }
}
