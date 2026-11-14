namespace ItemSearch;

internal readonly struct OutlineSegment
{
    internal int X { get; }

    internal int Y { get; }

    internal int Length { get; }

    internal bool Horizontal { get; }

    internal OutlineSegment(int x, int y, int length, bool horizontal)
    {
        X = x;
        Y = y;
        Length = length;
        Horizontal = horizontal;
    }
}
