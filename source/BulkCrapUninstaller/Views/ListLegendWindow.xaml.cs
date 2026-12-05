/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using BulkCrapUninstaller.Properties;
using Klocman.WinUI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class ListLegendWindow : Window
    {
        public ListLegendWindow()
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(280, 250));
            if (appWin?.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsMaximizable = false;
                presenter.IsMinimizable = false;
                presenter.IsResizable = false;
            }
            this.SetWindowIconFromEntryExe();
            LegendControl.CloseRequested += (_, _) => Close();
            SyncFromSettings();
        }

        public void SyncFromSettings()
        {
            var s = Settings.Default;
            LegendControl.InvalidEnabled = s.AdvancedTestInvalid;
            LegendControl.CertificatesEnabled = s.AdvancedTestCertificates;
            LegendControl.OrphanedEnabled = s.AdvancedDisplayOrphans;
            LegendControl.WinFeatureEnabled = s.FilterShowWinFeatures;
            LegendControl.StoreAppEnabled = s.FilterShowStoreApps;
            LegendControl.UpdateColors();
        }
    }
}
