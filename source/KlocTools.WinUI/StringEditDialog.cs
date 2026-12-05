/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Threading.Tasks;
using Klocman.Forms.Tools;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.WinUI
{
    public static class StringEditDialog
    {
        public static async Task<string> ShowAsync(Window owner, string title, string prompt, string initialText = "",
            string acceptText = null, string cancelText = null)
        {
            var xamlRoot = owner?.GetSafeXamlRoot();
            if (xamlRoot == null) return null;

            var input = new TextBox
            {
                Text = initialText ?? string.Empty,
                MinWidth = 340
            };
            input.SelectAll();

            var panel = new StackPanel { Spacing = 8 };
            if (!string.IsNullOrEmpty(prompt))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = prompt,
                    TextWrapping = TextWrapping.Wrap
                });
            }
            panel.Children.Add(input);

            var dialog = new ContentDialog
            {
                Title = title ?? string.Empty,
                Content = panel,
                PrimaryButtonText = acceptText ?? Buttons.ButtonOk,
                CloseButtonText = cancelText ?? Buttons.ButtonCancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot
            };

            var res = await dialog.ShowAsync();
            return res == ContentDialogResult.Primary ? input.Text : null;
        }
    }
}
