using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace UninstallerAutomatizer
{
    public sealed class App : Application
    {
        private Window _window;

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            Resources.MergedDictionaries.Add(new XamlControlsResources());
            _window = new MainWindow();
            _window.Activate();
        }
    }
}
