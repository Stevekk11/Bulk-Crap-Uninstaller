/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using BulkCrapUninstaller.Properties;
using Klocman.Binding.Settings;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed partial class PropertiesSidebar : UserControl
    {
        private readonly SettingBinder<Settings> _settings = Settings.Default.SettingBinder;

        public PropertiesSidebar()
        {
            InitializeComponent();

            _settings.BindControl(CheckBoxViewCheckboxes, x => x.UninstallerListUseCheckboxes, this);
            _settings.BindControl(CheckBoxViewGroups, x => x.UninstallerListUseGroups, this);

            _settings.BindControl(CheckBoxHideMicrosoft, x => x.FilterHideMicrosoft, this);
            _settings.BindControl(CheckBoxShowUpdates, x => x.FilterShowUpdates, this);
            _settings.BindControl(CheckBoxShowSysComp, x => x.FilterShowSystemComponents, this);
            _settings.BindControl(CheckBoxShowProtected, x => x.FilterShowProtected, this);
            _settings.BindControl(CheckBoxShowStoreApps, x => x.FilterShowStoreApps, this);
            _settings.BindControl(CheckBoxShowWinFeatures, x => x.FilterShowWinFeatures, this);
            _settings.BindControl(CheckBoxShowTweaks, x => x.FilterShowTweaks, this);

            _settings.BindControl(CheckBoxTestInvalid, x => x.AdvancedTestInvalid, this);
            _settings.BindControl(CheckBoxTestCerts, x => x.AdvancedTestCertificates, this);
            _settings.BindControl(CheckBoxDisplayOrphans, x => x.AdvancedDisplayOrphans, this);
            _settings.BindControl(CheckBoxHighlightSpecial, x => x.AdvancedHighlightSpecial, this);

            _settings.SendUpdates(this);
            Unloaded += (_, _) => _settings.RemoveHandlers(this);
        }

        public bool SysCompEnabled
        {
            get => CheckBoxShowSysComp.IsEnabled;
            set { CheckBoxShowSysComp.IsEnabled = value; CheckBoxShowSysComp.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool ProtectedEnabled
        {
            get => CheckBoxShowProtected.IsEnabled;
            set { CheckBoxShowProtected.IsEnabled = value; CheckBoxShowProtected.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool UpdatesEnabled
        {
            get => CheckBoxShowUpdates.IsEnabled;
            set { CheckBoxShowUpdates.IsEnabled = value; CheckBoxShowUpdates.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool OrphansEnabled
        {
            get => CheckBoxDisplayOrphans.IsEnabled;
            set { CheckBoxDisplayOrphans.IsEnabled = value; CheckBoxDisplayOrphans.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool StoreAppsEnabled
        {
            get => CheckBoxShowStoreApps.IsEnabled;
            set { CheckBoxShowStoreApps.IsEnabled = value; CheckBoxShowStoreApps.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool InvalidEnabled
        {
            get => CheckBoxTestInvalid.IsEnabled;
            set { CheckBoxTestInvalid.IsEnabled = value; CheckBoxTestInvalid.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool WinFeaturesEnabled
        {
            get => CheckBoxShowWinFeatures.IsEnabled;
            set { CheckBoxShowWinFeatures.IsEnabled = value; CheckBoxShowWinFeatures.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }

        public bool ShowTweaksEnabled
        {
            get => CheckBoxShowTweaks.IsEnabled;
            set { CheckBoxShowTweaks.IsEnabled = value; CheckBoxShowTweaks.Visibility = value ? Visibility.Visible : Visibility.Collapsed; }
        }
    }
}
