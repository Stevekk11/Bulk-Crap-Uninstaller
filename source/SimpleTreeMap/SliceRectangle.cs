namespace SimpleTreeMap
{
    public readonly struct LayoutRect
    {
        public static readonly LayoutRect Empty = default;

        public LayoutRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public bool IsEmpty => Width <= 0 || Height <= 0;

        public bool Contains(double px, double py) => px >= X && px <= X + Width && py >= Y && py <= Y + Height;
    }

    public class SliceRectangle<T>
    {
        public int Height { get; set; }

        public Slice<T> Slice { get; set; }

        public int Width { get; set; }

        public int X { get; set; }

        public int Y { get; set; }
        public LayoutRect PaintRect { get; set; }

        public bool Contains(double px, double py)
        {
            return px >= X && px <= X + Width && py >= Y && py <= Y + Height;
        }
    }
}
