/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools;
using UninstallTools.Lists;
using Windows.Storage.Pickers;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed partial class AdvancedFilters : UserControl
    {
        public event EventHandler CurrentListChanged;
        public event EventHandler CurrentListFileNameChanged;
        public event EventHandler FiltersChanged;
        public event EventHandler UnsavedChangesChanged;

        private static readonly string DefaultUninstallListPath =
            Path.Combine(Program.AssemblyLocation.FullName, Properties.Resources.DefaultUninstallListFilename);

        private string _currentListFileName;
        private bool _unsavedChanges;

        public UninstallList CurrentList => ListEditor.CurrentList;
        public Func<IEnumerable<ApplicationUninstallerEntry>> SelectedEntryGetter { get; set; }

        public Window OwnerWindow
        {
            get => ListEditor.OwnerWindow;
            set => ListEditor.OwnerWindow = value;
        }

        public bool UnsavedChanges
        {
            get => _unsavedChanges;
            private set
            {
                if (_unsavedChanges == value) return;
                _unsavedChanges = value;
                UnsavedChangesChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public string CurrentListFileName
        {
            get => _currentListFileName;
            private set
            {
                if (_currentListFileName == value) return;
                _currentListFileName = value;
                CurrentListFileNameChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public AdvancedFilters()
        {
            InitializeComponent();
            ListEditor.CurrentListChanged += OnCurrentListChanged;
            ListEditor.FiltersChanged += OnFiltersChanged;
            DeleteDefaultButton.IsEnabled = File.Exists(DefaultUninstallListPath);
        }

        private async Task<bool> AskToSaveUnsavedAsync()
        {
            if (!UnsavedChanges || ListEditor.CurrentList == null)
                return true;

            switch (await MessageBoxes.AskToSaveUninstallListAsync())
            {
                case MessageBoxes.PressedButton.Cancel:
                    return false;
                case MessageBoxes.PressedButton.Yes:
                    return await ShowSaveDialogAsync();
                case MessageBoxes.PressedButton.No:
                    return true;
                default:
                    return false;
            }
        }

        public void LoadUninstallList(UninstallList list)
        {
            CurrentListFileName = string.Empty;
            ListEditor.CurrentList = list;
        }

        public async void LoadUninstallList(string fileName)
        {
            try
            {
                var result = UninstallList.ReadFromFile(fileName);
                CurrentListFileName = fileName;
                ListEditor.CurrentList = result;
                UnsavedChanges = false;
            }
            catch (SecurityException ex)
            {
                PremadeDialogs.GenericError(ex);
            }
            catch (Exception ex)
            {
                await MessageBoxes.OpenUninstallListErrorAsync(Localisable.MessageBoxes_Error_details + ex.Message);
            }
        }

        public async Task LoadUninstallListAsync()
        {
            if (!await AskToSaveUnsavedAsync()) return;

            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(".bcul");
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, OwnerWindow ?? CustomMessageBox.DefaultOwner);
            var file = await picker.PickSingleFileAsync();
            if (file != null)
                LoadUninstallList(file.Path);
        }

        private async Task<bool> ShowSaveDialogAsync()
        {
            if (CurrentList == null) return false;
            var picker = new FileSavePicker();
            picker.FileTypeChoices.Add("BCU Uninstall List", new List<string> { ".bcul" });
            picker.SuggestedFileName = !string.IsNullOrEmpty(CurrentListFileName)
                ? Path.GetFileNameWithoutExtension(CurrentListFileName)
                : "UninstallList";
            WinUIWindowExtensions.InitializePicker(picker, OwnerWindow ?? CustomMessageBox.DefaultOwner);

            var file = await picker.PickSaveFileAsync();
            if (file == null) return false;

            try
            {
                CurrentList.SaveToFile(file.Path);
                CurrentListFileName = file.Path;
                UnsavedChanges = false;
                return true;
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
                return false;
            }
        }

        private void OnCurrentListChanged(object sender, EventArgs e)
        {
            if (CurrentList == null)
                CurrentListFileName = string.Empty;

            UnsavedChanges = false;
            CurrentListChanged?.Invoke(sender, e);
        }

        private void OnFiltersChanged(object sender, EventArgs e)
        {
            UnsavedChanges = true;
            FiltersChanged?.Invoke(sender, e);
        }

        public void RepopulateList()
        {
            ListEditor.PopulateList();
            OnFiltersChanged(this, EventArgs.Empty);
        }

        private async void OpenButton_Click(object sender, RoutedEventArgs e) => await LoadUninstallListAsync();
        private async void SaveButton_Click(object sender, RoutedEventArgs e) => await ShowSaveDialogAsync();

        private void SaveDefaultButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentList == null) return;
            CurrentList.SaveToFile(DefaultUninstallListPath);
            CurrentListFileName = DefaultUninstallListPath;
            DeleteDefaultButton.IsEnabled = true;
        }

        private void DeleteDefaultButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (File.Exists(DefaultUninstallListPath))
                    File.Delete(DefaultUninstallListPath);
                DeleteDefaultButton.IsEnabled = false;
            }
            catch (SystemException ex)
            {
                PremadeDialogs.GenericError(ex);
            }
        }

        private void AddSelectedButton_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedEntryGetter == null || CurrentList == null) return;
            var entries = SelectedEntryGetter();
            var filters = entries.Select(x => new Filter(x.DisplayName, false,
                new FilterCondition(x.DisplayName, ComparisonMethod.Equals,
                    nameof(ApplicationUninstallerEntry.DisplayName))));
            CurrentList.AddItems(filters);
            RepopulateList();
        }

        private async void CloseAdvancedButton_Click(object sender, RoutedEventArgs e)
        {
            if (!await AskToSaveUnsavedAsync()) return;
            ListEditor.CurrentList = null;
        }
    }
}
