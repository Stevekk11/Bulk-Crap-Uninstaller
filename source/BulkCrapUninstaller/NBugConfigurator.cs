/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Klocman.Tools;
using NBug;
using NBug.Core.Reporting.Info;
using NBug.Core.Submission;
using NBug.Core.UI;
using NBug.Core.Util;
using NBug.Core.Util.Serialization;
using NBug.Enums;
using Settings = NBug.Settings;

namespace BulkCrapUninstaller
{
    /// <summary>
    ///     Can not be contained inside of a static class as it needs to be serialized
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1051:Do not declare visible instance fields", Justification = "Used during serialization")]
    public class BugReportExtraInfo
    {
        public bool Is64Bit = ProcessTools.Is64BitProcess;
        public string Locale = CultureInfo.InstalledUICulture.ToString();
        public string SystemVersion = Environment.OSVersion.VersionString;

        internal BugReportExtraInfo()
        {
        }
    }

    public static class NBugConfigurator
    {
        public static void SetupNBug()
        {
            Settings.UIMode = UIMode.Full;
            Settings.UIProvider = UIProvider.Custom;
            Settings.SleepBeforeSend = 3;
            Settings.MaxQueuedReports = 4;
            Settings.StopReportingAfter = 10;
            Settings.MiniDumpType = MiniDumpType.None;
            Settings.WriteLogToDisk = false;
            Settings.ExitApplicationImmediately = true;
            Settings.HandleProcessCorruptedStateExceptions = false;

            Settings.ReleaseMode = true;

            Settings.CustomUIEvent += OnCustomUIEvent;
            Settings.Destinations.Add(new NBugDatabaseSenderWrapper());

            AppDomain.CurrentDomain.UnhandledException += Handler.UnhandledException;
        }

        private static void OnCustomUIEvent(object sender, NBug.Events.CustomUIEventArgs e)
        {
            var stack = e.Exception?.StackTrace ?? string.Empty;
            var inner = e.Exception?.InnerException != null
                ? $"\nInner: {e.Exception.InnerException.Type}: {e.Exception.InnerException.Message}\n{e.Exception.InnerException.StackTrace}"
                : string.Empty;
            var fullDetails = $"{e.Exception?.Type}: {e.Exception?.Message}\nTargetSite: {e.Exception?.TargetSite}\n{stack}{inner}";

            try
            {
                var crashLog = Path.Combine(Program.AssemblyLocation.FullName, "BCUninstaller_crash.log");
                File.WriteAllText(crashLog, fullDetails);
                Console.Error.WriteLine(fullDetails);
            }
            catch
            {
                // Best effort crash log write
            }

            var shortStack = stack.Length > 900 ? stack[..900] + "..." : stack;
            var message = $"Bulk Crap Uninstaller encountered an unexpected error and needs to close.\n\n" +
                          $"{e.Exception?.Type}: {e.Exception?.Message}\n\n" +
                          $"{shortStack}\n\n" +
                          $"Do you want to submit an anonymous crash report to help fix this issue?";

            // Native Win32 MessageBoxW works safely even if the WinUI XAML dispatcher is faulted.
            const uint MB_YESNO = 0x00000004;
            const uint MB_ICONERROR = 0x00000010;
            const uint MB_TOPMOST = 0x00040000;
            const int IDYES = 6;

            var res = NativeMethods.MessageBoxW(IntPtr.Zero, message, "BCUninstaller - Crash Report", MB_YESNO | MB_ICONERROR | MB_TOPMOST);
            e.Result = new UIDialogResult(ExecutionFlow.BreakExecution, res == IDYES ? SendReport.Send : SendReport.DoNotSend);
        }

        private static class NativeMethods
        {
            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            public static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);
        }

        private class NBugDatabaseSenderWrapper : ProtocolBase
        {
            public override bool Send(string fileName, Stream file, Report report, SerializableException exception)
            {
                try
                {
                    report.CustomInfo = new BugReportExtraInfo();
                    var data = string.Concat("<BugReport>", report.ToString(), exception.ToString(), "</BugReport>");

                    var compressed = CompressionTools.BrotliCompress(data);

                    using var s = Program.HomeServerClient;
                    var result = s.PostAsync(new Uri($"SendCrashReport?userId={Properties.Settings.Default.MiscUserId}&data={Convert.ToBase64String(compressed)}", UriKind.Relative), null!).Result;
                    result.EnsureSuccessStatusCode();
                }
                catch (Exception e)
                {
                    Console.WriteLine("Failed to send crash report: " + e);
                    return false;
                }
                return true;
            }
        }
    }
}