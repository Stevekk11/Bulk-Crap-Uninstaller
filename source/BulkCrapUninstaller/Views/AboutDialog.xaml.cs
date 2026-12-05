/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman.Forms.Tools;
using Klocman.Tools;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class AboutDialog : ContentDialog
    {
        public AboutDialog()
        {
            InitializeComponent();
            var asm = Assembly.GetExecutingAssembly();
            var ver = asm.GetName().Version;
            var arch = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture;
            VersionTextBlock.Text = $"Version {ver} ({arch})";

            var copyright = asm.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;
            if (!string.IsNullOrEmpty(copyright))
                CopyrightTextBlock.Text = copyright;

            CloseButtonText = Buttons.ButtonClose;
            LoadNotices();
        }

        private void LoadNotices()
        {
            try
            {
                var path = MessageBoxes.GetBundledFilePath(Properties.Resources.LicenceFilename);
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    NoticesTextBox.Text = File.ReadAllText(path);
                    return;
                }
            }
            catch
            {
                // Ignore read failure and fall back to concise summary
            }

            NoticesTextBox.Text =
                "Licensed under the Apache License, Version 2.0.\n" +
                "Icons: Icons8 / open-source contributors.\n" +
                "Crash reporting: NBug (MIT License).\n" +
                "UI framework: Windows App SDK / WinUI 3 (MIT License).";
        }

        public static async Task ShowAsync(Window owner)
        {
            if (owner?.Content?.XamlRoot == null) return;
            var dialog = new AboutDialog
            {
                XamlRoot = owner.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.HomepageUrl) });
        }

        private void ContentDialog_SecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            MessageBoxes.DisplayLicense();
        }

        private async void GithubButton_Click(object sender, RoutedEventArgs e)
        {
            await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.GithubLink) });
        }

        private async void DonateButton_Click(object sender, RoutedEventArgs e)
        {
            await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.DonateLink) });
        }

        private void PrivacyButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxes.DisplayPrivacyPolicy();
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxes.DisplayHelp();
        }

        private async void FeedbackButton_Click(object sender, RoutedEventArgs e)
        {
            await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.SubmitFeedbackLink) });
        }
    }
}
