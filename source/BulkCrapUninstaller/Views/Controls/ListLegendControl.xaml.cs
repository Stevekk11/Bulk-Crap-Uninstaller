using System;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Properties;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed partial class ListLegendControl : UserControl
    {
        public event EventHandler CloseRequested;

        public ListLegendControl()
        {
            InitializeComponent();
            Settings.Default.SettingBinder.Subscribe((_, _) => UpdateColors(), settings => settings.MiscColorblind, this);
            Unloaded += (_, _) => Settings.Default.SettingBinder.RemoveHandlers(this);
            UpdateColors();
        }

        public void UpdateColors()
        {
            SwatchInvalid.Background = new SolidColorBrush(ApplicationListConstants.Colors.InvalidColor.ToWinUIColor());
            SwatchOrphaned.Background = new SolidColorBrush(ApplicationListConstants.Colors.UnregisteredColor.ToWinUIColor());
            SwatchUnverified.Background = new SolidColorBrush(ApplicationListConstants.Colors.UnverifiedColor.ToWinUIColor());
            SwatchVerified.Background = new SolidColorBrush(ApplicationListConstants.Colors.VerifiedColor.ToWinUIColor());
            SwatchWinFeature.Background = new SolidColorBrush(ApplicationListConstants.Colors.WindowsFeatureColor.ToWinUIColor());
            SwatchStoreApp.Background = new SolidColorBrush(ApplicationListConstants.Colors.WindowsStoreAppColor.ToWinUIColor());
        }

        public bool InvalidEnabled
        {
            get => RowInvalid.Visibility == Visibility.Visible;
            set => RowInvalid.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        public bool WinFeatureEnabled
        {
            get => RowWinFeature.Visibility == Visibility.Visible;
            set => RowWinFeature.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        public bool CertificatesEnabled
        {
            get => RowVerified.Visibility == Visibility.Visible;
            set
            {
                var v = value ? Visibility.Visible : Visibility.Collapsed;
                RowVerified.Visibility = v;
                RowUnverified.Visibility = v;
            }
        }

        public bool OrphanedEnabled
        {
            get => RowOrphaned.Visibility == Visibility.Visible;
            set => RowOrphaned.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        public bool StoreAppEnabled
        {
            get => RowStoreApp.Visibility == Visibility.Visible;
            set => RowStoreApp.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UserControl_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
