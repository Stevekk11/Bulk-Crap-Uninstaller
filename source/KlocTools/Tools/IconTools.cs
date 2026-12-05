/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Klocman.Tools
{
    /// <summary>
    /// Win32 icon extraction utilities that return raw .ico/.png byte arrays without System.Drawing dependencies.
    /// </summary>
    public static class IconTools
    {
        public const int IdiApplication = 32512;
        public const int IdiError = 32513;
        public const int IdiQuestion = 32514;
        public const int IdiExclamation = 32515;
        public const int IdiAsterisk = 32516;
        public const int IdiShield = 32518;

        /// <summary>
        /// Extract an icon from the specified file as .ico (or raw .png/.ico) bytes.
        /// Works with UNC paths. Returns null if extraction fails.
        /// </summary>
        public static byte[] ExtractAssociatedIconBytes(string filePath)
        {
            if (filePath == null)
                throw new ArgumentNullException(nameof(filePath));

            Uri uri;
            try
            {
                uri = new Uri(filePath);
            }
            catch (UriFormatException)
            {
                filePath = Path.GetFullPath(filePath);
                uri = new Uri(filePath);
            }

            if (!uri.IsFile)
                return null;

            if (!File.Exists(filePath))
                throw new FileNotFoundException(filePath);

            var ext = Path.GetExtension(filePath);
            if (string.Equals(ext, ".ico", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase))
            {
                var bytes = File.ReadAllBytes(filePath);
                if (bytes.Length > 0)
                    return bytes;
            }

            var iconPath = new StringBuilder(Math.Max(260, filePath.Length + 1));
            iconPath.Append(filePath);

            var index = 0;
            var handle = NativeMethods.ExtractAssociatedIcon(IntPtr.Zero, iconPath, ref index);
            if (handle == IntPtr.Zero)
                return null;

            try
            {
                return IconBytesFromHandle(handle);
            }
            finally
            {
                NativeMethods.DestroyIcon(handle);
            }
        }

        /// <summary>
        /// Extract a standard Windows system icon (e.g. <see cref="IdiShield"/>) as .ico bytes.
        /// </summary>
        public static byte[] GetSystemIconBytes(int standardIconId)
        {
            var handle = NativeMethods.LoadIcon(IntPtr.Zero, new IntPtr(standardIconId));
            return handle == IntPtr.Zero ? null : IconBytesFromHandle(handle);
        }

        /// <summary>
        /// Convert an HICON handle into a valid single-image 32-bpp BGRA .ico byte array.
        /// Does not destroy the supplied handle.
        /// </summary>
        public static byte[] IconBytesFromHandle(IntPtr hIcon)
        {
            if (hIcon == IntPtr.Zero)
                throw new ArgumentException("Icon handle must not be zero", nameof(hIcon));

            if (!NativeMethods.GetIconInfo(hIcon, out var iconInfo))
                return null;

            try
            {
                var targetBitmap = iconInfo.hbmColor != IntPtr.Zero ? iconInfo.hbmColor : iconInfo.hbmMask;
                if (targetBitmap == IntPtr.Zero)
                    return null;

                var bmpSize = Marshal.SizeOf<NativeMethods.BITMAP>();
                if (NativeMethods.GetObject(targetBitmap, bmpSize, out var bmp) == 0)
                    return null;

                var width = bmp.bmWidth;
                var height = iconInfo.hbmColor != IntPtr.Zero ? bmp.bmHeight : bmp.bmHeight / 2;
                if (width <= 0 || height <= 0)
                    return null;

                var hdc = NativeMethods.GetDC(IntPtr.Zero);
                if (hdc == IntPtr.Zero)
                    return null;

                try
                {
                    var bmi = new NativeMethods.BITMAPINFOHEADER
                    {
                        biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                        biWidth = width,
                        biHeight = height,
                        biPlanes = 1,
                        biBitCount = 32,
                        biCompression = 0 // BI_RGB
                    };

                    var xorSize = width * height * 4;
                    var xorBytes = new byte[xorSize];

                    if (iconInfo.hbmColor != IntPtr.Zero)
                    {
                        if (NativeMethods.GetDIBits(hdc, iconInfo.hbmColor, 0, (uint)height, xorBytes, ref bmi, 0) == 0)
                            return null;
                    }
                    else
                    {
                        if (NativeMethods.GetDIBits(hdc, iconInfo.hbmMask, (uint)height, (uint)height, xorBytes, ref bmi, 0) == 0)
                            return null;
                    }

                    // Extract 1-bpp AND mask so legacy icons without an alpha channel remain transparent
                    var andStride = ((width + 31) / 32) * 4;
                    var andBytes = new byte[andStride * height];
                    if (iconInfo.hbmMask != IntPtr.Zero)
                    {
                        var maskBmi = new NativeMethods.BITMAPINFOHEADER
                        {
                            biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                            biWidth = width,
                            biHeight = height,
                            biPlanes = 1,
                            biBitCount = 1,
                            biCompression = 0
                        };
                        var maskBuffer = new byte[andStride * height + 16];
                        var maskInfo = new byte[Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>() + 8];
                        var headerPtr = Marshal.AllocHGlobal(maskInfo.Length);
                        try
                        {
                            Marshal.StructureToPtr(maskBmi, headerPtr, false);
                            if (NativeMethods.GetDIBitsRaw(hdc, iconInfo.hbmMask, 0, (uint)height, andBytes, headerPtr, 0) == 0)
                                Array.Clear(andBytes, 0, andBytes.Length);
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(headerPtr);
                        }
                    }

                    using var ms = new MemoryStream();
                    using var bw = new BinaryWriter(ms);

                    // ICONDIR
                    bw.Write((ushort)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)1);

                    // ICONDIRENTRY
                    bw.Write((byte)(width >= 256 ? 0 : width));
                    bw.Write((byte)(height >= 256 ? 0 : height));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    var imageBytesCount = (uint)(40 + xorBytes.Length + andBytes.Length);
                    bw.Write(imageBytesCount);
                    bw.Write((uint)22);

                    // BITMAPINFOHEADER (biHeight = height * 2 in .ico DIB)
                    bw.Write((uint)40);
                    bw.Write(width);
                    bw.Write(height * 2);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    bw.Write((uint)0);
                    bw.Write((uint)(xorBytes.Length + andBytes.Length));
                    bw.Write(0);
                    bw.Write(0);
                    bw.Write((uint)0);
                    bw.Write((uint)0);

                    bw.Write(xorBytes);
                    bw.Write(andBytes);
                    bw.Flush();
                    return ms.ToArray();
                }
                finally
                {
                    NativeMethods.ReleaseDC(IntPtr.Zero, hdc);
                }
            }
            finally
            {
                if (iconInfo.hbmColor != IntPtr.Zero)
                    NativeMethods.DeleteObject(iconInfo.hbmColor);
                if (iconInfo.hbmMask != IntPtr.Zero)
                    NativeMethods.DeleteObject(iconInfo.hbmMask);
            }
        }

        private static class NativeMethods
        {
            [DllImport("shell32.dll", EntryPoint = "ExtractAssociatedIcon", CharSet = CharSet.Auto)]
            internal static extern IntPtr ExtractAssociatedIcon(IntPtr hInst, StringBuilder iconPath, ref int index);

            [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
            internal static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool DestroyIcon(IntPtr hIcon);

            [DllImport("user32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);

            [DllImport("gdi32.dll", SetLastError = true)]
            internal static extern int GetObject(IntPtr hgdiobj, int cbBuffer, out BITMAP lpvObject);

            [DllImport("gdi32.dll", SetLastError = true)]
            internal static extern int GetDIBits(IntPtr hdc, IntPtr hbm, uint start, uint cLines, [Out] byte[] lpvBits, ref BITMAPINFOHEADER lpbmi, uint usage);

            [DllImport("gdi32.dll", EntryPoint = "GetDIBits", SetLastError = true)]
            internal static extern int GetDIBitsRaw(IntPtr hdc, IntPtr hbm, uint start, uint cLines, [Out] byte[] lpvBits, IntPtr lpbmi, uint usage);

            [DllImport("gdi32.dll", SetLastError = true)]
            [return: MarshalAs(UnmanagedType.Bool)]
            internal static extern bool DeleteObject(IntPtr hObject);

            [DllImport("user32.dll")]
            internal static extern IntPtr GetDC(IntPtr hWnd);

            [DllImport("user32.dll")]
            internal static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

            [StructLayout(LayoutKind.Sequential)]
            internal struct ICONINFO
            {
                [MarshalAs(UnmanagedType.Bool)]
                public bool fIcon;
                public int xHotspot;
                public int yHotspot;
                public IntPtr hbmMask;
                public IntPtr hbmColor;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct BITMAP
            {
                public int bmType;
                public int bmWidth;
                public int bmHeight;
                public int bmWidthBytes;
                public ushort bmPlanes;
                public ushort bmBitsPixel;
                public IntPtr bmBits;
            }

            [StructLayout(LayoutKind.Sequential)]
            internal struct BITMAPINFOHEADER
            {
                public uint biSize;
                public int biWidth;
                public int biHeight;
                public ushort biPlanes;
                public ushort biBitCount;
                public uint biCompression;
                public uint biSizeImage;
                public int biXPelsPerMeter;
                public int biYPelsPerMeter;
                public uint biClrUsed;
                public uint biClrImportant;
            }
        }
    }
}
