using System;
using System.IO;
using System.Linq;
using Klocman.Forms;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using UniversalUninstaller.Properties;

namespace UniversalUninstaller
{
    public sealed partial class UninstallSelectionWindow : Window
    {
        public bool WasCancelled { get; private set; }
        public bool DeleteFailed { get; private set; }

        public UninstallSelectionWindow(DirectoryInfo target)
        {
            InitializeComponent();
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
