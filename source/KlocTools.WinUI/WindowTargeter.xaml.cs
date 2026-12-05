/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using Klocman.Subsystems;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.Controls
{
    public sealed class TargetCrosshairPad : Grid
    {
        public void SetCursor(InputCursor cursor) => ProtectedCursor = cursor;
    }

    public sealed partial class WindowTargeter : UserControl
    {
        private readonly string _helpText;
        private readonly WindowHoverSearcher _searcher;

        public WindowTargeter()
        {
            InitializeComponent();
            _helpText = InfoText.Text;

            _searcher = new WindowHoverSearcher(CrosshairPad, cursor => CrosshairPad.SetCursor(cursor));
            _searcher.HoveredWindowChanged += SearcherOnHoveredWindowChanged;
            _searcher.WindowSelected += SearcherOnWindowSelected;
        }

        public event EventHandler PickingStarted
        {
            add => _searcher.PickingStarted += value;
            remove => _searcher.PickingStarted -= value;
        }

        public event EventHandler<WindowHoverEventArgs> HoveredWindowChanged
        {
            add => _searcher.HoveredWindowChanged += value;
            remove => _searcher.HoveredWindowChanged -= value;
        }

        public event EventHandler<WindowHoverEventArgs> WindowSelected
        {
            add => _searcher.WindowSelected += value;
            remove => _searcher.WindowSelected -= value;
        }

        private void SearcherOnWindowSelected(object sender, WindowHoverEventArgs e)
        {
            TitleText.Text = string.Empty;
            InfoText.Text = _helpText;
            PathText.Text = string.Empty;
        }

        private void SearcherOnHoveredWindowChanged(object sender, WindowHoverEventArgs e)
        {
            TitleText.Text = e.TargetWindow.WindowText;
            InfoText.Text = e.TargetWindow.WindowRect.ToString();
            try
            {
                PathText.Text = e.TargetWindow.GetRunningProcess()?.MainModule?.FileName ?? "---";
            }
            catch (SystemException ex)
            {
                PathText.Text = ex.Message;
            }
        }
    }
}
