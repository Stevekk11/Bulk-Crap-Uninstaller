/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman.Forms.Tools;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class NewsDialog : ContentDialog
    {
        public NewsDialog(bool isFirstStart)
        {
            InitializeComponent();
            CloseButtonText = Buttons.ButtonClose;
            Title = isFirstStart ? Localisable.NewsPopup_FirstStartTitle : Localisable.NewsPopup_UpdatedTitle;
            HeadingTextBlock.Text = $"Bulk Crap Uninstaller v{Program.AssemblyVersion}";
            NewsTextBox.Text = LoadReleaseNotes();
        }

        private static string LoadReleaseNotes()
        {
            try
            {
                var readmePath = Path.Combine(Program.AssemblyLocation.FullName, "ReleaseNotes.txt");
                if (File.Exists(readmePath))
                    return File.ReadAllText(readmePath);
            }
            catch
            {
                // Fallback below
            }

            return "Bulk Crap Uninstaller has been updated to WinUI 3.\n\n" +
                   "All core uninstallation, leftover cleanup, startup management, filtering, list export/import, " +
                   "automated uninstalls, and rating features are available.\n\n" +
                   $"Visit {Properties.Resources.GithubReleasesLink} for full release notes and changelogs.";
        }

        public static async Task ShowNewsAsync(Window owner)
        {
            if (owner?.Content?.XamlRoot == null) return;
            var isFirstStart = Settings.Default.MiscFirstRun;
            var dialog = new NewsDialog(isFirstStart)
            {
                XamlRoot = owner.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.GithubReleasesLink) });
        }
    }
}
