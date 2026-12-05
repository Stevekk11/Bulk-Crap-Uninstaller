using System;
using System.Threading.Tasks;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class CustomNoteDialog : ContentDialog
    {
        public string NoteText
        {
            get => NoteTextBox.Text;
            set => NoteTextBox.Text = value ?? string.Empty;
        }

        public CustomNoteDialog(string appName, string existingNote)
        {
            InitializeComponent();
            Title = $"Custom Note - {appName}";
            NoteText = existingNote;
            PrimaryButtonText = Buttons.ButtonOk;
            CloseButtonText = Buttons.ButtonCancel;
        }

        public static async Task<string> ShowAsync(Window owner, string appName, string existingNote)
        {
            var xamlRoot = owner?.GetSafeXamlRoot();
            if (xamlRoot == null) return null;

            var dlg = new CustomNoteDialog(appName, existingNote) { XamlRoot = xamlRoot };
            var res = await dlg.ShowAsync();
            return res == ContentDialogResult.Primary ? dlg.NoteText : null;
        }
    }
}
