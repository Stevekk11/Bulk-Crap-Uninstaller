/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.Views;
using Klocman;
using Klocman.Binding.Settings;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Windows.Graphics;

namespace BulkCrapUninstaller.Functions.Tools
{
    internal sealed class SettingTools
    {
        private readonly MainWindow _mainWindow;
        private bool _resetSettings;

        public SettingTools(SettingBinder<Settings> settingSet, MainWindow mainWindow)
        {
            Selected = settingSet;
            _mainWindow = mainWindow;
        }

        public SettingBinder<Settings> Selected { get; }

        public void LoadSettings()
        {
#if DEBUG
            Selected.Settings.Debug = true;
#endif
            if (Selected.Settings.MiscFirstRun) return;

            var appWindow = _mainWindow.GetAppWindow();
            if (appWindow != null &&
                Selected.Settings.WindowSize.Width >= 600 &&
                Selected.Settings.WindowSize.Height >= 400 &&
                !Selected.Settings.WindowPosition.IsEmpty)
            {
                var pos = Selected.Settings.WindowPosition;
                var size = Selected.Settings.WindowSize;
                if (WinUIWindowExtensions.IsRectVisibleOnAnyDisplay(pos.X, pos.Y, size.Width, size.Height))
                {
                    appWindow.MoveAndResize(new RectInt32(pos.X, pos.Y, size.Width, size.Height));
                    if (Selected.Settings.WindowState != AppWindowStateMode.Minimized)
                        _mainWindow.SetPresenterState(Selected.Settings.WindowState);
                }
            }

            var colState = ListViewColumnState.FromJson(Selected.Settings.UninstallerListViewState);
            if (colState != null)
                _mainWindow.UninstallerList.RestoreColumnState(colState);
        }

        public void LoadSorting()
        {
            try
            {
                _mainWindow.UninstallerList.Sort(
                    Selected.Settings.UninstallerListSortColumn,
                    Selected.Settings.UninstallerListSortOrder);
            }
            catch
            {
            }
        }

        public async Task ResetSettingsDialogAsync()
        {
            if (await MessageBoxes.ResetSettingsConfirmationAsync() == MessageBoxes.PressedButton.Yes)
            {
                _resetSettings = true;
                EntryPoint.Restart();
            }
        }

        public void SaveSettings()
        {
            if (_resetSettings)
            {
                try
                {
                    File.Delete(Program.ConfigFileFullname);
                }
                catch (Exception ex)
                {
                    PremadeDialogs.GenericError(new IOException(Localisable.Error_SaveSettingsFailed, ex));
                }
            }
            else
            {
                var state = _mainWindow.GetPresenterState();
                Selected.Settings.WindowState = state;
                if (state == AppWindowStateMode.Normal)
                {
                    var appWindow = _mainWindow.GetAppWindow();
                    if (appWindow != null)
                    {
                        Selected.Settings.WindowSize = new System.Drawing.Size(appWindow.Size.Width, appWindow.Size.Height);
                        Selected.Settings.WindowPosition = new System.Drawing.Point(appWindow.Position.X, appWindow.Position.Y);
                    }
                }

                Selected.Settings.UninstallerListViewState =
                    _mainWindow.UninstallerList.SaveColumnState().ToJson();

                Selected.Settings.UninstallerListSortOrder = _mainWindow.UninstallerList.PrimarySortOrder;
                Selected.Settings.UninstallerListSortColumn = (int)_mainWindow.UninstallerList.PrimarySortColumn;
                Selected.Settings.MiscVersion = Program.AssemblyVersion.ToString();

                try
                {
                    Selected.Settings.Save();
                }
                catch (Exception ex)
                {
                    PremadeDialogs.GenericError(new IOException(Localisable.Error_SaveSettingsFailed, ex));
                }
            }
        }
    }
}
