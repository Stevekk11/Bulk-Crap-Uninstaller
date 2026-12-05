/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.ComponentModel;
using System.Diagnostics;
using Klocman;
using Klocman.WinUI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace UninstallerAutomatizer
{
    public sealed partial class MainWindow : Window
    {
        private readonly UninstallHandler _handler;
        private readonly DateTime _timeSinceStart;
        private readonly DispatcherQueueTimer _closeTimer;
        private bool _started;

        public MainWindow()
        {
            _handler = new UninstallHandler();
            InitializeComponent();

            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(480, 260));
            this.SetWindowIconFromEntryExe();
            this.PositionTopRightOfWorkArea(10, 10);

            _timeSinceStart = Process.GetCurrentProcess().StartTime.ToUniversalTime();

            _closeTimer = DispatcherQueue.CreateTimer();
            _closeTimer.IsRepeating = false;
            _closeTimer.Tick += (_, _) => Close();

            Activated += MainWindow_Activated;
        }

        private void MainWindow_Activated(object sender, WindowActivatedEventArgs args)
        {
            if (_started) return;
            _started = true;

            _handler.StatusUpdate += HandlerOnStatusUpdate;
            _handler.Start();

            if (_handler.IsDaemon)
                this.SetPresenterState(AppWindowStateMode.Minimized);
        }

        private void HandlerOnStatusUpdate(object sender, UninstallHandlerUpdateArgs e)
        {
            DispatcherQueue.SafeInvoke(() => AddLogEntry(e.Message, e.UpdateKind));
        }

        private void AddLogEntry(string message, UninstallHandlerUpdateKind updateKind)
        {
            if (!string.IsNullOrEmpty(message))
            {
                var timeSinceStart = DateTime.UtcNow - _timeSinceStart;
                var fullMessage = $"[{Math.Round(timeSinceStart.TotalSeconds)}s] {message}";

                if (!string.IsNullOrEmpty(StatusTextBox.Text))
                    StatusTextBox.Text += "\r\n";
                StatusTextBox.Text += fullMessage;

                Console.WriteLine(fullMessage);
            }

            switch (updateKind)
            {
                case UninstallHandlerUpdateKind.Normal:
                    break;
                case UninstallHandlerUpdateKind.Failed:
                    CloseAfterDelay(3000);
                    break;
                case UninstallHandlerUpdateKind.Succeeded:
                    CloseAfterDelay(1000);
                    break;
                default:
                    throw new InvalidEnumArgumentException();
            }
        }

        private void CloseAfterDelay(int intervalMs)
        {
            AbortButton.IsEnabled = false;
            _closeTimer.Interval = TimeSpan.FromMilliseconds(intervalMs);
            _closeTimer.Start();
        }

        public bool IsRunning
        {
            get => PauseButton.Visibility == Visibility.Visible;
            set
            {
                if (value) _handler.Resume();
                else _handler.Pause();

                PauseButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                ResumeButton.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e) => IsRunning = false;
        private void ResumeButton_Click(object sender, RoutedEventArgs e) => IsRunning = true;

        private void AbortButton_Click(object sender, RoutedEventArgs e)
        {
            _handler.Abort();
            PauseButton.IsEnabled = false;
            ResumeButton.IsEnabled = false;
            AbortButton.IsEnabled = false;
        }

        private void ShowWindowCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            AutomatedUninstallManager.HideAutomatizedWindows = ShowWindowCheckBox.IsChecked != true;
        }
    }
}
