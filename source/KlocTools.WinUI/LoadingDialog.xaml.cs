/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading.Tasks;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.Forms
{
    public sealed partial class LoadingDialog : ContentDialog
    {
        private readonly Action<LoadingDialogInterface> _action;
        private readonly LoadingDialogInterface _controller;
        private readonly TaskCompletionSource _openedTcs = new();

        public static Window DefaultOwner { get; set; }

        public Exception Error { get; private set; }

        internal ProgressBar ProgressBar => MainProgressBar;
        internal ProgressBar SubProgressBar => SubProgressBarControl;
        internal TextBlock StatusLabel => StatusTextBlock;
        internal TextBlock SubStatusLabel => SubStatusTextBlock;

        internal bool SubProgressVisible
        {
            get => SubProgressPanel.Visibility == Visibility.Visible;
            set => SubProgressPanel.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        internal bool IsDialogOpen { get; private set; }

        public LoadingDialog(string title, Action<LoadingDialogInterface> action)
        {
            InitializeComponent();
            Title = title ?? string.Empty;
            StatusTextBlock.Text = title ?? string.Empty;
            CloseButtonText = Buttons.ButtonCancel;

            _action = action ?? throw new ArgumentNullException(nameof(action));
            _controller = new LoadingDialogInterface(this);

            Opened += (_, _) =>
            {
                IsDialogOpen = true;
                _openedTcs.TrySetResult();
            };
            Closed += (_, _) =>
            {
                IsDialogOpen = false;
                _controller.StopTimer();
            };
        }

        public static async Task<Exception> ShowDialogAsync(Window owner, string title, Action<LoadingDialogInterface> action)
        {
            var targetOwner = owner ?? DefaultOwner;
            if (targetOwner?.Content?.XamlRoot == null)
            {
                Exception error = null;
                await Task.Run(() =>
                {
                    try
                    {
                        var dummy = new LoadingDialogInterface(null);
                        action(dummy);
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                });
                return error;
            }

            var dialog = new LoadingDialog(title, action)
            {
                XamlRoot = targetOwner.Content.XamlRoot
            };

            var worker = Task.Run(async () =>
            {
                await dialog._openedTcs.Task;
                try
                {
                    dialog._action(dialog._controller);
                }
                catch (Exception ex)
                {
                    dialog.Error = ex;
                }
                dialog._controller.CloseDialog();
            });

            await dialog.ShowAsync();
            await worker;
            return dialog.Error;
        }

        internal void WaitUntilOpen()
        {
            _openedTcs.Task.GetAwaiter().GetResult();
        }

        private void ContentDialog_CloseButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            _controller.Abort = true;
            args.Cancel = true;
            IsCloseButtonEnabled = false;
            StatusTextBlock.Text = "Cancelling...";
        }

        internal bool IsCloseButtonEnabled
        {
            get => !string.IsNullOrEmpty(CloseButtonText);
            set
            {
                if (!value)
                    CloseButtonText = string.Empty;
            }
        }
    }
}
