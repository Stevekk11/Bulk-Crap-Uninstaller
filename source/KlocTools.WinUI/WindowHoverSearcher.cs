/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace Klocman.Subsystems
{
    public sealed class WindowHoverEventArgs : EventArgs
    {
        public WindowHoverEventArgs(WindowHoverSearcher.WindowInfo targetWindow)
        {
            TargetWindow = targetWindow;
        }

        public WindowHoverSearcher.WindowInfo TargetWindow { get; }
    }

    /// <summary>
    /// Detects which Win32 window is under the cursor during pointer drag and returns its owning process.
    /// </summary>
    public class WindowHoverSearcher
    {
        private const int WmGettext = 0x000D;
        private const int WmGettextlength = 0x000E;

        private readonly UIElement _mouseTarget;
        private readonly Action<InputCursor> _setCursor;
        private bool _isPicking;
        private WindowInfo _curWindow;
        private WindowInfo _lastWindow;
        private HighlightOverlay _overlay;

        public WindowHoverSearcher(UIElement mouseTarget, Action<InputCursor> setCursor = null)
        {
            _mouseTarget = mouseTarget ?? throw new ArgumentNullException(nameof(mouseTarget));
            _setCursor = setCursor;

            _mouseTarget.PointerPressed += OnPointerPressed;
            _mouseTarget.PointerMoved += OnPointerMoved;
            _mouseTarget.PointerReleased += OnPointerReleased;
            _mouseTarget.PointerCaptureLost += OnPointerCaptureLost;
        }

        public event EventHandler PickingStarted;
        public event EventHandler<WindowHoverEventArgs> HoveredWindowChanged;
        public event EventHandler<WindowHoverEventArgs> WindowSelected;

        private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
        {
            var pt = e.GetCurrentPoint(_mouseTarget);
            if (!pt.Properties.IsLeftButtonPressed) return;

            _isPicking = true;
            _lastWindow = null;
            _mouseTarget.CapturePointer(e.Pointer);
            _setCursor?.Invoke(InputSystemCursor.Create(InputSystemCursorShape.Cross));
            _overlay ??= new HighlightOverlay();

            PickingStarted?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }

        private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPicking) return;

            if (!GetCursorPos(out var pt)) return;
            var hwnd = WindowFromPoint(pt);
            if (hwnd == _overlay?.Handle) return;

            _curWindow = new WindowInfo(hwnd);
            if (_lastWindow == null || !_curWindow.Handle.Equals(_lastWindow.Handle))
            {
                _overlay?.ShowRect(_curWindow.WindowRect);
                HoveredWindowChanged?.Invoke(this, new WindowHoverEventArgs(_curWindow));
                _lastWindow = _curWindow;
            }
        }

        private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPicking) return;
            FinishPicking(e.Pointer);
            e.Handled = true;
        }

        private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
        {
            if (!_isPicking) return;
            FinishPicking(null);
        }

        private void FinishPicking(Pointer pointer)
        {
            _isPicking = false;
            if (pointer != null)
            {
                try { _mouseTarget.ReleasePointerCapture(pointer); } catch { }
            }
            _setCursor?.Invoke(InputSystemCursor.Create(InputSystemCursorShape.Arrow));
            _overlay?.Hide();

            if (_lastWindow != null)
                WindowSelected?.Invoke(this, new WindowHoverEventArgs(_lastWindow));
        }

        private static string GetWindowClassName(IntPtr handle)
        {
            var buffer = new StringBuilder(128);
            GetClassName(handle, buffer, buffer.Capacity);
            return buffer.ToString();
        }

        private static string GetWindowText(IntPtr handle)
        {
            var len = SendMessage(handle, WmGettextlength, 0, 0);
            if (len <= 0 || len > 4096) return string.Empty;
            var buffer = new StringBuilder(len + 1);
            SendMessage(handle, WmGettext, buffer.Capacity, buffer);
            return buffer.ToString();
        }

        private static Rect GetWindowRectangle(IntPtr handle)
        {
            GetWindowRect(handle, out var rect);
            return rect;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PointInt
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width => Right - Left;
            public int Height => Bottom - Top;
            public bool IsEmpty => Width <= 0 || Height <= 0;
            public override string ToString() => $"{{X={Left},Y={Top},Width={Width},Height={Height}}}";
        }

        public class WindowInfo
        {
            private string _className;
            private int _processId;
            private Rect _windowRect;
            private string _windowText;

            public WindowInfo(IntPtr handle) => Handle = handle;

            public IntPtr Handle { get; }
            public string ClassName => _className ??= GetWindowClassName(Handle);
            public string WindowText => _windowText ??= GetWindowText(Handle);
            public Rect WindowRect => !_windowRect.IsEmpty ? _windowRect : (_windowRect = GetWindowRectangle(Handle));

            public int ProcessId
            {
                get
                {
                    if (_processId == 0)
                    {
                        GetWindowThreadProcessId(Handle, out var pid);
                        _processId = (int)pid;
                    }
                    return _processId;
                }
            }

            public Process GetRunningProcess() => ProcessId == 0 ? null : Process.GetProcessById(ProcessId);
        }

        /// <summary>
        /// Lightweight transparent layered Win32 frame window used to outline the hovered target window.
        /// </summary>
        private sealed class HighlightOverlay : IDisposable
        {
            private const int WsExLayered = 0x00080000;
            private const int WsExTransparent = 0x00000020;
            private const int WsExTopmost = 0x00000008;
            private const int WsExToolwindow = 0x00000080;
            private const int WsExNoactivate = 0x08000000;
            private const uint WsPopup = 0x80000000;
            private const uint LwaAlpha = 0x00000002;
            private const uint SwpNoactivate = 0x0010;
            private const uint SwpShowwindow = 0x0040;
            private const uint SwpHidewindow = 0x0080;
            private static readonly IntPtr HwndTopmost = new(-1);

            public IntPtr Handle { get; private set; }

            public HighlightOverlay()
            {
                Handle = CreateWindowEx(
                    WsExLayered | WsExTransparent | WsExTopmost | WsExToolwindow | WsExNoactivate,
                    "STATIC",
                    string.Empty,
                    WsPopup,
                    0, 0, 1, 1,
                    IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

                if (Handle != IntPtr.Zero)
                    SetLayeredWindowAttributes(Handle, 0, 80, LwaAlpha);
            }

            public void ShowRect(Rect rect)
            {
                if (Handle == IntPtr.Zero || rect.IsEmpty) return;
                SetWindowPos(Handle, HwndTopmost, rect.Left, rect.Top, rect.Width, rect.Height,
                    SwpNoactivate | SwpShowwindow);
            }

            public void Hide()
            {
                if (Handle == IntPtr.Zero) return;
                SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, SwpNoactivate | SwpHidewindow);
            }

            public void Dispose()
            {
                if (Handle != IntPtr.Zero)
                {
                    DestroyWindow(Handle);
                    Handle = IntPtr.Zero;
                }
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out PointInt lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(PointInt point);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr handle, StringBuilder className, int maxCount);

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr handle, int msg, int param1, int param2);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SendMessage(IntPtr handle, int msg, int param, StringBuilder text);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr handle, out Rect rect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(uint dwExStyle, string lpClassName, string lpWindowName,
            uint dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu,
            IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyWindow(IntPtr hWnd);
    }
}
