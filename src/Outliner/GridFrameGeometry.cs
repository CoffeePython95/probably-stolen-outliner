using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Occupied-cell mask for a grid outline. The mask is intentionally kept in
/// the item's local grid coordinates; the outline object is parented to the
/// item or its rotator so the transform supplies rotation and mirroring.
/// </summary>
internal readonly struct GridMask
{
    internal readonly object Shape;
    internal readonly int W;
    internal readonly int H;
    internal readonly bool[] Cells;

    internal GridMask(object shape, int width, int height, bool[] cells)
    {
        Shape = shape;
        W = width;
        H = height;
        Cells = cells;
    }

    internal bool Usable =>
        W > 0 && H > 0 && Cells != null && Cells.Length == W * H;

    internal static readonly GridMask Unusable =
        new GridMask(null, 0, 0, Array.Empty<bool>());
}

/// <summary>
/// Builds a border around the occupied cells of a grid shape. This is the
/// compact, feathered edge-band style used by Client Demand Highlight: the
/// border follows the real footprint, rounds convex corners, fills concave
/// corners, and is built as one UI mesh.
/// </summary>
internal static class GridFrameGeometry
{
    private const int MinArcSegments = 2;
    private const int MaxArcSegments = 8;

    private static readonly byte[] RowAlpha = { 0, 255, 255, 0 };
    private static readonly byte[] CornerAlpha = { 0, 255, 255, 128 };
    private const byte ApexAlpha = 128;

    internal static void Build(
        in GridMask mask,
        float width,
        float height,
        float thickness,
        float radius,
        List<Vector3> pos,
        List<byte> alpha,
        List<int> tris)
    {
        pos.Clear();
        alpha.Clear();
        tris.Clear();
        if (width < 1f || height < 1f)
        {
            return;
        }

        int columns = mask.Usable ? mask.W : 1;
        int rows = mask.Usable ? mask.H : 1;
        float cellWidth = width / columns;
        float cellHeight = height / rows;
        float smallestCell = Mathf.Min(cellWidth, cellHeight);
        float band = Mathf.Clamp(
            thickness,
            0.5f,
            Mathf.Max(0.5f, smallestCell * 0.5f));
        float outerRadius = Mathf.Clamp(
            radius + band,
            0f,
            Mathf.Max(0f, smallestCell * 0.5f));
        float innerRadius = Mathf.Max(0f, outerRadius - band);
        float feather = Mathf.Min(0.5f, band * 0.4f);
        bool square = radius <= 0f;

        float outsideFeather = -feather;
        float insideFeather = feather;
        float insideBand = band - feather;
        float outsideBand = band + feather;
        float left = -width * 0.5f;
        float top = height * 0.5f;

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                if (!At(in mask, columns, rows, x, y))
                {
                    continue;
                }

                // Top horizontal run.
                if (!At(in mask, columns, rows, x, y - 1) &&
                    !TopEdge(in mask, columns, rows, x - 1, y))
                {
                    int end = x;
                    while (TopEdge(in mask, columns, rows, end + 1, y))
                    {
                        end++;
                    }

                    float x0 = left + (x * cellWidth);
                    float x1 = left + ((end + 1) * cellWidth);
                    float y0 = top - (y * cellHeight);
                    float leftRadius = Convex(
                        in mask, columns, rows, x, y, -1, -1)
                        ? outerRadius
                        : 0f;
                    float rightRadius = Convex(
                        in mask, columns, rows, end, y, 1, -1)
                        ? outerRadius
                        : 0f;
                    Band(
                        pos,
                        alpha,
                        tris,
                        x0 + leftRadius,
                        y0,
                        x1 - rightRadius,
                        y0,
                        0f,
                        -1f,
                        outsideFeather,
                        insideFeather,
                        insideBand,
                        outsideBand);
                }

                // Bottom horizontal run.
                if (!At(in mask, columns, rows, x, y + 1) &&
                    !BottomEdge(in mask, columns, rows, x - 1, y))
                {
                    int end = x;
                    while (BottomEdge(in mask, columns, rows, end + 1, y))
                    {
                        end++;
                    }

                    float x0 = left + (x * cellWidth);
                    float x1 = left + ((end + 1) * cellWidth);
                    float y0 = top - ((y + 1) * cellHeight);
                    float leftRadius = Convex(
                        in mask, columns, rows, x, y, -1, 1)
                        ? outerRadius
                        : 0f;
                    float rightRadius = Convex(
                        in mask, columns, rows, end, y, 1, 1)
                        ? outerRadius
                        : 0f;
                    Band(
                        pos,
                        alpha,
                        tris,
                        x0 + leftRadius,
                        y0,
                        x1 - rightRadius,
                        y0,
                        0f,
                        1f,
                        outsideFeather,
                        insideFeather,
                        insideBand,
                        outsideBand);
                }

                // Left vertical run.
                if (!At(in mask, columns, rows, x - 1, y) &&
                    !LeftEdge(in mask, columns, rows, x, y - 1))
                {
                    int end = y;
                    while (LeftEdge(in mask, columns, rows, x, end + 1))
                    {
                        end++;
                    }

                    float x0 = left + (x * cellWidth);
                    float y0 = top - (y * cellHeight);
                    float y1 = top - ((end + 1) * cellHeight);
                    float topRadius = Convex(
                        in mask, columns, rows, x, y, -1, -1)
                        ? outerRadius
                        : 0f;
                    float bottomRadius = Convex(
                        in mask, columns, rows, x, end, -1, 1)
                        ? outerRadius
                        : 0f;
                    Band(
                        pos,
                        alpha,
                        tris,
                        x0,
                        y0 - topRadius,
                        x0,
                        y1 + bottomRadius,
                        1f,
                        0f,
                        outsideFeather,
                        insideFeather,
                        insideBand,
                        outsideBand);
                }

                // Right vertical run.
                if (!At(in mask, columns, rows, x + 1, y) &&
                    !RightEdge(in mask, columns, rows, x, y - 1))
                {
                    int end = y;
                    while (RightEdge(in mask, columns, rows, x, end + 1))
                    {
                        end++;
                    }

                    float x0 = left + ((x + 1) * cellWidth);
                    float y0 = top - (y * cellHeight);
                    float y1 = top - ((end + 1) * cellHeight);
                    float topRadius = Convex(
                        in mask, columns, rows, x, y, 1, -1)
                        ? outerRadius
                        : 0f;
                    float bottomRadius = Convex(
                        in mask, columns, rows, x, end, 1, 1)
                        ? outerRadius
                        : 0f;
                    Band(
                        pos,
                        alpha,
                        tris,
                        x0,
                        y0 - topRadius,
                        x0,
                        y1 + bottomRadius,
                        -1f,
                        0f,
                        outsideFeather,
                        insideFeather,
                        insideBand,
                        outsideBand);
                }

                // Convex and concave corners.
                for (int corner = 0; corner < 4; corner++)
                {
                    int xDirection = ((corner & 1) != 0) ? 1 : -1;
                    int yDirection = (corner >= 2) ? 1 : -1;
                    if (Convex(
                        in mask,
                        columns,
                        rows,
                        x,
                        y,
                        xDirection,
                        yDirection))
                    {
                        Corner(
                            pos,
                            alpha,
                            tris,
                            square,
                            left + ((x + (xDirection > 0 ? 1 : 0)) * cellWidth),
                            top - ((y + (yDirection > 0 ? 1 : 0)) * cellHeight),
                            -xDirection,
                            yDirection,
                            outerRadius,
                            innerRadius,
                            feather);
                    }
                }

                for (int corner = 0; corner < 4; corner++)
                {
                    int xDirection = ((corner & 1) != 0) ? 1 : -1;
                    int yDirection = (corner >= 2) ? 1 : -1;
                    if (Reflex(
                        in mask,
                        columns,
                        rows,
                        x,
                        y,
                        xDirection,
                        yDirection))
                    {
                        Concave(
                            pos,
                            alpha,
                            tris,
                            left + ((x + (xDirection > 0 ? 1 : 0)) * cellWidth),
                            top - ((y + (yDirection > 0 ? 1 : 0)) * cellHeight),
                            -xDirection,
                            yDirection,
                            band,
                            feather);
                    }
                }
            }
        }
    }

    private static bool At(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y)
    {
        if (x >= 0 && y >= 0 && x < columns && y < rows)
        {
            return !mask.Usable || mask.Cells[(y * mask.W) + x];
        }

        return false;
    }

    private static bool TopEdge(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y)
    {
        return At(in mask, columns, rows, x, y) &&
               !At(in mask, columns, rows, x, y - 1);
    }

    private static bool BottomEdge(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y)
    {
        return At(in mask, columns, rows, x, y) &&
               !At(in mask, columns, rows, x, y + 1);
    }

    private static bool LeftEdge(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y)
    {
        return At(in mask, columns, rows, x, y) &&
               !At(in mask, columns, rows, x - 1, y);
    }

    private static bool RightEdge(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y)
    {
        return At(in mask, columns, rows, x, y) &&
               !At(in mask, columns, rows, x + 1, y);
    }

    private static bool Convex(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y,
        int xDirection,
        int yDirection)
    {
        return At(in mask, columns, rows, x, y) &&
               !At(in mask, columns, rows, x + xDirection, y + yDirection) &&
               !At(in mask, columns, rows, x, y + yDirection) &&
               !At(in mask, columns, rows, x + xDirection, y);
    }

    private static bool Reflex(
        in GridMask mask,
        int columns,
        int rows,
        int x,
        int y,
        int xDirection,
        int yDirection)
    {
        return At(in mask, columns, rows, x, y) &&
               At(in mask, columns, rows, x + xDirection, y) &&
               At(in mask, columns, rows, x, y + yDirection) &&
               !At(in mask, columns, rows, x + xDirection, y + yDirection);
    }

    private static void Band(
        List<Vector3> pos,
        List<byte> alpha,
        List<int> tris,
        float ax,
        float ay,
        float bx,
        float by,
        float nx,
        float ny,
        float o0,
        float o1,
        float o2,
        float o3)
    {
        int count = pos.Count;
        AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o0, RowAlpha[0]);
        AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o1, RowAlpha[1]);
        AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o2, RowAlpha[2]);
        AddRow(pos, alpha, ax, ay, bx, by, nx, ny, o3, RowAlpha[3]);
        for (int i = 0; i < 3; i++)
        {
            int a = count + (i * 2);
            int b = a + 2;
            tris.Add(a);
            tris.Add(a + 1);
            tris.Add(b + 1);
            tris.Add(a);
            tris.Add(b + 1);
            tris.Add(b);
        }
    }

    private static void AddRow(
        List<Vector3> pos,
        List<byte> alpha,
        float ax,
        float ay,
        float bx,
        float by,
        float nx,
        float ny,
        float offset,
        byte value)
    {
        pos.Add(new Vector3(ax + (nx * offset), ay + (ny * offset), 0f));
        alpha.Add(value);
        pos.Add(new Vector3(bx + (nx * offset), by + (ny * offset), 0f));
        alpha.Add(value);
    }

    private static void Corner(
        List<Vector3> pos,
        List<byte> alpha,
        List<int> tris,
        bool square,
        float x,
        float y,
        float xDirection,
        float yDirection,
        float outerRadius,
        float innerRadius,
        float feather)
    {
        if (square)
        {
            Square(
                pos,
                alpha,
                tris,
                x,
                y,
                xDirection,
                yDirection,
                outerRadius,
                feather);
        }
        else
        {
            Arc(
                pos,
                alpha,
                tris,
                x,
                y,
                xDirection,
                yDirection,
                outerRadius,
                innerRadius,
                feather);
        }
    }

    private static float Offset(int index, float size, float feather)
    {
        switch (index)
        {
            case 2:
                return size - feather;
            case 1:
                return feather;
            case 0:
                return -feather;
            default:
                return size;
        }
    }

    private static void Square(
        List<Vector3> pos,
        List<byte> alpha,
        List<int> tris,
        float x,
        float y,
        float xDirection,
        float yDirection,
        float size,
        float feather)
    {
        int count = pos.Count;
        for (int yIndex = 0; yIndex < 4; yIndex++)
        {
            float py = y + (yDirection * Offset(yIndex, size, feather));
            for (int xIndex = 0; xIndex < 4; xIndex++)
            {
                pos.Add(new Vector3(
                    x + (xDirection * Offset(xIndex, size, feather)),
                    py,
                    0f));
                alpha.Add(xIndex >= yIndex
                    ? CornerAlpha[yIndex]
                    : CornerAlpha[xIndex]);
            }
        }

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                int index = count + (row * 4) + column;
                tris.Add(index);
                tris.Add(index + 1);
                tris.Add(index + 5);
                tris.Add(index);
                tris.Add(index + 5);
                tris.Add(index + 4);
            }
        }
    }

    private static void Concave(
        List<Vector3> pos,
        List<byte> alpha,
        List<int> tris,
        float x,
        float y,
        float xDirection,
        float yDirection,
        float thickness,
        float feather)
    {
        int segments = Mathf.Clamp(
            Mathf.CeilToInt(thickness),
            MinArcSegments,
            MaxArcSegments);
        float startAngle = (1f - xDirection) * (Mathf.PI * 0.5f);
        float step = xDirection * yDirection *
                     (Mathf.PI * 0.5f) / segments;
        float inner = Mathf.Max(feather, thickness - feather);
        float outer = thickness + feather;
        int center = pos.Count;
        pos.Add(new Vector3(x, y, 0f));
        alpha.Add(ApexAlpha);
        int ringStart = pos.Count;
        for (int i = 0; i <= segments; i++)
        {
            float angle = startAngle + (step * i);
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            pos.Add(new Vector3(x + (cos * feather), y + (sin * feather), 0f));
            alpha.Add(RowAlpha[1]);
            pos.Add(new Vector3(x + (cos * inner), y + (sin * inner), 0f));
            alpha.Add(RowAlpha[2]);
            pos.Add(new Vector3(x + (cos * outer), y + (sin * outer), 0f));
            alpha.Add(RowAlpha[3]);
        }

        for (int i = 0; i < segments; i++)
        {
            int index = ringStart + (i * 3);
            tris.Add(center);
            tris.Add(index);
            tris.Add(index + 3);
        }

        for (int i = 0; i < segments; i++)
        {
            int index = ringStart + (i * 3);
            int next = index + 3;
            for (int row = 0; row < 2; row++)
            {
                tris.Add(index + row);
                tris.Add(index + row + 1);
                tris.Add(next + row + 1);
                tris.Add(index + row);
                tris.Add(next + row + 1);
                tris.Add(next + row);
            }
        }
    }

    private static void Arc(
        List<Vector3> pos,
        List<byte> alpha,
        List<int> tris,
        float x,
        float y,
        float xDirection,
        float yDirection,
        float outerRadius,
        float innerRadius,
        float feather)
    {
        float centerX = x + (xDirection * outerRadius);
        float centerY = y + (yDirection * outerRadius);
        float outer = outerRadius + feather;
        float outerInner = Mathf.Max(0f, outerRadius - feather);
        float innerOuter = Mathf.Max(0f, innerRadius + feather);
        float inner = Mathf.Max(0f, innerRadius - feather);
        if (outerInner < innerOuter)
        {
            outerInner = innerOuter;
        }

        int segments = Mathf.Clamp(
            Mathf.CeilToInt(outerRadius * 0.5f),
            MinArcSegments,
            MaxArcSegments);
        float startAngle = -yDirection * (Mathf.PI * 0.5f);
        float step = -xDirection * yDirection *
                     (Mathf.PI * 0.5f) / segments;
        int count = pos.Count;
        for (int i = 0; i <= segments; i++)
        {
            float angle = startAngle + (step * i);
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            pos.Add(new Vector3(centerX + (cos * outer), centerY + (sin * outer), 0f));
            alpha.Add(RowAlpha[0]);
            pos.Add(new Vector3(centerX + (cos * outerInner), centerY + (sin * outerInner), 0f));
            alpha.Add(RowAlpha[1]);
            pos.Add(new Vector3(centerX + (cos * innerOuter), centerY + (sin * innerOuter), 0f));
            alpha.Add(RowAlpha[2]);
            pos.Add(new Vector3(centerX + (cos * inner), centerY + (sin * inner), 0f));
            alpha.Add(RowAlpha[3]);
        }

        for (int i = 0; i < segments; i++)
        {
            int index = count + (i * 4);
            int next = index + 4;
            for (int row = 0; row < 3; row++)
            {
                tris.Add(index + row);
                tris.Add(index + row + 1);
                tris.Add(next + row + 1);
                tris.Add(index + row);
                tris.Add(next + row + 1);
                tris.Add(next + row);
            }
        }
    }
}

/// <summary>
/// UI graphic that renders the grid-frame mesh above the item art.
/// </summary>
public sealed class GridFrameGraphic : MaskableGraphic
{
    private readonly List<Vector3> positions = new List<Vector3>(256);
    private readonly List<byte> alphas = new List<byte>(256);
    private readonly List<int> triangles = new List<int>(512);
    private bool built;

    internal void Configure(
        in GridMask mask,
        float width,
        float height,
        float thickness,
        float radius)
    {
        GridFrameGeometry.Build(
            in mask,
            width,
            height,
            thickness,
            radius,
            positions,
            alphas,
            triangles);
        built = positions.Count > 0;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        if (!built)
        {
            return;
        }

        Color32 tint = color;
        float opacity = Mathf.Clamp01(color.a);
        for (int i = 0; i < positions.Count; i++)
        {
            byte alpha = (byte)Mathf.Clamp(
                Mathf.RoundToInt(alphas[i] * opacity),
                0,
                255);
            helper.AddVert(
                positions[i],
                new Color32(tint.r, tint.g, tint.b, alpha),
                Vector4.zero);
        }

        for (int i = 0; i < triangles.Count; i += 3)
        {
            helper.AddTriangle(
                triangles[i],
                triangles[i + 1],
                triangles[i + 2]);
        }
    }
}
