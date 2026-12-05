/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using UninstallTools;
using UninstallTools.WinUI;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using Windows.System;

namespace BulkCrapUninstaller.Views
{
    public sealed class PropertyRowItem
    {
        public string Name { get; init; }
        public string Value { get; init; }
    }

    public sealed partial class PropertiesWindow : Window
    {
        private ApplicationUninstallerEntry _entry;

        public PropertiesWindow()
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(720, 560));
            this.SetWindowIconFromEntryExe();

            HeaderNameText.Text = Localisable.PropertiesWindow_Table_Name;
            HeaderValueText.Text = Localisable.PropertiesWindow_Table_Value;

            InfoTypeComboBox.ItemsSource = new[]
            {
                InfoType.Overview,
                InfoType.FileInfo,
                InfoType.Certificate,
                InfoType.Registry
            };
            InfoTypeComboBox.SelectedIndex = 0;

            if (Content is UIElement root)
            {
                root.KeyDown += (s, e) =>
                {
                    if (e.Key == VirtualKey.Escape)
                    {
                        Close();
                        e.Handled = true;
                    }
                };
            }
        }

        public static void ShowProperties(Window owner, ApplicationUninstallerEntry entry)
        {
            if (entry == null) return;
            var win = new PropertiesWindow();
            win.ShowPropertiesFor(entry);
            if (owner != null)
                win.CenterOnWindow(owner);
            win.Activate();
        }

        public void ShowPropertiesFor(ApplicationUninstallerEntry entry)
        {
            _entry = entry;
            if (entry == null) return;

            Title = $"{entry.DisplayName} - Properties";
            AppNameTextBlock.Text = entry.DisplayName ?? string.Empty;
            PublisherTextBlock.Text = entry.Publisher ?? string.Empty;
            _ = LoadIconAsync(entry);
            PopulateTable();
        }

        private async System.Threading.Tasks.Task LoadIconAsync(ApplicationUninstallerEntry entry)
        {
            AppIconImage.Source = await WinUIWindowExtensions.LoadImageFromBytesAsync(entry.GetIconBytes());
        }

        private void PopulateTable()
        {
            if (_entry == null)
            {
                PropertiesListView.ItemsSource = null;
                return;
            }

            var infoType = InfoTypeComboBox.SelectedItem is InfoType t ? t : InfoType.Overview;
            var dt = AppPropertiesGatherer.GetInfo(_entry, infoType);
            var rows = new List<PropertyRowItem>();
            if (dt != null)
            {
                foreach (DataRow row in dt.Rows)
                {
                    rows.Add(new PropertyRowItem
                    {
                        Name = row[0]?.ToString() ?? string.Empty,
                        Value = row[1]?.ToString() ?? string.Empty
                    });
                }
            }
            PropertiesListView.ItemsSource = rows;
        }

        private void InfoTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            PopulateTable();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            PopulateTable();
        }

        private void CopySelected_Click(object sender, RoutedEventArgs e)
        {
            var items = PropertiesListView.SelectedItems.OfType<PropertyRowItem>().ToList();
            if (items.Count == 0 && PropertiesListView.ItemsSource is IEnumerable<PropertyRowItem> all)
                items = all.ToList();

            var text = string.Join(Environment.NewLine, items.Select(x => $"{x.Name}\t{x.Value}"));
            CopyToClipboard(text);
        }

        private void CopyValue_Click(object sender, RoutedEventArgs e)
        {
            var items = PropertiesListView.SelectedItems.OfType<PropertyRowItem>().ToList();
            if (items.Count == 0) return;
            var text = string.Join(Environment.NewLine, items.Select(x => x.Value));
            CopyToClipboard(text);
        }

        private void PropertiesListView_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (PropertiesListView.SelectedItem is PropertyRowItem item)
                CopyToClipboard(item.Value);
        }

        private static void CopyToClipboard(string text)
        {
            var dp = new DataPackage();
            dp.SetText(text ?? string.Empty);
            Clipboard.SetContent(dp);
        }

        private async void SaveToFile_Click(object sender, RoutedEventArgs e)
        {
            if (PropertiesListView.ItemsSource is not IEnumerable<PropertyRowItem> rows) return;

            var picker = new FileSavePicker();
            picker.FileTypeChoices.Add("Text file", new[] { ".txt" });
            picker.FileTypeChoices.Add("CSV file", new[] { ".csv" });
            picker.SuggestedFileName = $"{_entry?.DisplayName ?? "properties"}";
            WinUIWindowExtensions.InitializePicker(picker, this);

            var file = await picker.PickSaveFileAsync();
            if (file == null) return;

            try
            {
                var sb = new StringBuilder();
                foreach (var row in rows)
                {
                    sb.AppendLine($"{row.Name}\t{row.Value}");
                }
                await File.WriteAllTextAsync(file.Path, sb.ToString());
            }
            catch (Exception ex)
            {
                await MessageBoxes.ExportFailedAsync(ex.Message, this);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
