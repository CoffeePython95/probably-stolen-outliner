using System;
using System.Collections.Generic;

namespace ItemSearch;

/// <summary>
/// Converts an item footprint into axis-aligned contour segments.
/// The contour algorithm is based on the CustomerHighlight workshop mod.
/// </summary>
internal sealed class OutlineGeometry
{
    private readonly bool[] cells;

    internal int Width { get; }

    internal int Height { get; }

    internal IReadOnlyList<OutlineSegment> Segments { get; }

    private OutlineGeometry(int width, int height, bool[] cells)
    {
        Width = width;
        Height = height;
        this.cells = cells;

        List<OutlineSegment> segments = new List<OutlineSegment>();

        // Horizontal edges: compare the cell above and below each boundary row.
        for (int y = 0; y <= height; y++)
        {
            int start = -1;
            for (int x = 0; x <= width; x++)
            {
                bool edge;
                if (x < width)
                {
                    edge = Occupied(x, y - 1) != Occupied(x, y);
                    if (edge && start < 0)
                    {
                        start = x;
                    }
                }
                else
                {
                    edge = false;
                }

                if (!edge && start >= 0)
                {
                    segments.Add(new OutlineSegment(start, y, x - start, horizontal: true));
                    start = -1;
                }
            }
        }

        // Vertical edges: compare the cell left and right of each boundary column.
        for (int x = 0; x <= width; x++)
        {
            int start = -1;
            for (int y = 0; y <= height; y++)
            {
                bool edge;
                if (y < height)
                {
                    edge = Occupied(x - 1, y) != Occupied(x, y);
                    if (edge && start < 0)
                    {
                        start = y;
                    }
                }
                else
                {
                    edge = false;
                }

                if (!edge && start >= 0)
                {
                    segments.Add(new OutlineSegment(x, start, y - start, horizontal: false));
                    start = -1;
                }
            }
        }

        Segments = segments;
    }

    private bool Occupied(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
        {
            return false;
        }

        return cells[(y * Width) + x];
    }

    private static (int Width, int Height) Dimensions(GridShape shape)
    {
        if (shape == null)
        {
            throw new ArgumentNullException(nameof(shape));
        }

        long width = (long)shape.maxX - shape.minX + 1;
        long height = (long)shape.maxY - shape.minY + 1;
        if (width < 1 || height < 1 || width > 256 || height > 256 || width * height > 16384)
        {
            throw new ArgumentException("Unsupported item footprint size.");
        }

        return ((int)width, (int)height);
    }

    internal static OutlineGeometry Capture(GridShape shape)
    {
        (int width, int height) = Dimensions(shape);
        bool[] cells = new bool[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                cells[(y * width) + x] = shape.Get(shape.minX + x, shape.minY + y) != 0;
            }
        }

        return new OutlineGeometry(width, height, cells);
    }

    internal bool Matches(GridShape shape)
    {
        (int width, int height) = Dimensions(shape);
        if (width != Width || height != Height)
        {
            return false;
        }

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (cells[(y * Width) + x] != (shape.Get(shape.minX + x, shape.minY + y) != 0))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
