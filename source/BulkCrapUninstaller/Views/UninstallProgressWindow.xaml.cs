/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using Klocman.Extensions;
using Klocman.Forms;
using Klocman.Localising;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstaller.Views
{
    public sealed class UninstallEntryRowViewModel : INotifyPropertyChanged
    {
        public BulkUninstallEntry Entry { get; }

        public UninstallEntryRowViewModel(BulkUninstallEntry entry)
        {
            Entry = entry;
        }

        public string DisplayName => Entry.UninstallerEntry.DisplayName;
        public string QuietText => Entry.IsSilentPossible.ToYesNo();
        public string StatusText => Entry.CurrentStatus.GetLocalisedName();
        public string ErrorText => Entry.CurrentError?.Message ?? string.Empty;

        public event PropertyChangedEventHandler PropertyChanged;

        public void Refresh()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(QuietText)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ErrorText)));
        }
    }

    public sealed partial class UninstallProgressWindow : Window
    {
        private readonly BulkUninstallTask _task;
        private readonly Func<IEnumerable<ApplicationUninstallerEntry>, Task<bool>> _uninstallManuallyAction;
        private readonly TaskCompletionSource _closeTcs = new();
        private readonly List<UninstallEntryRowViewModel> _rows;
        private DispatcherTimer _countdownTimer;
        private bool _paused;
        private int _sleepSecondsRemaining = -1;

        private enum FinishAction
        {
            DoNothing,
            CloseWindow,
            Sleep,
            Hibernate,
            Shutdown,
            Reboot
        }

        public UninstallProgressWindow(
            BulkUninstallTask task,
            Func<IEnumerable<ApplicationUninstallerEntry>, Task<bool>> uninstallManuallyAction)
        {
            InitializeComponent();
            _task = task ?? throw new ArgumentNullException(nameof(task));
            _uninstallManuallyAction = uninstallManuallyAction;

            var appWin = this.GetAppWindow();
            if (appWin != null)
            {
                const int width = 560;
                const int height = 470;
                appWin.Resize(new Windows.Graphics.SizeInt32(width, height));

                var area = DisplayArea.Primary?.WorkArea ?? new Windows.Graphics.RectInt32(0, 0, 1280, 720);
                appWin.Move(new Windows.Graphics.PointInt32(Math.Max(0, area.X + area.Width - width - 16), area.Y + 16));
            }
            this.SetWindowIconFromEntryExe();

            _rows = _task.AllUninstallersList.Select(x => new UninstallEntryRowViewModel(x)).ToList();
            EntriesListView.ItemsSource = _rows;

            OneLoudLimitCheckBox.IsChecked = _task.OneLoudLimit;
            PreventSleepCheckBox.IsChecked = Settings.Default.UninstallPreventShutdown;

            FinishActionComboBox.ItemsSource = new[]
            {
                FinishAction.DoNothing,
                FinishAction.CloseWindow,
                FinishAction.Sleep,
                FinishAction.Hibernate,
                FinishAction.Shutdown,
                FinishAction.Reboot
            };
            FinishActionComboBox.SelectedIndex = 0;

            _task.OnStatusChanged += Task_OnStatusChanged;
            Closed += UninstallProgressWindow_Closed;

            UpdatePreventSleep();
            UpdateStatusDisplay();

            _task.Start();
        }

        public static Task ShowUninstallDialogAsync(
            BulkUninstallTask status,
            Func<IEnumerable<ApplicationUninstallerEntry>, Task<bool>> uninstallManuallyAction)
        {
            var win = new UninstallProgressWindow(status, uninstallManuallyAction);
            win.Activate();
            return win._closeTcs.Task;
        }

        private void Task_OnStatusChanged(object sender, EventArgs e)
        {
            DispatcherQueue.SafeInvoke(UpdateStatusDisplay);
        }

        private void UpdateStatusDisplay()
        {
            foreach (var row in _rows)
                row.Refresh();

            var total = _rows.Count;
            var finished = _rows.Count(x => x.Entry.Finished);
            TaskProgressBar.Maximum = Math.Max(1, total);
            TaskProgressBar.Value = finished;

            if (_task.Finished)
            {
                PauseButton.IsEnabled = false;
                SkipButton.IsEnabled = false;
                StopAbortButton.Content = "Close";

                SleepControls.AllowSleepOrShutdown(this.GetWindowHandle());

                var failedCount = _rows.Count(x => x.Entry.CurrentError != null);
                Title = failedCount == 0
                    ? Localisable.UninstallProgressWindow_TaskDone
                    : $"{Localisable.UninstallProgressWindow_TaskDone} ({failedCount} failed)";
                StatusTextBlock.Text = _task.Aborted
                    ? "Uninstall task aborted."
                    : Localisable.UninstallProgressWindow_TaskDoneNextStep;

                HandleCompletionAction();
            }
            else
            {
                var running = _rows.FirstOrDefault(x => x.Entry.IsRunning);
                Title = running != null
                    ? $"{Localisable.UninstallProgressWindow_Uninstalling} {running.DisplayName}"
                    : Localisable.UninstallProgressWindow_Uninstalling;
                StatusTextBlock.Text = running != null
                    ? $"{finished}/{total} completed - {running.DisplayName} ({running.StatusText})"
                    : $"{finished}/{total} completed";
            }
        }

        private void HandleCompletionAction()
        {
            var action = FinishActionComboBox.SelectedItem is FinishAction fa ? fa : FinishAction.DoNothing;
            if (action == FinishAction.DoNothing) return;
            if (action == FinishAction.CloseWindow)
            {
                Close();
                return;
            }

            if (_countdownTimer != null) return;
            _sleepSecondsRemaining = 15;
            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _countdownTimer.Tick += (_, _) =>
            {
                _sleepSecondsRemaining--;
                if (_sleepSecondsRemaining <= 0)
                {
                    _countdownTimer.Stop();
                    ExecutePowerAction(action);
                    Close();
                }
                else
                {
                    StatusTextBlock.Text = string.Format(
                        Localisable.UninstallProgressWindow_StatusPuttingToSleepInSeconds,
                        _sleepSecondsRemaining);
                }
            };
            _countdownTimer.Start();
        }

        private static void ExecutePowerAction(FinishAction action)
        {
            switch (action)
            {
                case FinishAction.Sleep:
                    SleepControls.PutToSleep();
                    break;
                case FinishAction.Hibernate:
                    Process.Start(new ProcessStartInfo("shutdown", "/h") { CreateNoWindow = true, UseShellExecute = false });
                    break;
                case FinishAction.Shutdown:
                    Process.Start(new ProcessStartInfo("shutdown", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false });
                    break;
                case FinishAction.Reboot:
                    Process.Start(new ProcessStartInfo("shutdown", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false });
                    break;
            }
        }

        private void UpdatePreventSleep()
        {
            var hwnd = this.GetWindowHandle();
            if (PreventSleepCheckBox.IsChecked == true && !_task.Finished)
                SleepControls.PreventSleepOrShutdown(hwnd, "Bulk Crap Uninstaller is running an uninstallation task.");
            else
                SleepControls.AllowSleepOrShutdown(hwnd);
        }

        private void OneLoudLimit_Changed(object sender, RoutedEventArgs e)
        {
            _task.OneLoudLimit = OneLoudLimitCheckBox.IsChecked == true;
        }

        private void PreventSleep_Changed(object sender, RoutedEventArgs e)
        {
            Settings.Default.UninstallPreventShutdown = PreventSleepCheckBox.IsChecked == true;
            UpdatePreventSleep();
        }

        private void FinishActionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_countdownTimer != null)
            {
                _countdownTimer.Stop();
                _countdownTimer = null;
                UpdateStatusDisplay();
            }
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            _paused = !_paused;
            foreach (var row in _rows)
            {
                if (_paused) row.Entry.Pause();
                else row.Entry.Resume();
            }
            PauseButton.Content = _paused ? "Resume" : "Pause";
        }

        private async void SkipSelected_Click(object sender, RoutedEventArgs e)
        {
            var selected = (EntriesListView.SelectedItem as UninstallEntryRowViewModel)?.Entry
                           ?? _rows.FirstOrDefault(x => !x.Entry.Finished)?.Entry;
            if (selected == null || selected.Finished) return;

            if (selected.IsRunning)
            {
                var res = await MessageBoxes.TaskSkipCurrentKillTaskQuestionAsync(this);
                if (res == CustomMessageBox.PressedButton.Right)
                    return;
                selected.SkipWaiting(res == CustomMessageBox.PressedButton.Left);
            }
            else
            {
                selected.SkipWaiting(false);
            }
        }

        private void ForceFinishSelected_Click(object sender, RoutedEventArgs e)
        {
            if (EntriesListView.SelectedItem is UninstallEntryRowViewModel vm && !vm.Entry.Finished)
                vm.Entry.ForceFinished();
        }

        private async void ManualSelected_Click(object sender, RoutedEventArgs e)
        {
            if (EntriesListView.SelectedItem is not UninstallEntryRowViewModel vm) return;
            if (_uninstallManuallyAction != null)
            {
                await _uninstallManuallyAction(new[] { vm.Entry.UninstallerEntry });
            }
        }

        private async void AbortOrClose_Click(object sender, RoutedEventArgs e)
        {
            if (_task.Finished)
            {
                Close();
                return;
            }

            if (await MessageBoxes.TaskStopConfirmationAsync(this) == MessageBoxes.PressedButton.Yes)
            {
                _task.Aborted = true;
                foreach (var entry in _rows)
                {
                    if (!entry.Entry.Finished)
                        entry.Entry.SkipWaiting(false);
                }
            }
        }

        private async void UninstallProgressWindow_Closed(object sender, WindowEventArgs args)
        {
            if (!_task.Finished)
            {
                args.Handled = true;
                if (await MessageBoxes.TaskStopConfirmationAsync(this) == MessageBoxes.PressedButton.Yes)
                {
                    _task.Aborted = true;
                    foreach (var entry in _rows)
                    {
                        if (!entry.Entry.Finished)
                            entry.Entry.SkipWaiting(false);
                    }
                    _countdownTimer?.Stop();
                    SleepControls.AllowSleepOrShutdown(this.GetWindowHandle());
                    _task.OnStatusChanged -= Task_OnStatusChanged;
                    _closeTcs.TrySetResult();
                    Close();
                }
                return;
            }

            _countdownTimer?.Stop();
            SleepControls.AllowSleepOrShutdown(this.GetWindowHandle());
            _task.OnStatusChanged -= Task_OnStatusChanged;
            _closeTcs.TrySetResult();
        }
    }
}
