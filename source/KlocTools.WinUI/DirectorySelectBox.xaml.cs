/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Klocman.Forms;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace Klocman.Controls
{
    public sealed partial class DirectorySelectBox : UserControl
    {
        private readonly Regex _invalidCharsRegex;

        public DirectorySelectBox()
        {
            InitializeComponent();
            var regexSearch = new string(Path.GetInvalidPathChars());
            _invalidCharsRegex = new Regex($"[{Regex.Escape(regexSearch)}]");
        }

        public Window OwnerWindow { get; set; }

        public string DirectoryPath
        {
            get => PathTextBox.Text;
            set
            {
                var next = value ?? string.Empty;
                if (PathTextBox.Text != next)
                {
                    PathTextBox.Text = next;
                    DirectoryPathChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public event EventHandler DirectoryPathChanged;

        private async void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, OwnerWindow ?? CustomMessageBox.DefaultOwner);
            var folder = await picker.PickSingleFolderAsync();
            if (folder != null)
                DirectoryPath = folder.Path;
        }

        private void PathTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            DirectoryPathChanged?.Invoke(this, EventArgs.Empty);
        }

        private void PathTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            DirectoryPath = _invalidCharsRegex.Replace(DirectoryPath, string.Empty);
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            if (e.DataView.Contains(StandardDataFormats.StorageItems))
                e.AcceptedOperation = DataPackageOperation.Link;
        }

        private async void OnDrop(object sender, DragEventArgs e)
        {
            if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
            var items = await e.DataView.GetStorageItemsAsync();
            var folder = items.OfType<StorageFolder>().FirstOrDefault();
            if (folder != null)
            {
                DirectoryPath = folder.Path;
                return;
            }
            var firstPath = items.Select(i => i.Path).FirstOrDefault(Directory.Exists);
            if (!string.IsNullOrEmpty(firstPath))
                DirectoryPath = firstPath;
        }
    }
}
