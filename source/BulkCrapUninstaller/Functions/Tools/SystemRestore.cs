/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman.Forms;
using Klocman.IO;
using Microsoft.UI.Xaml;

namespace BulkCrapUninstaller.Functions.Tools
{
    internal static class SystemRestore
    {
        private static long _currentRestoreId = long.MinValue;

        public static async Task<bool> BeginSysRestoreAsync(int count, bool displayMessage = true, Window owner = null)
        {
            if (!SysRestore.SysRestoreAvailable()) return false;

            // If a restore is already running, do not start another one
            if (_currentRestoreId != long.MinValue) return true;

            var choice = displayMessage ? await MessageBoxes.SysRestoreBeginQuestionAsync() : MessageBoxes.PressedButton.Yes;
            switch (choice)
            {
                case MessageBoxes.PressedButton.Yes:
                    var error = await LoadingDialog.ShowDialogAsync(owner ?? MessageBoxes.DefaultOwner,
                        Localisable.LoadingDialogTitleCreatingRestorePoint, _ =>
                        {
                            EndSysRestore();

                            var result = SysRestore.StartRestore(MessageBoxes.GetSystemRestoreDescription(count), out _currentRestoreId, 3);
                            if (result < 0)
                                throw new IOException(Localisable.SysRestoreGenericError);
                        });

                    if (error == null)
                        return true;

                    return await MessageBoxes.SysRestoreContinueAfterErrorAsync(error.Message) ==
                           MessageBoxes.PressedButton.Yes;

                default:
                    return false;
            }
        }

        public static void CancelSysRestore()
        {
            try
            {
                if (_currentRestoreId != long.MinValue)
                    SysRestore.CancelRestore(_currentRestoreId);
            }
            catch (Exception ex) { Console.WriteLine(ex); }
            finally { _currentRestoreId = long.MinValue; }
        }

        public static void EndSysRestore()
        {
            try
            {
                if (_currentRestoreId != long.MinValue)
                    SysRestore.EndRestore(_currentRestoreId);
            }
            catch (Exception ex) { Console.WriteLine(ex); }
            finally { _currentRestoreId = long.MinValue; }
        }
    }
}
