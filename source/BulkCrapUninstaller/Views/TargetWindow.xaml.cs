/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class TargetWindow : Window
    {
        private TaskCompletionSource<ICollection<DirectoryInfo>> _tcs;

        public TargetWindow()
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(500, 380));
            if (appWin?.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsMaximizable = false;
                presenter.IsMinimizable = false;
            }
            this.SetWindowIconFromEntryExe();
            Targeter.OwnerWindow = this;
            Targeter.DirectoriesSelected += Targeter_DirectoriesSelected;

            if (Content is UIElement root)
            {
                root.KeyDown += Root_KeyDown;
            }

            Closed += (_, _) => _tcs?.TrySetResult(null);
        }

        public static Task<ICollection<DirectoryInfo>> ShowTargetWindowAsync(Window owner)
        {
            var win = new TargetWindow();
            win._tcs = new TaskCompletionSource<ICollection<DirectoryInfo>>();
            if (owner != null)
                win.CenterOnWindow(owner);
            win.Activate();
            return win._tcs.Task;
        }

        private async void Targeter_DirectoriesSelected(object sender, Controls.DirectoriesSelectedEventArgs e)
        {
            if (e.SelectedFiles == null || e.SelectedFiles.Count == 0)
            {
                await CustomMessageBox.ShowDialogAsync(this,
                    new CmbBasicSettings(Localisable.TargetWindow_NoFilesSelected_Title,
                        Localisable.TargetWindow_NoFilesSelected_Message,
                        string.Empty,
                        CmbIconKind.Information,
                        Buttons.ButtonOk));
                return;
            }

            _tcs?.TrySetResult(e.SelectedFiles);
            Close();
        }

        private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Escape)
            {
                _tcs?.TrySetResult(null);
                Close();
                e.Handled = true;
            }
        }
    }
}
