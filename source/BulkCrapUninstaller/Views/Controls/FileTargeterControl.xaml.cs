/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman.Extensions;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed class DirectoriesSelectedEventArgs : EventArgs
    {
        public DirectoriesSelectedEventArgs(ICollection<DirectoryInfo> selectedFiles)
        {
            SelectedFiles = selectedFiles;
        }

        public ICollection<DirectoryInfo> SelectedFiles { get; }
    }

    public sealed partial class FileTargeterControl : UserControl
    {
        public FileTargeterControl()
        {
            InitializeComponent();
        }

        public Window OwnerWindow { get; set; }

        public event EventHandler<DirectoriesSelectedEventArgs> DirectoriesSelected;

        private void ProcessFiles(ICollection<string> files)
        {
            if (files == null || files.Count < 1)
                return;

            var folders = new List<string>();

            foreach (var file in files)
            {
                var fname = file;
                if (string.IsNullOrEmpty(fname)) continue;

                RewindDropLoop:

                if (Directory.Exists(fname))
                {
                    folders.Add(fname);
                    continue;
                }

                if (!File.Exists(fname))
                {
                    try
                    {
                        fname = ProcessTools.SeparateArgsFromCommand(file).FileName;
                        if (Directory.Exists(fname))
                        {
                            folders.Add(fname);
                            continue;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex);
                    }
                }

                if (fname.TrimEnd().EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var result = WindowsTools.ResolveShortcut(fname);
                        if (result != null)
                        {
                            fname = result;
                            goto RewindDropLoop;
                        }
                    }
                    catch (Exception ex)
                    {
                        PremadeDialogs.GenericError(ex);
                    }
                }
                else
                {
                    try
                    {
                        folders.Add(Path.GetDirectoryName(fname));
                    }
                    catch (Exception ex)
                    {
                        PremadeDialogs.GenericError(ex);
                    }
                }
            }

            var distinctFolders = folders.Where(x => x != null)
                .Select(x => x.SafeNormalize().ToLowerInvariant().Trim().Trim('\'', '"').Trim())
                .Distinct();

            var folderInfos = distinctFolders.Select(x =>
            {
                try { return new DirectoryInfo(x); }
                catch (Exception ex) { Console.WriteLine(ex); return null; }
            }).Where(x => x != null);

            var results = folderInfos
                .Where(x => !UninstallToolsGlobalConfig.IsSystemDirectory(x) && !UninstallToolsGlobalConfig.IsKnownFolder(x))
                .ToList();

            DirectoriesSelected?.Invoke(this, new DirectoriesSelectedEventArgs(results));
        }

        private async void SelectFilesButton_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add("*");
            WinUIWindowExtensions.InitializePicker(picker, OwnerWindow ?? CustomMessageBox.DefaultOwner);
            var files = await picker.PickMultipleFilesAsync();
            if (files != null && files.Count > 0)
                ProcessFiles(files.Select(f => f.Path).ToList());
        }

        private async void SelectFolderButton_Click(object sender, RoutedEventArgs e)
        {
            var path = await MessageBoxes.SelectFolderAsync(Localisable.FileTargeter_SelectDirectoryWithAppsToRemove, OwnerWindow);
            if (!string.IsNullOrEmpty(path))
                ProcessFiles(new[] { path });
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
            ProcessFiles(items.Select(i => i.Path).ToList());
        }
    }
}
