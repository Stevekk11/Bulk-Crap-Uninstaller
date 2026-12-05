using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.Controls
{
    public sealed partial class OverlaySplashControl : UserControl
    {
        public OverlaySplashControl()
        {
            InitializeComponent();
        }

        public void SetProgress(string message, int? value = null, int? maximum = null)
        {
            if (message != null)
                MessageTextBlock.Text = message;

            if (value.HasValue && maximum.HasValue && maximum.Value > 0)
            {
                ProgressBarControl.IsIndeterminate = false;
                ProgressBarControl.Maximum = maximum.Value;
                ProgressBarControl.Value = System.Math.Clamp(value.Value, 0, maximum.Value);
            }
            else
            {
                ProgressBarControl.IsIndeterminate = true;
            }
        }

        public void SetVisible(bool visible)
        {
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SpinnerRing.IsActive = visible;
        }
    }
}
