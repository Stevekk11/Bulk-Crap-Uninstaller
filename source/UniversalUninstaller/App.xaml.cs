using System.IO;
using Microsoft.UI.Xaml;

namespace UniversalUninstaller
{
    public partial class App : Application
    {
        private readonly DirectoryInfo _targetDirectory;
        private UninstallSelectionWindow _window;

        public bool WasCancelled { get; private set; }
        public bool DeleteFailed { get; private set; }

        public App(DirectoryInfo targetDirectory)
        {
            _targetDirectory = targetDirectory;
            InitializeComponent();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            _window = new UninstallSelectionWindow(_targetDirectory);
            _window.Closed += (_, _) =>
            {
                WasCancelled = _window.WasCancelled;
                DeleteFailed = _window.DeleteFailed;
            };
            _window.Activate();
        }
    }
}
