using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outliner;

[Flags]
internal enum WarningKind
{
    None = 0,
    Power = 1,
    Stolen = 2,
    Contraband = 4,
    Broken = 8
}

/// <summary>
/// Single-colour warning symbols. Each icon is a 32x32 point-filtered silhouette
/// filled with the same colour as its outline, with a dark keyline around the
/// outside so it remains readable over item art.
/// </summary>
internal static class WarningStyle
{
    internal static readonly WarningKind[] DisplayOrder =
    {
        WarningKind.Power,
        WarningKind.Stolen,
        WarningKind.Contraband,
        WarningKind.Broken
    };

    private const int IconSize = 32;
    private const float Center = 16f;

    private static readonly Dictionary<WarningKind, Dictionary<int, Sprite>> Icons =
        new Dictionary<WarningKind, Dictionary<int, Sprite>>();

    private static readonly List<Sprite> Sprites = new List<Sprite>();
    private static readonly List<Texture2D> Textures = new List<Texture2D>();

    private static readonly Color32 Dark = new Color32(9, 12, 18, 255);

    internal static Color KindColor(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return new Color32(255, 158, 61, 255);
            case WarningKind.Stolen:
                return new Color32(255, 79, 154, 255);
            case WarningKind.Contraband:
                return new Color32(240, 62, 62, 255);
            case WarningKind.Broken:
                return new Color32(255, 122, 69, 255);
            default:
                return UnityEngine.Color.white;
        }
    }

    internal static string Label(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return "No energy";
            case WarningKind.Stolen:
                return "Stolen";
            case WarningKind.Contraband:
                return "Contraband";
            case WarningKind.Broken:
                return "Broken / empty";
            default:
                return "";
        }
    }

    internal static bool Has(WarningKind flags, WarningKind kind)
    {
        return (flags & kind) != 0;
    }

    internal static bool Any(WarningKind flags)
    {
        return flags != WarningKind.None;
    }

    internal static int Count(WarningKind flags)
    {
        int count = 0;
        for (int i = 0; i < DisplayOrder.Length; i++)
        {
            if (Has(flags, DisplayOrder[i]))
            {
                count++;
            }
        }

        return count;
    }

    internal static WarningKind[] ToArray(WarningKind flags)
    {
        WarningKind[] result = new WarningKind[Count(flags)];
        int index = 0;
        for (int i = 0; i < DisplayOrder.Length; i++)
        {
            if (Has(flags, DisplayOrder[i]))
            {
                result[index++] = DisplayOrder[i];
            }
        }

        return result;
    }

    internal static Sprite Icon(WarningKind kind, Color iconColor)
    {
        Color32 color = iconColor;
        color.a = 255;
        int key = (color.r << 24) | (color.g << 16) | (color.b << 8) | color.a;
        if (Icons.TryGetValue(kind, out Dictionary<int, Sprite> byColor) &&
            byColor.TryGetValue(key, out Sprite cached) && cached != null)
        {
            return cached;
        }

        Color32[] pixels = BuildPixels(kind, color);
        Texture2D texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false)
        {
            name = "OutlinerWarningIcon",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        Textures.Add(texture);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, IconSize, IconSize),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        sprite.name = "OutlinerWarningIcon";
        Sprites.Add(sprite);

        if (!Icons.TryGetValue(kind, out byColor))
        {
            byColor = new Dictionary<int, Sprite>();
            Icons.Add(kind, byColor);
        }

        byColor[key] = sprite;
        return sprite;
    }

    private static Color32[] BuildPixels(WarningKind kind, Color32 color)
    {
        bool[] fill = new bool[IconSize * IconSize];
        bool[] cut = new bool[IconSize * IconSize];

        switch (kind)
        {
            case WarningKind.Power:
                DrawPower(fill, cut);
                break;
            case WarningKind.Stolen:
                DrawStolen(fill, cut);
                break;
            case WarningKind.Contraband:
                DrawContraband(fill, cut);
                break;
            case WarningKind.Broken:
                DrawBroken(fill, cut);
                break;
        }

        Color32[] pixels = new Color32[IconSize * IconSize];
        for (int y = 0; y < IconSize; y++)
        {
            for (int x = 0; x < IconSize; x++)
            {
                int index = (y * IconSize) + x;
                if (fill[index])
                {
                    pixels[((IconSize - 1 - y) * IconSize) + x] = color;
                }
                else if (HasFillNear(fill, x, y))
                {
                    pixels[((IconSize - 1 - y) * IconSize) + x] = Dark;
                }
            }
        }

        for (int y = 0; y < IconSize; y++)
        {
            for (int x = 0; x < IconSize; x++)
            {
                if (cut[(y * IconSize) + x])
                {
                    pixels[((IconSize - 1 - y) * IconSize) + x] = Dark;
                }
            }
        }

        return pixels;
    }

    private static bool HasFillNear(bool[] fill, int x, int y)
    {
        for (int dy = -2; dy <= 2; dy++)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                if ((dx * dx) + (dy * dy) > 5)
                {
                    continue;
                }

                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= IconSize || ny >= IconSize)
                {
                    continue;
                }

                if (fill[(ny * IconSize) + nx])
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void DrawPower(bool[] fill, bool[] cut)
    {
        FillRect(fill, 10, 8, 13, 22);
        FillRect(fill, 14, 3, 5, 6);
        FillRect(cut, 14, 12, 5, 14);
    }

    private static void DrawStolen(bool[] fill, bool[] cut)
    {
        FillEllipse(fill, 16f, 15f, 14f, 6.2f);
        FillPolygon(
            fill,
            new[]
            {
                new Vector2(2f, 15f),
                new Vector2(8f, 20f),
                new Vector2(16f, 16f),
                new Vector2(24f, 20f),
                new Vector2(30f, 15f),
                new Vector2(27f, 12f),
                new Vector2(20f, 14f),
                new Vector2(16f, 12f),
                new Vector2(12f, 14f),
                new Vector2(5f, 12f)
            });
        FillEllipse(cut, 10f, 15f, 4.6f, 3.1f);
        FillEllipse(cut, 22f, 15f, 4.6f, 3.1f);
    }

    private static void DrawContraband(bool[] fill, bool[] cut)
    {
        FillPolygon(
            fill,
            new[]
            {
                new Vector2(16f, 2f),
                new Vector2(29f, 7f),
                new Vector2(27f, 20f),
                new Vector2(16f, 30f),
                new Vector2(5f, 20f),
                new Vector2(3f, 7f)
            });

        Vector2[] star = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float radius = (i & 1) == 0 ? 7.5f : 3.3f;
            float angle = (-90f + (i * 36f)) * Mathf.Deg2Rad;
            star[i] = new Vector2(
                16f + (radius * Mathf.Cos(angle)),
                15.5f + (radius * Mathf.Sin(angle)));
        }

        FillPolygon(cut, star);
    }

    private static void DrawBroken(bool[] fill, bool[] cut)
    {
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f;
            Vector2[] tooth =
            {
                Rotate(new Vector2(-2.5f, -14f), angle),
                Rotate(new Vector2(2.5f, -14f), angle),
                Rotate(new Vector2(2.5f, -9f), angle),
                Rotate(new Vector2(-2.5f, -9f), angle)
            };

            FillPolygon(
                fill,
                new[]
                {
                    tooth[0] + new Vector2(Center, Center),
                    tooth[1] + new Vector2(Center, Center),
                    tooth[2] + new Vector2(Center, Center),
                    tooth[3] + new Vector2(Center, Center)
                });
        }

        FillEllipse(fill, Center, Center, 10.2f, 10.2f);
        FillEllipse(cut, Center, Center, 3.5f, 3.5f);
        DrawThickLine(cut, 18f, 4f, 14f, 10f, 1.5f);
        DrawThickLine(cut, 14f, 10f, 18f, 16f, 1.5f);
        DrawThickLine(cut, 18f, 16f, 14f, 22f, 1.5f);
        DrawThickLine(cut, 14f, 22f, 17f, 28f, 1.5f);
    }

    private static void FillRect(bool[] mask, int x, int y, int width, int height)
    {
        for (int yy = y; yy < y + height; yy++)
        {
            for (int xx = x; xx < x + width; xx++)
            {
                SetMask(mask, xx, yy);
            }
        }
    }

    private static void FillEllipse(bool[] mask, float cx, float cy, float rx, float ry)
    {
        int minX = Mathf.FloorToInt(cx - rx);
        int maxX = Mathf.CeilToInt(cx + rx);
        int minY = Mathf.FloorToInt(cy - ry);
        int maxY = Mathf.CeilToInt(cy + ry);
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float nx = (x + 0.5f - cx) / rx;
                float ny = (y + 0.5f - cy) / ry;
                if ((nx * nx) + (ny * ny) <= 1f)
                {
                    SetMask(mask, x, y);
                }
            }
        }
    }

    private static void FillPolygon(bool[] mask, Vector2[] points)
    {
        if (points == null || points.Length < 3)
        {
            return;
        }

        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        for (int i = 0; i < points.Length; i++)
        {
            minX = Mathf.Min(minX, points[i].x);
            minY = Mathf.Min(minY, points[i].y);
            maxX = Mathf.Max(maxX, points[i].x);
            maxY = Mathf.Max(maxY, points[i].y);
        }

        int left = Mathf.FloorToInt(minX);
        int top = Mathf.FloorToInt(minY);
        int right = Mathf.CeilToInt(maxX);
        int bottom = Mathf.CeilToInt(maxY);
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    Vector2 pi = points[i];
                    Vector2 pj = points[j];
                    if (((pi.y > py) != (pj.y > py)) &&
                        (px < ((pj.x - pi.x) * (py - pi.y) / (pj.y - pi.y)) + pi.x))
                    {
                        inside = !inside;
                    }
                }

                if (inside)
                {
                    SetMask(mask, x, y);
                }
            }
        }
    }

    private static void DrawThickLine(
        bool[] mask,
        float x0,
        float y0,
        float x1,
        float y1,
        float radius)
    {
        float dx = x1 - x0;
        float dy = y1 - y0;
        int steps = Mathf.CeilToInt(Mathf.Sqrt((dx * dx) + (dy * dy)) * 2f);
        if (steps < 1)
        {
            steps = 1;
        }

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            FillEllipse(mask, x0 + (dx * t), y0 + (dy * t), radius, radius);
        }
    }

    private static Vector2 Rotate(Vector2 point, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);
        return new Vector2((point.x * cos) - (point.y * sin), (point.x * sin) + (point.y * cos));
    }

    private static void SetMask(bool[] mask, int x, int y)
    {
        if (x < 0 || y < 0 || x >= IconSize || y >= IconSize)
        {
            return;
        }

        mask[(y * IconSize) + x] = true;
    }

    internal static void ClearCache()
    {
        for (int i = 0; i < Sprites.Count; i++)
        {
            if (Sprites[i] != null)
            {
                UnityEngine.Object.Destroy(Sprites[i]);
            }
        }

        for (int i = 0; i < Textures.Count; i++)
        {
            if (Textures[i] != null)
            {
                UnityEngine.Object.Destroy(Textures[i]);
            }
        }

        Sprites.Clear();
        Textures.Clear();
        Icons.Clear();
    }
}
