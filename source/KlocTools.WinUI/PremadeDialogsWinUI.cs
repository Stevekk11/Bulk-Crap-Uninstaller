/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading.Tasks;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Properties;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;

namespace Klocman.WinUI
{
    public static class PremadeDialogsWinUI
    {
        private static Func<Window> _defaultWindowProvider;

        public static void Initialize(Func<Window> defaultWindowProvider)
        {
            _defaultWindowProvider = defaultWindowProvider;
            CustomMessageBox.DefaultOwner = defaultWindowProvider?.Invoke();

            PremadeDialogs.GenericErrorHandler = ex =>
            {
                var win = _defaultWindowProvider?.Invoke();
                if (win?.DispatcherQueue != null)
                    win.DispatcherQueue.SafeInvoke(() => _ = ShowGenericErrorAsync(ex, win));
            };

            PremadeDialogs.GenericErrorMessageHandler = (msg, details) =>
            {
                var win = _defaultWindowProvider?.Invoke();
                if (win?.DispatcherQueue != null)
                    win.DispatcherQueue.SafeInvoke(() => _ = ShowGenericErrorMessageAsync(msg, details, win));
            };
        }

        public static async Task ShowGenericErrorAsync(Exception ex, Window owner = null)
        {
            if (ex == null) return;
            var target = owner ?? _defaultWindowProvider?.Invoke();
            var details = PremadeDialogs.GetExceptionDetailString(ex);

            if (PremadeDialogs.SendErrorAction != null && ex is not PremadeDialogs.NotSendableException)
            {
                var res = await CustomMessageBox.ShowDialogAsync(target,
                    new CmbBasicSettings(
                        Localisation.PremadeDialogs_GenericError_Title,
                        Localisation.PremadeDialogs_GenericErrorExtendedSafe_Heading ?? ex.Message,
                        details,
                        CmbIconKind.Error,
                        Buttons.ButtonSubmit,
                        Buttons.ButtonCopy,
                        Buttons.ButtonClose));

                if (res == CustomMessageBox.PressedButton.Left)
                {
                    PremadeDialogs.SendErrorAction(ex);
                }
                else if (res == CustomMessageBox.PressedButton.Middle)
                {
                    CopyText(details);
                }
            }
            else
            {
                await ShowGenericErrorMessageAsync(ex.Message, details, target);
            }
        }

        public static async Task ShowGenericErrorMessageAsync(string message, string details, Window owner = null)
        {
            var target = owner ?? _defaultWindowProvider?.Invoke();
            var res = await CustomMessageBox.ShowDialogAsync(target,
                new CmbBasicSettings(
                    Localisation.PremadeDialogs_GenericError_Title,
                    message ?? Localisation.PremadeDialogs_GenericError_Heading,
                    details,
                    CmbIconKind.Error,
                    Buttons.ButtonCopy,
                    Buttons.ButtonClose));

            if (res == CustomMessageBox.PressedButton.Middle)
            {
                CopyText(string.IsNullOrEmpty(details) ? message : $"{message}\r\n\r\n{details}");
            }
        }

        public static async Task<bool> KillRunningProcessesQuestionAsync(Window owner = null)
        {
            var target = owner ?? _defaultWindowProvider?.Invoke();
            var res = await CustomMessageBox.ShowDialogAsync(target,
                new CmbBasicSettings(
                    Localisation.PremadeDialogs_KillRunningProcessesQuestion_Title,
                    Localisation.PremadeDialogs_KillRunningProcessesQuestion_Message,
                    Localisation.PremadeDialogs_KillRunningProcessesQuestion_Details,
                    CmbIconKind.Warning,
                    Buttons.ButtonYes,
                    Buttons.ButtonCancel));

            return res == CustomMessageBox.PressedButton.Middle;
        }

        public static void CopyText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                var dp = new DataPackage();
                dp.SetText(text);
                Clipboard.SetContent(dp);
                Clipboard.Flush();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }
    }
}
