/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.Views;
using Klocman.Forms;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using NBug.Core.UI;
using UninstallTools.Dialogs;

namespace BulkCrapUninstaller
{
    public partial class App : Application
    {
        private readonly bool _launchStartupManager;
        private Window _rootWindow;

        public static Window CurrentMainWindow => (Current as App)?._rootWindow;

        public App() : this(false)
        {
        }

        public App(bool launchStartupManager)
        {
            _launchStartupManager = launchStartupManager;
            InitializeComponent();
            ApplyConfiguredTheme();
            UnhandledException += App_UnhandledException;
        }

        public static void ApplyConfiguredTheme()
        {
            try
            {
                var theme = Settings.Default.WindowUseSystemTheme ? ElementTheme.Default : ElementTheme.Light;
                if (CurrentMainWindow?.Content is FrameworkElement root)
                {
                    root.RequestedTheme = theme;
                }
            }
            catch
            {
                // Ignore if window content is not yet initialized
            }
        }

        private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            try
            {
                var crashLog = System.IO.Path.Combine(Program.AssemblyLocation.FullName, "BCUninstaller_crash.log");
                System.IO.File.WriteAllText(crashLog, e.Exception?.ToString() ?? e.Message ?? "Unknown WinUI exception");
                Console.Error.WriteLine(e.Exception?.ToString());
            }
            catch
            {
                // Best effort logging
            }

            var flow = NBug.Handler.ReportUnhandledUiException(e.Exception);
            if (flow == ExecutionFlow.ContinueExecution)
            {
                e.Handled = true;
            }
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            PremadeDialogsWinUI.Initialize(() => _rootWindow);
            CustomMessageBox.DefaultOwner = _rootWindow;
            LoadingDialog.DefaultOwner = _rootWindow;
            MessageBoxes.DefaultOwner = _rootWindow;

            if (_launchStartupManager)
            {
                var smWindow = StartupManagerWindow.CreateStandaloneWindow();
                _rootWindow = smWindow;
            }
            else
            {
                var mainWindow = new MainWindow();
                _rootWindow = mainWindow;
            }

            PremadeDialogsWinUI.Initialize(() => _rootWindow);
            CustomMessageBox.DefaultOwner = _rootWindow;
            LoadingDialog.DefaultOwner = _rootWindow;
            MessageBoxes.DefaultOwner = _rootWindow;

            ApplyConfiguredTheme();
            _rootWindow.Activate();
        }
    }
}
