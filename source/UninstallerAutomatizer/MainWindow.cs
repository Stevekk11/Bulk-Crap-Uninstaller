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
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace UninstallerAutomatizer
{
    public sealed class MainWindow : Window
    {
        private readonly UninstallHandler _handler;
        private readonly DateTime _timeSinceStart;
        private readonly DispatcherQueueTimer _closeTimer;
        private readonly TextBox StatusTextBox;
        private readonly CheckBox ShowWindowCheckBox;
        private readonly Button PauseButton;
        private readonly Button ResumeButton;
        private readonly Button AbortButton;
        private bool _started;

        public MainWindow()
        {
            _handler = new UninstallHandler();
            Title = "Uninstaller Automatizer";

            var root = new Grid
            {
                RowSpacing = 8,
                Padding = new Thickness(12)
            };
            if (Application.Current.Resources.TryGetValue("ApplicationPageBackgroundThemeBrush", out var bg) && bg is Brush bgBrush)
                root.Background = bgBrush;

            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StatusTextBox = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap
            };
            ScrollViewer.SetVerticalScrollBarVisibility(StatusTextBox, ScrollBarVisibility.Auto);
            Grid.SetRow(StatusTextBox, 0);
            root.Children.Add(StatusTextBox);

            var footer = new Grid { ColumnSpacing = 8 };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetRow(footer, 1);

            ShowWindowCheckBox = new CheckBox
            {
                Content = "Show automated window",
                IsChecked = false
            };
            ShowWindowCheckBox.Checked += ShowWindowCheckBox_Changed;
            ShowWindowCheckBox.Unchecked += ShowWindowCheckBox_Changed;
            Grid.SetColumn(ShowWindowCheckBox, 0);
            footer.Children.Add(ShowWindowCheckBox);

            PauseButton = new Button { Content = "Pause" };
            PauseButton.Click += PauseButton_Click;
            Grid.SetColumn(PauseButton, 1);
            footer.Children.Add(PauseButton);

            ResumeButton = new Button { Content = "Resume", Visibility = Visibility.Collapsed };
            ResumeButton.Click += ResumeButton_Click;
            Grid.SetColumn(ResumeButton, 1);
            footer.Children.Add(ResumeButton);

            AbortButton = new Button { Content = "Abort" };
            AbortButton.Click += AbortButton_Click;
            Grid.SetColumn(AbortButton, 2);
            footer.Children.Add(AbortButton);

            root.Children.Add(footer);
            Content = root;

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
