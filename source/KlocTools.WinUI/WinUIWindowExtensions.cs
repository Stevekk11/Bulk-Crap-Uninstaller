/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Klocman;
using Klocman.Tools;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;
using Windows.Storage.Streams;
using WinRT.Interop;

namespace Klocman.WinUI
{
    public static class WinUIWindowExtensions
    {
        public static IntPtr GetWindowHandle(this Window window)
        {
            return window == null ? IntPtr.Zero : WindowNative.GetWindowHandle(window);
        }

        public static AppWindow GetAppWindow(this Window window)
        {
            var hwnd = window.GetWindowHandle();
            if (hwnd == IntPtr.Zero) return null;
            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            return AppWindow.GetFromWindowId(windowId);
        }

        public static void SetWindowIconFromEntryExe(this Window window)
        {
            try
            {
                var bytes = ProcessTools.GetIconBytesFromEntryExe();
                if (bytes == null || bytes.Length == 0) return;

                var tempIco = Path.Combine(Path.GetTempPath(), $"bcu_winicon_{Environment.ProcessId}.ico");
                if (!File.Exists(tempIco))
                    File.WriteAllBytes(tempIco, bytes);

                window.GetAppWindow()?.SetIcon(tempIco);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        public static void SetWindowIconFromBytes(this Window window, byte[] iconBytes, string cacheKey = "app")
        {
            if (iconBytes == null || iconBytes.Length == 0) return;
            try
            {
                var tempIco = Path.Combine(Path.GetTempPath(), $"bcu_{cacheKey}_{Environment.ProcessId}.ico");
                if (!File.Exists(tempIco))
                    File.WriteAllBytes(tempIco, iconBytes);
                window.GetAppWindow()?.SetIcon(tempIco);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        public static void SafeInvoke(this DispatcherQueue dispatcher, Action action)
        {
            if (dispatcher == null || action == null) return;
            if (dispatcher.HasThreadAccess)
            {
                action();
                return;
            }
            dispatcher.TryEnqueue(() => action());
        }

        public static Task SafeInvokeAsync(this DispatcherQueue dispatcher, Action action)
        {
            if (dispatcher == null || action == null) return Task.CompletedTask;
            if (dispatcher.HasThreadAccess)
            {
                action();
                return Task.CompletedTask;
            }

            var tcs = new TaskCompletionSource();
            if (!dispatcher.TryEnqueue(() =>
            {
                try
                {
                    action();
                    tcs.SetResult();
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }))
            {
                tcs.TrySetResult();
            }
            return tcs.Task;
        }

        public static void InitializePicker(object picker, Window ownerWindow)
        {
            if (picker == null || ownerWindow == null) return;
            var hwnd = ownerWindow.GetWindowHandle();
            if (hwnd != IntPtr.Zero)
                InitializeWithWindow.Initialize(picker, hwnd);
        }

        public static bool IsRectVisibleOnAnyDisplay(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0) return false;
            var displays = DisplayArea.FindAll();
            for (var i = 0; i < displays.Count; i++)
            {
                var area = displays[i].WorkArea;
                var intersects = x < area.X + area.Width &&
                                 x + width > area.X &&
                                 y < area.Y + area.Height &&
                                 y + height > area.Y;
                if (intersects) return true;
            }
            return false;
        }

        public static void CenterOnWindow(this Window child, Window parent)
        {
            var childApp = child?.GetAppWindow();
            var parentApp = parent?.GetAppWindow();
            if (childApp == null || parentApp == null) return;

            var pPos = parentApp.Position;
            var pSize = parentApp.Size;
            var cSize = childApp.Size;
            var x = pPos.X + (pSize.Width - cSize.Width) / 2;
            var y = pPos.Y + (pSize.Height - cSize.Height) / 2;
            childApp.Move(new PointInt32(x, y));
        }

        public static void PositionTopRightOfWorkArea(this Window window, int marginRight = 10, int marginTop = 10)
        {
            var appWindow = window?.GetAppWindow();
            if (appWindow == null) return;
            var display = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Primary);
            var work = display.WorkArea;
            var size = appWindow.Size;
            appWindow.Move(new PointInt32(work.X + work.Width - size.Width - marginRight, work.Y + marginTop));
        }

        public static void SetPresenterState(this Window window, AppWindowStateMode state)
        {
            var presenter = window?.GetAppWindow()?.Presenter as OverlappedPresenter;
            if (presenter == null) return;
            switch (state)
            {
                case AppWindowStateMode.Minimized:
                    presenter.Minimize();
                    break;
                case AppWindowStateMode.Maximized:
                    presenter.Maximize();
                    break;
                default:
                    presenter.Restore();
                    break;
            }
        }

        public static AppWindowStateMode GetPresenterState(this Window window)
        {
            var presenter = window?.GetAppWindow()?.Presenter as OverlappedPresenter;
            if (presenter == null) return AppWindowStateMode.Normal;
            return presenter.State switch
            {
                OverlappedPresenterState.Maximized => AppWindowStateMode.Maximized,
                OverlappedPresenterState.Minimized => AppWindowStateMode.Minimized,
                _ => AppWindowStateMode.Normal
            };
        }

        public static async Task<ImageSource> LoadImageFromBytesAsync(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return null;

            try
            {
                using var stream = new InMemoryRandomAccessStream();
                await stream.WriteAsync(bytes.AsBuffer());
                stream.Seek(0);
                var bitmap = new BitmapImage();
                await bitmap.SetSourceAsync(stream);
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        public static XamlRoot GetSafeXamlRoot(this Window window)
        {
            return window?.Content?.XamlRoot;
        }

        public static Task<ContentDialogResult> ShowOwnedAsync(this ContentDialog dialog, Window owner)
        {
            if (dialog == null) throw new ArgumentNullException(nameof(dialog));
            var xamlRoot = owner?.GetSafeXamlRoot();
            if (xamlRoot != null && dialog.XamlRoot == null)
                dialog.XamlRoot = xamlRoot;
            return dialog.ShowAsync().AsTask();
        }

        public static void SetForeground(this Window window)
        {
            var hwnd = window.GetWindowHandle();
            if (hwnd != IntPtr.Zero)
                SetForegroundWindow(hwnd);
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}
