/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Functions.Tools;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.IO;
using Klocman.WinUI;
using Microsoft.UI.Xaml;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class DebugWindow : Window
    {
        private readonly MainWindow _reference;
        private readonly AppUninstaller _appUninstaller;
        private static long _currentRestoreId;

        internal DebugWindow(MainWindow reference, AppUninstaller appUninstaller)
        {
            InitializeComponent();
            _reference = reference;
            _appUninstaller = appUninstaller;
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(720, 480));
            this.SetWindowIconFromEntryExe();

            IsInstalledCheckBox.IsChecked = Program.IsInstalled;

            var methods = typeof(MessageBoxes)
                .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => m.Name.Contains("Async", StringComparison.Ordinal) || m.GetParameters().Length <= 1)
                .Select(m => m.Name)
                .Distinct()
                .OrderBy(n => n)
                .ToList();
            MessageBoxMethodsList.ItemsSource = methods;
        }

        private async void InvokeMessageBox_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBoxMethodsList.SelectedItem is not string methodName) return;
            var methodInfo = typeof(MessageBoxes).GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (methodInfo == null) return;

            try
            {
                var parameters = methodInfo.GetParameters();
                object result;
                if (parameters.Length == 0)
                {
                    result = methodInfo.Invoke(null, Array.Empty<object>());
                }
                else
                {
                    var args = new object[parameters.Length];
                    for (var i = 0; i < parameters.Length; i++)
                    {
                        var p = parameters[i].ParameterType;
                        if (p == typeof(Window)) args[i] = this;
                        else if (p == typeof(int)) args[i] = (int)MessageNumberBox.Value;
                        else if (p == typeof(string)) args[i] = MessageTextBox.Text;
                        else if (p == typeof(Version)) args[i] = new Version(99, 0);
                        else if (p == typeof(Exception)) args[i] = new Exception(MessageTextBox.Text);
                        else if (p.IsAssignableFrom(typeof(string[]))) args[i] = MessageTextBox.Text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                        else args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
                    }
                    result = methodInfo.Invoke(null, args);
                }

                if (result is Task t)
                    await t;
            }
            catch (Exception ex)
            {
                await CustomMessageBox.ShowDialogAsync(this, new CmbBasicSettings("Debug Error", ex.Message, ex.ToString(), CmbIconKind.Error, "OK"));
            }
        }

        private void IsInstalled_Changed(object sender, RoutedEventArgs e)
        {
            Program.IsInstalled = IsInstalledCheckBox.IsChecked == true;
        }

        private void TestCrashBackgroundThread_Click(object sender, RoutedEventArgs e)
        {
            NBug.Settings.ReleaseMode = false;
            new Thread(() => throw new ArgumentException("TestCrashBackgroundThread", new IOException("Inner exception"))).Start();
        }

        private void TestCrashUiThread_Click(object sender, RoutedEventArgs e)
        {
            NBug.Settings.ReleaseMode = false;
            throw new ArgumentException("TestCrashUiThread", new IOException("Inner exception"));
        }

        private void SoftCrash_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                throw new ArithmeticException("Soft crash test", new ArgumentException("Yer a bit bored, eh?"));
            }
            catch (Exception ex)
            {
                PremadeDialogs.GenericError(ex);
            }
        }

        private async void FeedbackDialog_Click(object sender, RoutedEventArgs e)
        {
            await FeedbackDialog.ShowFeedbackAsync(this, true);
        }

        private void TestJunkSearcher_Click(object sender, RoutedEventArgs e)
        {
            var selected = _reference.UninstallerList.SelectedEntries.ToList();
            var other = _reference.UninstallerList.FilteredEntries.Except(selected).ToList();
            _ = _appUninstaller.AdvancedUninstallAsync(selected, other);
        }

        private void StartRestore_Click(object sender, RoutedEventArgs e)
        {
            SysRestore.StartRestore("BCU RESTORE POINT TEST " + DateTime.Now.ToShortTimeString(), out _currentRestoreId);
        }

        private void EndRestore_Click(object sender, RoutedEventArgs e)
        {
            SysRestore.EndRestore(_currentRestoreId);
        }

        private void CancelRestore_Click(object sender, RoutedEventArgs e)
        {
            SysRestore.CancelRestore(_currentRestoreId);
        }

        private void MissingDllCrash_Click(object sender, RoutedEventArgs e)
        {
            throw new DllNotFoundException(@"Unable to load DLL 'api-ms-win-core-com-l1-1-0.dll' or one of its dependencies: The specified module could not be found. (0x8007007E)");
        }
    }
}
