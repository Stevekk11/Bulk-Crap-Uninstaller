/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading;
using Klocman.WinUI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.Forms
{
    public sealed class LoadingDialogInterface
    {
        private readonly DispatcherQueueTimer _updateTimer;
        private readonly DispatcherQueue _dispatcher;

        private Action _lastProgressUpdate;
        private Action _lastSubProgressUpdate;

        internal LoadingDialogInterface(LoadingDialog dialog)
        {
            Dialog = dialog;
            _dispatcher = dialog?.DispatcherQueue;
            if (_dispatcher != null)
            {
                _updateTimer = _dispatcher.CreateTimer();
                _updateTimer.Interval = TimeSpan.FromMilliseconds(35);
                _updateTimer.IsRepeating = true;
                _updateTimer.Tick += (_, _) => FlushUpdates();
                _updateTimer.Start();
            }
        }

        private void FlushUpdates()
        {
            var p = Interlocked.Exchange(ref _lastProgressUpdate, null);
            p?.Invoke();
            p = Interlocked.Exchange(ref _lastSubProgressUpdate, null);
            p?.Invoke();
        }

        internal void StopTimer()
        {
            _dispatcher?.SafeInvoke(() => _updateTimer?.Stop());
        }

        public bool Abort { get; internal set; }

        private LoadingDialog Dialog { get; }

        public void CloseDialog()
        {
            if (Dialog == null) return;
            _dispatcher?.SafeInvoke(() =>
            {
                _updateTimer?.Stop();
                if (Dialog.IsDialogOpen)
                    Dialog.Hide();
            });
        }

        public void SetMaximum(int value)
        {
            if (Dialog != null)
                SetMaximumInt(value, Dialog.ProgressBar);
        }

        private void SetMaximumInt(int value, ProgressBar targetBar)
        {
            _dispatcher?.SafeInvoke(() =>
            {
                if ((int)targetBar.Maximum == value) return;
                if (value < targetBar.Minimum)
                    targetBar.IsIndeterminate = true;
                else
                {
                    try { targetBar.Maximum = value; }
                    catch { targetBar.IsIndeterminate = true; }
                }
            });
        }

        public void SetMinimum(int value)
        {
            if (Dialog != null)
                SetMinimumInt(value, Dialog.ProgressBar);
        }

        private void SetMinimumInt(int value, ProgressBar targetBar)
        {
            _dispatcher?.SafeInvoke(() =>
            {
                try { targetBar.Minimum = value; }
                catch { targetBar.IsIndeterminate = true; }
            });
        }

        public void SetProgress(int value, string description = null, bool forceNoAnimation = false)
        {
            if (Dialog == null) return;
            _lastProgressUpdate = () => SetProgressInt(value, description, Dialog.ProgressBar, Dialog.StatusLabel);
        }

        private static void SetProgressInt(int value, string description, ProgressBar targetBar, TextBlock targetLabel)
        {
            if (description != null && targetLabel.Text != description)
                targetLabel.Text = description;

            try
            {
                var min = targetBar.Minimum;
                var max = targetBar.Maximum;
                if (min >= max || min > value || value > max)
                {
                    targetBar.IsIndeterminate = true;
                }
                else
                {
                    targetBar.IsIndeterminate = false;
                    targetBar.Value = Math.Clamp(value, min, max);
                }
            }
            catch
            {
                targetBar.IsIndeterminate = true;
            }
        }

        public void SetSubMaximum(int value)
        {
            if (Dialog != null)
                SetMaximumInt(value, Dialog.SubProgressBar);
        }

        public void SetSubMinimum(int value)
        {
            if (Dialog != null)
                SetMinimumInt(value, Dialog.SubProgressBar);
        }

        public void SetSubProgress(int value, string description, bool forceNoAnimation = false)
        {
            if (Dialog == null) return;
            _lastSubProgressUpdate = () => SetProgressInt(value, description, Dialog.SubProgressBar, Dialog.SubStatusLabel);
        }

        public void SetSubProgressVisible(bool visible)
        {
            if (Dialog == null) return;
            _dispatcher?.SafeInvoke(() => Dialog.SubProgressVisible = visible);
        }

        public void SetTitle(string newTitle)
        {
            if (Dialog == null) return;
            _dispatcher?.SafeInvoke(() => Dialog.Title = newTitle ?? string.Empty);
        }

        internal void WaitTillDialogIsReady()
        {
            Dialog?.WaitUntilOpen();
        }
    }
}
