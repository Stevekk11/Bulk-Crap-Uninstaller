namespace SimpleTreeMap
{
    public readonly struct TreeMapColor
    {
        public static readonly TreeMapColor Empty = default;

        public TreeMapColor(byte a, byte r, byte g, byte b)
        {
            A = a;
            R = r;
            G = g;
            B = b;
        }

        public byte A { get; }
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }
        public bool IsEmpty => A == 0 && R == 0 && G == 0 && B == 0;
    }

    public class Element<T>
    {
        public T Object { get; set; }

        public double Value { get; set; }

        public TreeMapColor Color { get; set; }
        public string Text { get; set; }
    }
}
