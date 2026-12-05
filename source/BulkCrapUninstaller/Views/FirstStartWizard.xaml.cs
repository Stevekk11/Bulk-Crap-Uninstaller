/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class FirstStartWizard : Window
    {
        private readonly TaskCompletionSource<bool> _tcs = new();
        private int _pageIndex;
        private bool _openFullSettingsRequested;
        private string _initialLanguage;

        public FirstStartWizard()
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(600, 440));
            this.SetWindowIconFromEntryExe();

            LoadValues();
            ShowPage(0);

            Closed += (_, _) =>
            {
                SaveValues();
                _tcs.TrySetResult(_openFullSettingsRequested);
            };
        }

        public static Task<bool> ShowFirstStartAsync(Window owner)
        {
            var win = new FirstStartWizard();
            if (owner != null)
                win.CenterOnWindow(owner);
            win.Activate();
            return win._tcs.Task;
        }

        private void LoadValues()
        {
            var langs = CultureConfigurator.SupportedLanguages.ToList();
            LanguageComboBox.ItemsSource = langs;
            LanguageComboBox.DisplayMemberPath = nameof(CultureInfo.DisplayName);
            _initialLanguage = Settings.Default.Language;
            LanguageComboBox.SelectedItem = langs.FirstOrDefault(x =>
                string.Equals(x.Name, Settings.Default.Language, StringComparison.OrdinalIgnoreCase))
                ?? langs.FirstOrDefault(x => x.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase));

            var s = Settings.Default;
            UseCheckboxesCheckBox.IsChecked = s.UninstallerListUseCheckboxes;
            UseGroupsCheckBox.IsChecked = s.UninstallerListUseGroups;
            ShowTreeMapCheckBox.IsChecked = s.ShowTreeMap;
            UseSystemThemeCheckBox.IsChecked = s.WindowUseSystemTheme;
            ColorblindCheckBox.IsChecked = s.MiscColorblind;

            ScanStoreAppsCheckBox.IsChecked = s.ScanStoreApps;
            ScanWinFeaturesCheckBox.IsChecked = s.ScanWinFeatures;
            ScanWinUpdatesCheckBox.IsChecked = s.ScanWinUpdates;
            TestCertificatesCheckBox.IsChecked = s.AdvancedTestCertificates;
            CheckUpdatesCheckBox.IsChecked = s.MiscCheckForUpdates;
            UserRatingsCheckBox.IsChecked = s.MiscUserRatings;
            SendStatsCheckBox.IsChecked = s.MiscSendStatistics;
        }

        private void SaveValues()
        {
            var s = Settings.Default;
            if (LanguageComboBox.SelectedItem is CultureInfo ci)
                s.Language = ci.Name;

            s.UninstallerListUseCheckboxes = UseCheckboxesCheckBox.IsChecked == true;
            s.UninstallerListUseGroups = UseGroupsCheckBox.IsChecked == true;
            s.ShowTreeMap = ShowTreeMapCheckBox.IsChecked == true;
            s.WindowUseSystemTheme = UseSystemThemeCheckBox.IsChecked == true;
            s.MiscColorblind = ColorblindCheckBox.IsChecked == true;

            s.ScanStoreApps = ScanStoreAppsCheckBox.IsChecked == true;
            s.ScanWinFeatures = ScanWinFeaturesCheckBox.IsChecked == true;
            s.ScanWinUpdates = ScanWinUpdatesCheckBox.IsChecked == true;
            s.AdvancedTestCertificates = TestCertificatesCheckBox.IsChecked == true;
            s.MiscCheckForUpdates = CheckUpdatesCheckBox.IsChecked == true;
            s.MiscUserRatings = UserRatingsCheckBox.IsChecked == true;
            s.MiscSendStatistics = SendStatsCheckBox.IsChecked == true;
            s.MiscFirstRun = false;
            s.Save();
            App.ApplyConfiguredTheme();
        }

        private void ShowPage(int index)
        {
            _pageIndex = index;
            PageLanguage.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            PageInterface.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            PageScanning.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

            BackButton.IsEnabled = index > 0;
            OpenSettingsButton.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
            NextButton.Content = index == 2 ? "Finish" : "Next";
        }

        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LanguageComboBox.SelectedItem is CultureInfo ci &&
                !string.Equals(ci.Name, _initialLanguage, StringComparison.OrdinalIgnoreCase))
            {
                ApplyLanguageRestartButton.Visibility = Visibility.Visible;
            }
        }

        private void ApplyLanguageRestart_Click(object sender, RoutedEventArgs e)
        {
            if (LanguageComboBox.SelectedItem is CultureInfo ci)
                Settings.Default.Language = ci.Name;
            Settings.Default.Save();
            EntryPoint.Restart();
        }

        private void PresetSimple_Click(object sender, RoutedEventArgs e)
        {
            UseCheckboxesCheckBox.IsChecked = true;
            UseGroupsCheckBox.IsChecked = false;
            ShowTreeMapCheckBox.IsChecked = false;
        }

        private void PresetAdvanced_Click(object sender, RoutedEventArgs e)
        {
            UseCheckboxesCheckBox.IsChecked = false;
            UseGroupsCheckBox.IsChecked = true;
            ShowTreeMapCheckBox.IsChecked = true;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_pageIndex > 0)
                ShowPage(_pageIndex - 1);
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if (_pageIndex < 2)
                ShowPage(_pageIndex + 1);
            else
                Close();
        }

        private void OpenSettings_Click(object sender, RoutedEventArgs e)
        {
            _openFullSettingsRequested = true;
            Close();
        }
    }
}
