// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UISelector.cs" company="NBug Project">
//   Copyright (c) 2011 - 2013 Teoman Soygul. Licensed under MIT license.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

using System;
using NBug.Core.Reporting.Info;
using NBug.Core.UI.Console;
using NBug.Core.UI.Custom;
using NBug.Core.Util;
using NBug.Core.Util.Exceptions;
using NBug.Core.Util.Serialization;
using NBug.Enums;

namespace NBug.Core.UI
{
    /// <summary>
    ///     Initializes a new instance of the UISelector class which displays the user an appropriate user interface in the
    ///     event of unhandled exceptions.
    /// </summary>
    internal static class UISelector
    {
        internal static UIDialogResult DisplayBugReportUI(ExceptionThread exceptionThread,
            SerializableException serializableException, Report report)
        {
            if (exceptionThread == ExceptionThread.Task)
            {
                // Do not interfere with the default behaviour for continuation on background thread exceptions. Just log and send'em (no UI...)
                return new UIDialogResult(ExecutionFlow.ContinueExecution, SendReport.Send);
            }
            if (Settings.UIMode == UIMode.Auto)
            {
                if (exceptionThread == ExceptionThread.Main)
                {
                    switch (DiscoverUI())
                    {
                        case UIProvider.Console:
                            return ConsoleUI.ShowDialog(UIMode.Minimal, serializableException, report);

                        case UIProvider.Custom:
                            return CustomUI.ShowDialog(UIMode.Minimal, serializableException, report);

                        default:
                            return ConsoleUI.ShowDialog(UIMode.Minimal, serializableException, report);
                    }
                }
                throw new NBugRuntimeException(string.Format("Parameter supplied for '{0}' is not valid.",
                    typeof (ExceptionThread).Name));
            }
            if (Settings.UIMode == UIMode.None)
            {
                // Do not display an UI for UIMode.None
                if (Settings.ExitApplicationImmediately)
                {
                    return new UIDialogResult(ExecutionFlow.BreakExecution, SendReport.Send);
                }
                return new UIDialogResult(ExecutionFlow.ContinueExecution, SendReport.Send);
            }
            if (Settings.UIProvider == UIProvider.Console)
            {
                return ConsoleUI.ShowDialog(Settings.UIMode, serializableException, report);
            }
            if (Settings.UIProvider == UIProvider.Custom)
            {
                return CustomUI.ShowDialog(Settings.UIMode, serializableException, report);
            }
            if (Settings.UIProvider == UIProvider.Auto)
            {
                switch (DiscoverUI())
                {
                    case UIProvider.Console:
                        return ConsoleUI.ShowDialog(Settings.UIMode, serializableException, report);

                    case UIProvider.Custom:
                        return CustomUI.ShowDialog(UIMode.Minimal, serializableException, report);

                    default:
                        return ConsoleUI.ShowDialog(Settings.UIMode, serializableException, report);
                }
            }
            throw NBugConfigurationException.Create(() => Settings.UIProvider,
                "Parameter supplied for settings property is invalid.");
        }

        internal static void DisplayFeedbackUI()
        {
        }

        private static UIProvider DiscoverUI()
        {
            if (Settings.CustomUIHandle != null)
                return UIProvider.Custom;

            return UIProvider.Console;
        }
    }
}