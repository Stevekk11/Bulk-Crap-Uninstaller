/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions.Ratings;
using BulkCrapUninstaller.Properties;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class RatingDialog : ContentDialog
    {
        public UninstallerRating Result { get; private set; } = UninstallerRating.Unknown;

        public RatingDialog(string applicationName)
        {
            InitializeComponent();
            Title = "Rate uninstaller";
            TargetNameTextBlock.Text = applicationName ?? string.Empty;
            CloseButtonText = Buttons.ButtonCancel;
        }

        public static async Task<UninstallerRating> ShowRateDialogAsync(Window owner, string applicationName)
        {
            var xamlRoot = owner?.GetSafeXamlRoot();
            if (xamlRoot == null) return UninstallerRating.Unknown;

            var dlg = new RatingDialog(applicationName) { XamlRoot = xamlRoot };
            await dlg.ShowAsync();
            return dlg.Result;
        }

        private void GoodButton_Click(object sender, RoutedEventArgs e)
        {
            Result = UninstallerRating.Good;
            Hide();
        }

        private void NeutralButton_Click(object sender, RoutedEventArgs e)
        {
            Result = UninstallerRating.Neutral;
            Hide();
        }

        private void BadButton_Click(object sender, RoutedEventArgs e)
        {
            Result = UninstallerRating.Bad;
            Hide();
        }
    }
}
