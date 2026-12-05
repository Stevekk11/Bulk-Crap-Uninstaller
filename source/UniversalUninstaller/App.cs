using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace UniversalUninstaller
{
    public sealed class App : Application
    {
        private readonly DirectoryInfo _targetDirectory;
        private UninstallSelectionWindow _window;

        public bool WasCancelled { get; private set; }
        public bool DeleteFailed { get; private set; }

        public App(DirectoryInfo targetDirectory)
        {
            _targetDirectory = targetDirectory;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            Resources.MergedDictionaries.Add(new XamlControlsResources());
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
