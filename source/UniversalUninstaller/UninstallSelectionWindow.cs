using System;
using System.IO;
using System.Linq;
using Klocman.Forms;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using UniversalUninstaller.Properties;

namespace UniversalUninstaller
{
    public sealed class UninstallSelectionWindow : Window
    {
        private readonly TargetListControl TargetList;
        private readonly Button DeleteButton;
        private readonly Button CancelButton;

        public bool WasCancelled { get; private set; }
        public bool DeleteFailed { get; private set; }

        public UninstallSelectionWindow(DirectoryInfo target)
        {
            var root = new Grid
            {
                RowSpacing = 12,
                Padding = new Thickness(14)
            };
            if (Application.Current.Resources.TryGetValue("ApplicationPageBackgroundThemeBrush", out var bg) && bg is Brush bgBrush)
                root.Background = bgBrush;

            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TargetList = new TargetListControl();
            Grid.SetRow(TargetList, 0);
            root.Children.Add(TargetList);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DeleteButton = new Button { Content = "Delete" };
            if (Application.Current.Resources.TryGetValue("AccentButtonStyle", out var accentStyle) && accentStyle is Style style)
                DeleteButton.Style = style;
            DeleteButton.Click += DeleteButton_Click;

            CancelButton = new Button { Content = "Cancel" };
            CancelButton.Click += CancelButton_Click;

            buttons.Children.Add(DeleteButton);
            buttons.Children.Add(CancelButton);
            Grid.SetRow(buttons, 1);
            root.Children.Add(buttons);

            Content = root;

            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(680, 480));
            this.SetWindowIconFromEntryExe();

            Title = string.Format(Localisation.UninstallSelection_Title, target.Name);
            TargetList.Populate(target);
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteButton.IsEnabled = false;
            CancelButton.IsEnabled = false;

            var items = TargetList.GetItemsToDelete().ToList();
            var ex = await LoadingDialog.ShowDialogAsync(this, Localisation.UninstallSelection_DeleteProgress_Title,
                _ => Program.DeleteItems(items));

            if (ex != null)
            {
                Console.WriteLine(ex);
                await CustomMessageBox.ShowDialogAsync(this, new CmbBasicSettings(
                    Localisation.UninstallSelection_DeleteProgress_FailedTitle,
                    Localisation.UninstallSelection_DeleteProgress_FailedTitle,
                    ex.ToString(),
                    CmbIconKind.Error,
                    "OK"));

                DeleteFailed = true;
            }

            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            WasCancelled = true;
            Close();
        }
    }
}
