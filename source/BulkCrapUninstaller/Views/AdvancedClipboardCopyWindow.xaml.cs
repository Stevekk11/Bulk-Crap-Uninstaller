/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman.Forms.Tools;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UninstallTools;
using Windows.ApplicationModel.DataTransfer;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class AdvancedClipboardCopyWindow : ContentDialog
    {
        private static string _lastPattern;

        public AdvancedClipboardCopyWindow(IEnumerable<ApplicationUninstallerEntry> targets)
        {
            InitializeComponent();
            CloseButtonText = Buttons.ButtonClose;
            if (!string.IsNullOrEmpty(_lastPattern))
                CopyControl.PatternText = _lastPattern;
            CopyControl.Targets = targets;
        }

        public static async Task ShowCopyDialogAsync(Window owner, IEnumerable<ApplicationUninstallerEntry> targets)
        {
            if (owner?.Content?.XamlRoot == null) return;
            var dialog = new AdvancedClipboardCopyWindow(targets)
            {
                XamlRoot = owner.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            _lastPattern = CopyControl.PatternText;

            var dp = new DataPackage();
            dp.SetText(CopyControl.Result ?? string.Empty);
            Clipboard.SetContent(dp);
        }
    }
}
