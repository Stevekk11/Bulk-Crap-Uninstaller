/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading;
using System.Threading.Tasks;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Klocman.Forms
{
    public static class CustomMessageBox
    {
        public enum PressedButton
        {
            None,
            Right,
            Middle,
            Left
        }

        private static readonly SemaphoreSlim DialogLock = new(1, 1);

        public static Window DefaultOwner { get; set; }

        public static Task<PressedButton> ShowDialogAsync(Window owner, CmbBasicSettings settings,
            CmbCheckboxSettings checkboxSettings = null, CmbHyperlinkSettings hyperlinkSettings = null)
        {
            return ShowInternalAsync(owner ?? DefaultOwner, settings, checkboxSettings, hyperlinkSettings);
        }

        private static async Task<PressedButton> ShowInternalAsync(Window owner, CmbBasicSettings settings,
            CmbCheckboxSettings checkboxSettings, CmbHyperlinkSettings hyperlinkSettings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));

            var targetOwner = owner ?? DefaultOwner;
            if (targetOwner?.Content?.XamlRoot == null)
            {
                // Fallback to native Win32 MessageBox if no WinUI XamlRoot is ready yet
                return ShowNativeFallback(targetOwner, settings);
            }

            await DialogLock.WaitAsync();
            try
            {
                var panel = new StackPanel { Spacing = 12, MinWidth = 360, MaxWidth = 520 };

                if (!string.IsNullOrEmpty(settings.LargeHeading))
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = settings.LargeHeading,
                        Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
                        TextWrapping = TextWrapping.Wrap
                    });
                }

                if (!string.IsNullOrEmpty(settings.SmallExplanation))
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = settings.SmallExplanation,
                        TextWrapping = TextWrapping.Wrap,
                        IsTextSelectionEnabled = true
                    });
                }

                if (hyperlinkSettings != null && !string.IsNullOrEmpty(hyperlinkSettings.Text))
                {
                    var link = new HyperlinkButton
                    {
                        Content = hyperlinkSettings.Text,
                        Padding = new Thickness(0)
                    };
                    link.Click += (_, _) => hyperlinkSettings.OnClicked?.Invoke();
                    panel.Children.Add(link);
                }

                CheckBox rememberCheck = null;
                if (checkboxSettings != null)
                {
                    rememberCheck = new CheckBox
                    {
                        Content = checkboxSettings.Text ?? string.Empty,
                        IsChecked = checkboxSettings.InitialState
                    };
                    panel.Children.Add(rememberCheck);
                }

                var headerRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
                var glyph = GetGlyphForIcon(settings.IconKind);
                if (!string.IsNullOrEmpty(glyph))
                {
                    headerRow.Children.Add(new FontIcon
                    {
                        Glyph = glyph,
                        FontSize = 20,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                headerRow.Children.Add(new TextBlock
                {
                    Text = settings.Title,
                    VerticalAlignment = VerticalAlignment.Center
                });

                var dialog = new ContentDialog
                {
                    Title = headerRow,
                    Content = panel,
                    XamlRoot = targetOwner.Content.XamlRoot
                };

                var hasLeft = !string.IsNullOrEmpty(settings.LeftButton);
                var hasMiddle = !string.IsNullOrEmpty(settings.MiddleButton);

                PressedButton primaryMapsTo = PressedButton.None;
                PressedButton secondaryMapsTo = PressedButton.None;

                if (hasLeft && hasMiddle)
                {
                    dialog.PrimaryButtonText = settings.LeftButton;
                    dialog.SecondaryButtonText = settings.MiddleButton;
                    dialog.CloseButtonText = settings.RightButton;
                    dialog.DefaultButton = ContentDialogButton.Primary;
                    primaryMapsTo = PressedButton.Left;
                    secondaryMapsTo = PressedButton.Middle;
                }
                else if (hasLeft)
                {
                    dialog.PrimaryButtonText = settings.LeftButton;
                    dialog.CloseButtonText = settings.RightButton;
                    dialog.DefaultButton = ContentDialogButton.Primary;
                    primaryMapsTo = PressedButton.Left;
                }
                else if (hasMiddle)
                {
                    dialog.PrimaryButtonText = settings.MiddleButton;
                    dialog.CloseButtonText = settings.RightButton;
                    dialog.DefaultButton = ContentDialogButton.Primary;
                    primaryMapsTo = PressedButton.Middle;
                }
                else
                {
                    dialog.CloseButtonText = settings.RightButton;
                    dialog.DefaultButton = ContentDialogButton.Close;
                }

                if (rememberCheck != null && checkboxSettings != null)
                {
                    void UpdateButtonsEnabled()
                    {
                        var isChecked = rememberCheck.IsChecked == true;
                        checkboxSettings.Result = isChecked;

                        if (primaryMapsTo == PressedButton.Left)
                            dialog.IsPrimaryButtonEnabled = !(isChecked && checkboxSettings.DisableLeftButton);
                        else if (primaryMapsTo == PressedButton.Middle)
                            dialog.IsPrimaryButtonEnabled = !(isChecked && checkboxSettings.DisableMiddleButton);

                        if (secondaryMapsTo == PressedButton.Middle)
                            dialog.IsSecondaryButtonEnabled = !(isChecked && checkboxSettings.DisableMiddleButton);

                        if (FindDescendantByName(dialog, "CloseButton") is Control closeBtn)
                            closeBtn.IsEnabled = !(isChecked && checkboxSettings.DisableRightButton);
                    }

                    rememberCheck.Checked += (_, _) => UpdateButtonsEnabled();
                    rememberCheck.Unchecked += (_, _) => UpdateButtonsEnabled();
                    dialog.Loaded += (_, _) => UpdateButtonsEnabled();
                }

                var result = await dialog.ShowAsync();
                if (checkboxSettings != null && rememberCheck != null)
                    checkboxSettings.Result = rememberCheck.IsChecked == true;

                return result switch
                {
                    ContentDialogResult.Primary => primaryMapsTo,
                    ContentDialogResult.Secondary => secondaryMapsTo,
                    ContentDialogResult.None => PressedButton.Right,
                    _ => PressedButton.None
                };
            }
            finally
            {
                DialogLock.Release();
            }
        }

        private static string GetGlyphForIcon(CmbIconKind kind) => kind switch
        {
            CmbIconKind.Error => "\uEA39",
            CmbIconKind.Warning => "\uE7BA",
            CmbIconKind.Information => "\uE946",
            CmbIconKind.Question => "\uE9CE",
            CmbIconKind.Shield => "\uE72E",
            _ => null
        };

        private static DependencyObject FindDescendantByName(DependencyObject root, string name)
        {
            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is FrameworkElement fe && fe.Name == name)
                    return child;
                var nested = FindDescendantByName(child, name);
                if (nested != null) return nested;
            }
            return null;
        }

        private static PressedButton ShowNativeFallback(Window owner, CmbBasicSettings settings)
        {
            var text = string.IsNullOrEmpty(settings.SmallExplanation)
                ? settings.LargeHeading
                : $"{settings.LargeHeading}\n\n{settings.SmallExplanation}";
            var hwnd = owner?.GetWindowHandle() ?? IntPtr.Zero;
            uint flags = settings.IconKind switch
            {
                CmbIconKind.Error => 0x10,
                CmbIconKind.Warning => 0x30,
                CmbIconKind.Question => 0x20,
                _ => 0x40
            };
            if (!string.IsNullOrEmpty(settings.MiddleButton))
                flags |= 0x04; // MB_YESNO

            var res = NativeMessageBox(hwnd, text, settings.Title, flags);
            return res == 6 ? PressedButton.Middle : PressedButton.Right;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int NativeMessageBox(IntPtr hWnd, string text, string caption, uint type);
    }
}
