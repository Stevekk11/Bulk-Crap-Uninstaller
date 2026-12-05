/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class FeedbackDialog : ContentDialog
    {
        public FeedbackDialog(bool showDisableCheckbox)
        {
            InitializeComponent();
            CloseButtonText = Buttons.ButtonClose;
            NeverShowCheckBox.Visibility = showDisableCheckbox ? Visibility.Visible : Visibility.Collapsed;
            NeverShowCheckBox.IsEnabled = showDisableCheckbox;

            Settings.Default.SettingBinder.BindControl(NeverShowCheckBox, x => x.MiscFeedbackNagNeverShow, this);
            Settings.Default.SettingBinder.SendUpdates(this);

            Closed += (_, _) => Settings.Default.SettingBinder.RemoveHandlers(this);
        }

        public static async Task ShowFeedbackAsync(Window owner, bool showDisableCheckbox)
        {
            if (owner?.Content?.XamlRoot == null) return;
            var dialog = new FeedbackDialog(showDisableCheckbox)
            {
                XamlRoot = owner.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async void SendFeedback_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.SubmitFeedbackLink) });

        private async void Rate_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.ReviewLink) });

        private async void Twitter_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.TwitterLink) });

        private async void SubmitGithub_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.GithubNewIssueLink) });

        private async void Issues_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.GithubIssuesLink) });

        private async void Translate_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.TranslateLink) });

        private async void Donate_Click(object sender, RoutedEventArgs e)
            => await MainWindow.OpenUrlsAsync(new[] { new Uri(Properties.Resources.DonateLink) });
    }
}
