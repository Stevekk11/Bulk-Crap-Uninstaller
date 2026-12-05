/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading.Tasks;
using Klocman.Properties;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.Forms
{
    public static class ProcessWaiterDialog
    {
        public static async Task<bool> ShowDialogAsync(Window owner, int[] processIDs, bool processChildren)
        {
            var targetOwner = owner ?? CustomMessageBox.DefaultOwner;
            if (targetOwner?.Content?.XamlRoot == null)
                return true;

            var control = new ProcessWaiterControl
            {
                MinWidth = 440,
                MaxWidth = 560
            };
            control.Initialize(processIDs, processChildren);
            if (!control.ProcessesStillRunning)
                return true;

            var dialog = new ContentDialog
            {
                Title = "Running processes detected",
                Content = control,
                XamlRoot = targetOwner.Content.XamlRoot
            };

            var accepted = false;
            control.AllProcessesClosed += (_, _) =>
            {
                accepted = true;
                control.StopUpdating();
                dialog.Hide();
            };
            control.CancelClicked += (_, _) =>
            {
                accepted = false;
                control.StopUpdating();
                dialog.Hide();
            };

            dialog.Opened += (_, _) => control.StartUpdating();
            dialog.Closed += (_, _) => control.StopUpdating();

            await dialog.ShowAsync().AsTask();
            return accepted;
        }
    }
}
