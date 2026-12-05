/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Klocman;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Tools;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace BulkCrapUninstaller
{
    internal static class EntryPoint
    {
        public static bool IsRestarting { get; internal set; }

        private const string MUTEX_NAME = @"Global\BCU-singleinstance";
        private static Mutex _mutex;
        private static bool _launchStartupManager;

        [STAThread]
        public static void Main(string[] args)
        {
            NBugConfigurator.SetupNBug();

            using (LogWriter.StartLogging())
            {
                try
                {
                    Directory.SetCurrentDirectory(Program.AssemblyLocation.FullName);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                }

                try
                {
                    _mutex = new Mutex(true, MUTEX_NAME, out var createdNew);
                    if (!createdNew)
                    {
                        _mutex.Dispose();
                        HandleBeingSecondInstance();
                        return;
                    }

                    SetupDependancies();

                    _launchStartupManager =
                        args.Any(a => string.Equals(a, "/startupmanager", StringComparison.OrdinalIgnoreCase)) ||
                        args.Any(a => string.Equals(a, "/sm", StringComparison.OrdinalIgnoreCase));

                    ComWrappersSupport.InitializeComWrappers();
                    Application.Start(startParams =>
                    {
                        var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
                        SynchronizationContext.SetSynchronizationContext(context);
                        _ = new App(_launchStartupManager);
                    });
                }
                finally
                {
                    ProcessShutdown();
                }
            }
        }

        private static void ProcessShutdown()
        {
            try
            {
                if (!IsRestarting && _mutex != null && !_mutex.SafeWaitHandle.IsClosed)
                    _mutex.ReleaseMutex();
                _mutex?.Dispose();
            }
            catch (ApplicationException)
            {
                // Mutex not owned by current thread
            }

            // If running as portable, delete any leftovers from the system
            if (!IsRestarting && !Program.IsInstalled && !Program.EnableDebug)
                Program.StartLogCleaner();
        }

        public static void Restart()
        {
            try
            {
                IsRestarting = true;

                try
                {
                    if (_mutex != null && !_mutex.SafeWaitHandle.IsClosed)
                        _mutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                    // Ignore if already released
                }

                var exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath))
                    exePath = Process.GetCurrentProcess().MainModule?.FileName;

                if (!string.IsNullOrEmpty(exePath))
                {
                    var args = Environment.GetCommandLineArgs().Skip(1)
                        .Select(a => a.Contains(' ') ? $"\"{a}\"" : a);
                    Process.Start(new ProcessStartInfo(exePath, string.Join(" ", args))
                    {
                        UseShellExecute = true
                    });
                }

                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
                IsRestarting = false;
            }
        }

        private static void HandleBeingSecondInstance()
        {
            try
            {
                var location = Environment.ProcessPath;
                if (string.IsNullOrEmpty(location))
                {
                    location = typeof(EntryPoint).Assembly.Location;
                    if (location.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                        location = location[..^3] + "exe";
                }

                var currentPid = Environment.ProcessId;
                var otherBcu = Process.GetProcesses().FirstOrDefault(x =>
                {
                    if (x.Id == currentPid) return false;
                    try
                    {
                        return string.Equals(x.MainModule?.FileName, location, StringComparison.OrdinalIgnoreCase);
                    }
                    catch
                    {
                        return false;
                    }
                });

                if (otherBcu != null && otherBcu.MainWindowHandle != IntPtr.Zero)
                {
                    try
                    {
                        NativeMethods.SetForegroundWindow(otherBcu.MainWindowHandle);
                    }
                    catch (Exception ex)
                    {
                        PremadeDialogs.GenericError(ex);
                    }
                }
                else
                {
                    CustomMessageBox.ShowDialogAsync(null, new CmbBasicSettings(
                        "BCUninstaller is already running",
                        "BCUninstaller is already running",
                        "You can start only one instance of BCUninstaller. Close previous instances and try again. If you don't see the BCUninstaller window or it's not responding, try closing it with Task Manager.",
                        CmbIconKind.Information,
                        "OK")).GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        private static class NativeMethods
        {
            [DllImport("user32.dll")]
            public static extern bool SetForegroundWindow(IntPtr hWnd);
        }

        private static void SetupDependancies()
        {
            // Order is semi-important, prepare settings should go first.
            Program.PrepareSettings();
            CultureConfigurator.SetupCulture();
        }
    }
}
