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
/// Fixed warning symbols and colours. The glyphs are drawn procedurally into
/// 32x32 point-filtered sprites so the badge stays crisp at the small sizes
/// used in the inventory.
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
    private static readonly Color32 White = new Color32(247, 249, 252, 255);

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
                return "Broken";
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

    internal static Sprite Icon(WarningKind kind, Color ringColor)
    {
        Color32 ring = ringColor;
        if (ring.a == 0)
        {
            ring.a = 255;
        }

        int key = (ring.r << 24) | (ring.g << 16) | (ring.b << 8) | ring.a;
        if (Icons.TryGetValue(kind, out Dictionary<int, Sprite> byColor) &&
            byColor.TryGetValue(key, out Sprite cached) && cached != null)
        {
            return cached;
        }

        Color32[] pixels = BuildPixels(kind, ring);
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

    private static Color32[] BuildPixels(WarningKind kind, Color32 ring)
    {
        Color32[] pixels = new Color32[IconSize * IconSize];

        for (int y = 0; y < IconSize; y++)
        {
            for (int x = 0; x < IconSize; x++)
            {
                float dx = (x + 0.5f) - Center;
                float dy = (y + 0.5f) - Center;
                float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                if (distance <= 15.45f)
                {
                    pixels[(y * IconSize) + x] = distance >= 13.55f ? ring : Dark;
                }
            }
        }

        switch (kind)
        {
            case WarningKind.Power:
                DrawPower(pixels);
                break;
            case WarningKind.Stolen:
                DrawStolen(pixels);
                break;
            case WarningKind.Contraband:
                DrawContraband(pixels);
                break;
            case WarningKind.Broken:
                DrawBroken(pixels);
                break;
        }

        return pixels;
    }

    private static void DrawPower(Color32[] pixels)
    {
        FillRect(pixels, 11, 9, 11, 19, White);
        FillRect(pixels, 14, 5, 5, 6, White);
        FillRect(pixels, 15, 13, 3, 11, Dark);
    }

    private static void DrawStolen(Color32[] pixels)
    {
        FillEllipse(pixels, 16f, 15f, 13f, 5f, White);
        FillPolygon(
            pixels,
            new[]
            {
                new Vector2(3f, 15f),
                new Vector2(8f, 19f),
                new Vector2(16f, 16f),
                new Vector2(24f, 19f),
                new Vector2(29f, 15f),
                new Vector2(27f, 12f),
                new Vector2(20f, 14f),
                new Vector2(16f, 12f),
                new Vector2(12f, 14f),
                new Vector2(5f, 12f)
            },
            White);
        FillEllipse(pixels, 10f, 14.5f, 4f, 2.5f, Dark);
        FillEllipse(pixels, 22f, 14.5f, 4f, 2.5f, Dark);
    }

    private static void DrawContraband(Color32[] pixels)
    {
        FillPolygon(
            pixels,
            new[]
            {
                new Vector2(16f, 3.5f),
                new Vector2(27f, 7f),
                new Vector2(25.5f, 20f),
                new Vector2(16f, 29f),
                new Vector2(6.5f, 20f),
                new Vector2(5f, 7f)
            },
            White);

        Vector2[] star = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float radius = (i & 1) == 0 ? 7f : 3.1f;
            float angle = (-90f + (i * 36f)) * Mathf.Deg2Rad;
            star[i] = new Vector2(
                16f + (radius * Mathf.Cos(angle)),
                15.5f + (radius * Mathf.Sin(angle)));
        }

        FillPolygon(pixels, star, Dark);
    }

    private static void DrawBroken(Color32[] pixels)
    {
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f;
            Vector2[] tooth =
            {
                Rotate(new Vector2(-2f, -12f), angle),
                Rotate(new Vector2(2f, -12f), angle),
                Rotate(new Vector2(2f, -7f), angle),
                Rotate(new Vector2(-2f, -7f), angle)
            };

            FillPolygon(
                pixels,
                new[]
                {
                    tooth[0] + new Vector2(Center, Center),
                    tooth[1] + new Vector2(Center, Center),
                    tooth[2] + new Vector2(Center, Center),
                    tooth[3] + new Vector2(Center, Center)
                },
                White);
        }

        FillEllipse(pixels, Center, Center, 9f, 9f, White);
        FillEllipse(pixels, Center, Center, 3f, 3f, Dark);
        DrawThickLine(pixels, 18f, 5f, 14f, 10f, 1.3f, Dark);
        DrawThickLine(pixels, 14f, 10f, 18f, 15f, 1.3f, Dark);
        DrawThickLine(pixels, 18f, 15f, 14f, 20f, 1.3f, Dark);
        DrawThickLine(pixels, 14f, 20f, 17f, 27f, 1.3f, Dark);
    }

    private static void FillRect(Color32[] pixels, int x, int y, int width, int height, Color32 color)
    {
        for (int yy = y; yy < y + height; yy++)
        {
            for (int xx = x; xx < x + width; xx++)
            {
                SetPixel(pixels, xx, yy, color);
            }
        }
    }

    private static void FillEllipse(
        Color32[] pixels,
        float cx,
        float cy,
        float rx,
        float ry,
        Color32 color)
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
                    SetPixel(pixels, x, y, color);
                }
            }
        }
    }

    private static void FillPolygon(Color32[] pixels, Vector2[] points, Color32 color)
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
                    SetPixel(pixels, x, y, color);
                }
            }
        }
    }

    private static void DrawThickLine(
        Color32[] pixels,
        float x0,
        float y0,
        float x1,
        float y1,
        float radius,
        Color32 color)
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
            FillEllipse(pixels, x0 + (dx * t), y0 + (dy * t), radius, radius, color);
        }
    }

    private static Vector2 Rotate(Vector2 point, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);
        return new Vector2((point.x * cos) - (point.y * sin), (point.x * sin) + (point.y * cos));
    }

    private static void SetPixel(Color32[] pixels, int x, int y, Color32 color)
    {
        if (x < 0 || y < 0 || x >= IconSize || y >= IconSize)
        {
            return;
        }

        float dx = (x + 0.5f) - Center;
        float dy = (y + 0.5f) - Center;
        if ((dx * dx) + (dy * dy) > 13.25f * 13.25f)
        {
            return;
        }

        pixels[((IconSize - 1 - y) * IconSize) + x] = color;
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
