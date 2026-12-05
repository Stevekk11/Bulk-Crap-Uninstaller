using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;

namespace SimpleTreeMap.WinUI
{
    public sealed partial class TreeMapControl : UserControl
    {
        public class SliceEventArgs : EventArgs
        {
            public ICollection<object> Objects { get; }
            public SliceRectangle<object> Rectangle { get; }

            public SliceEventArgs(SliceRectangle<object> rectangle)
                : this(rectangle, rectangle.Slice.Elements.Select(x => x.Object).ToList())
            {
            }

            public SliceEventArgs(SliceRectangle<object> rectangle, ICollection<object> o)
            {
                Rectangle = rectangle;
                Objects = o;
            }
        }

        public class SliceClickedEventArgs : SliceEventArgs
        {
            public bool AddToSelection { get; }
            public Point Position { get; }

            public SliceClickedEventArgs(SliceRectangle<object> rectangle, bool addToSelection, Point position = default)
                : base(rectangle)
            {
                AddToSelection = addToSelection;
                Position = position;
            }
        }

        public event EventHandler<SliceClickedEventArgs> SliceClicked;
        public event EventHandler<SliceEventArgs> SliceHovered;
        public event EventHandler<SliceClickedEventArgs> SliceRightClicked;

        private const double MinSliceRatio = 0.35;
        private Slice<object> _currentSlice;
        private List<SliceRectangle<object>> _rectangles;
        private HashSet<object> _selectedObjects = new();
        private readonly Dictionary<uint, SolidColorBrush> _brushCache = new();
        private readonly SolidColorBrush _selectedBrush = new(Colors.DodgerBlue);
        private readonly SolidColorBrush _defaultBrush = new(Colors.White);
        private readonly List<(Border Border, SliceRectangle<object> Rect)> _visualSlices = new();

        public Func<object, Color> ObjectColorGetter { get; set; }
        public Func<object, string> ObjectNameGetter { get; set; }
        public Func<object, double> ObjectValueGetter { get; set; }
        public bool ShowToolTip { get; set; } = true;
        public bool UseLogValueScaling { get; set; }

        public TreeMapControl()
        {
            InitializeComponent();
        }

        public void Populate(IEnumerable<object> objects)
        {
            if (ObjectValueGetter == null)
                throw new InvalidOperationException(nameof(ObjectValueGetter) + " can't be null");
            if (ObjectNameGetter == null)
                throw new InvalidOperationException(nameof(ObjectNameGetter) + " can't be null");

            var elements = objects.Select(x =>
            {
                var c = ObjectColorGetter?.Invoke(x) ?? Colors.White;
                if (c.A == 0 && c.R == 0 && c.G == 0 && c.B == 0)
                    c = Colors.White;

                return new Element<object>
                {
                    Object = x,
                    Text = ObjectNameGetter(x),
                    Value = ObjectValueGetter(x),
                    Color = new TreeMapColor(c.A, c.R, c.G, c.B)
                };
            }).Where(x => x.Value > 0.0001).OrderByDescending(x => x.Value).ToList();

            if (UseLogValueScaling && elements.Count > 0)
                ScaleValuesLog(elements);

            _currentSlice = SliceMaker.GetSlice(elements, 1, MinSliceRatio);

            foreach (var tc in elements.Select(x => x.Color).Distinct())
            {
                var key = PackColor(tc);
                if (!_brushCache.ContainsKey(key))
                    _brushCache[key] = new SolidColorBrush(Color.FromArgb(tc.A, tc.R, tc.G, tc.B));
            }

            RebuildLayout();
        }

        public void SetSelectedObjects(IEnumerable<object> objects)
        {
            _selectedObjects = objects != null ? new HashSet<object>(objects) : new HashSet<object>();
            UpdateSelectionBrushes();
        }

        private static uint PackColor(TreeMapColor c) =>
            ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;

        private static void ScaleValuesLog(ICollection<Element<object>> elements)
        {
            var max = elements.Max(x => x.Value);
            foreach (var element in elements)
                element.Value = (Math.Log10(element.Value / max + 0.3174) + 0.5) * 1.6;
        }

        private void TreeCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_currentSlice != null)
                RebuildLayout();
        }

        private void RebuildLayout()
        {
            TreeCanvas.Children.Clear();
            _visualSlices.Clear();

            var width = (int)Math.Floor(TreeCanvas.ActualWidth);
            var height = (int)Math.Floor(TreeCanvas.ActualHeight);
            if (_currentSlice == null || width < 4 || height < 4)
                return;

            _rectangles = SliceMaker.GetRectangles(_currentSlice, width, height).ToList();

            foreach (var r in _rectangles)
            {
                var px = r.X == 0 ? 1 : r.X;
                var py = r.Y == 0 ? 1 : r.Y;
                var pw = r.Width - (r.X == 0 ? 2 : 1);
                var ph = r.Height - (r.Y == 0 ? 2 : 1);
                if (pw < 2 || ph < 2)
                    continue;

                r.PaintRect = new LayoutRect(px, py, pw, ph);

                var border = new Border
                {
                    Width = pw,
                    Height = ph,
                    Background = GetSliceBrush(r)
                };

                if (ShowToolTip)
                    ToolTipService.SetToolTip(border, r.Slice.ToElementNames());

                if (pw >= 44 && ph >= 20)
                {
                    border.Child = new TextBlock
                    {
                        Text = r.Slice.Elements.FirstOrDefault()?.Text ?? string.Empty,
                        Foreground = new SolidColorBrush(Colors.Black),
                        FontSize = 11,
                        Margin = new Thickness(3, 1, 3, 1),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        IsHitTestVisible = false
                    };
                }

                border.PointerEntered += (_, _) => SliceHovered?.Invoke(this, new SliceEventArgs(r));
                border.PointerPressed += (_, args) =>
                {
                    var pt = args.GetCurrentPoint(this);
                    if (pt.Properties.IsLeftButtonPressed)
                    {
                        SliceClicked?.Invoke(this, new SliceClickedEventArgs(r, IsCtrlDown(), pt.Position));
                        args.Handled = true;
                    }
                };
                border.RightTapped += (_, args) =>
                {
                    SliceRightClicked?.Invoke(this, new SliceClickedEventArgs(r, IsCtrlDown(), args.GetPosition(this)));
                    args.Handled = true;
                };

                Canvas.SetLeft(border, px);
                Canvas.SetTop(border, py);
                TreeCanvas.Children.Add(border);
                _visualSlices.Add((border, r));
            }
        }

        private void UpdateSelectionBrushes()
        {
            foreach (var (border, rect) in _visualSlices)
                border.Background = GetSliceBrush(rect);
        }

        private Brush GetSliceBrush(SliceRectangle<object> r)
        {
            if (_selectedObjects != null && r.Slice.Elements.Any(x => _selectedObjects.Contains(x.Object)))
                return _selectedBrush;

            var first = r.Slice.Elements.FirstOrDefault();
            if (first != null && _brushCache.TryGetValue(PackColor(first.Color), out var brush))
                return brush;

            return _defaultBrush;
        }

        private static bool IsCtrlDown()
        {
            var state = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control);
            return (state & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
        }
    }
}
