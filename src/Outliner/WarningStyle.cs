using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Outliner;

[Flags]
internal enum WarningKind
{
    None = 0,
    Power = 1,
    Stolen = 2,
    Contraband = 4,
    Broken = 8,
    OutputReady = 16,
    MachineBlocked = 32
}

/// <summary>
/// Warning symbols. Each icon is a 32x32 point-filtered mask with a fixed black
/// outline and transparent holes; the remaining pixels are tinted with the
/// configured colour for that warning category.
/// </summary>
internal static class WarningStyle
{
    internal static readonly WarningKind[] DisplayOrder =
    {
        WarningKind.Power,
        WarningKind.MachineBlocked,
        WarningKind.OutputReady,
        WarningKind.Stolen,
        WarningKind.Contraband,
        WarningKind.Broken
    };

    private const int IconSize = 24;
    private const float Center = 16f;

    private static readonly Dictionary<WarningKind, Dictionary<int, Sprite>> Icons =
        new Dictionary<WarningKind, Dictionary<int, Sprite>>();

    private static readonly List<Sprite> Sprites = new List<Sprite>();
    private static readonly List<Texture2D> Textures = new List<Texture2D>();
    private static readonly Color32 Dark = new Color32(8, 10, 14, 255);



    internal static Color KindColor(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return new Color32(82, 137, 199, 255);
            case WarningKind.Stolen:
                return new Color32(214, 184, 63, 255);
            case WarningKind.Contraband:
                return new Color32(201, 76, 76, 255);
            case WarningKind.Broken:
                return new Color32(217, 130, 54, 255);
            case WarningKind.OutputReady:
                return new Color32(255, 210, 74, 255);
            case WarningKind.MachineBlocked:
                return new Color32(90, 176, 165, 255);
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
            case WarningKind.OutputReady:
                return "Output ready";
            case WarningKind.MachineBlocked:
                return "Machine blocked";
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
        string resource = ResourceFor(kind);
        if (resource == null)
        {
            return new Color32[IconSize * IconSize];
        }

        try
        {
            using (Stream stream = typeof(WarningStyle).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null)
                {
                    ModEntry.WarnOnce("Missing embedded warning icon: " + resource);
                    return new Color32[IconSize * IconSize];
                }

                byte[] data = new byte[stream.Length];
                int read = 0;
                while (read < data.Length)
                {
                    int count = stream.Read(data, read, data.Length - read);
                    if (count <= 0)
                    {
                        break;
                    }

                    read += count;
                }

                Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!loaded.LoadImage(data) || loaded.width != IconSize || loaded.height != IconSize)
                {
                    UnityEngine.Object.Destroy(loaded);
                    ModEntry.WarnOnce("Invalid embedded warning icon: " + resource);
                    return new Color32[IconSize * IconSize];
                }

                Color32[] source = loaded.GetPixels32();
                UnityEngine.Object.Destroy(loaded);

                Color32 black = new Color32(0, 0, 0, 255);
                Color32[] pixels = new Color32[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    Color32 pixel = source[i];
                    if (pixel.a == 0)
                    {
                        continue;
                    }

                    if (pixel.r <= 8 && pixel.g <= 8 && pixel.b <= 8)
                    {
                        pixels[i] = black;
                    }
                    else
                    {
                        pixels[i] = new Color32(color.r, color.g, color.b, 255);
                    }
                }

                if (kind == WarningKind.Power)
                {
                    FillEnclosedTransparency(pixels, IconSize, black);
                }

                return pixels;
            }
        }
        catch (Exception ex)
        {
            ModEntry.Error(ex, "Could not load warning icon " + kind);
            return new Color32[IconSize * IconSize];
        }
    }

    /// <summary>
    /// The power icon deliberately has a transparent interior. When an item
    /// outline runs behind it, that line shows through the "empty" battery.
    /// Close only the enclosed transparent regions so the battery body stays
    /// solid and no outline can appear inside it.
    /// </summary>
    private static void FillEnclosedTransparency(
        Color32[] pixels,
        int size,
        Color32 fill)
    {
        bool[] outside = new bool[pixels.Length];
        Queue<int> queue = new Queue<int>();
        for (int x = 0; x < size; x++)
        {
            EnqueueTransparent(pixels, outside, queue, x, 0, size);
            EnqueueTransparent(pixels, outside, queue, x, size - 1, size);
        }

        for (int y = 0; y < size; y++)
        {
            EnqueueTransparent(pixels, outside, queue, 0, y, size);
            EnqueueTransparent(pixels, outside, queue, size - 1, y, size);
        }

        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % size;
            int y = index / size;
            EnqueueTransparent(pixels, outside, queue, x - 1, y, size);
            EnqueueTransparent(pixels, outside, queue, x + 1, y, size);
            EnqueueTransparent(pixels, outside, queue, x, y - 1, size);
            EnqueueTransparent(pixels, outside, queue, x, y + 1, size);
        }

        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a == 0 && !outside[i])
            {
                pixels[i] = fill;
            }
        }
    }

    private static void EnqueueTransparent(
        Color32[] pixels,
        bool[] outside,
        Queue<int> queue,
        int x,
        int y,
        int size)
    {
        if (x < 0 || y < 0 || x >= size || y >= size)
        {
            return;
        }

        int index = (y * size) + x;
        if (outside[index] || pixels[index].a != 0)
        {
            return;
        }

        outside[index] = true;
        queue.Enqueue(index);
    }

    private static string ResourceFor(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return "Outliner.icons.power.png";
            case WarningKind.Stolen:
                return "Outliner.icons.stolen.png";
            case WarningKind.Contraband:
                return "Outliner.icons.contraband.png";
            case WarningKind.Broken:
                return "Outliner.icons.broken.png";
            case WarningKind.OutputReady:
                return "Outliner.icons.output_ready.png";
            case WarningKind.MachineBlocked:
                return "Outliner.icons.blocked.png";
            default:
                return null;
        }
    }

    private static void DrawPower(bool[] fill, bool[] cut)
    {
        // Horizontal empty battery with a clear terminal and hollow body.
        FillRect(fill, 4, 10, 19, 12);
        FillRect(fill, 23, 14, 5, 4);
        FillRect(cut, 7, 13, 13, 6);
        FillRect(cut, 22, 13, 2, 6);
        FillRect(cut, 6, 10, 1, 12);
        FillRect(cut, 6, 21, 15, 1);
    }

    private static void DrawStolen(bool[] fill, bool[] cut, bool[] highlight)
    {
        // Open gloved hand: four separated fingers and a thumb, with a wrist
        // cuff. The black keyline supplies the finger separation at icon size.
        FillEllipse(fill, 16f, 23f, 8.5f, 6.5f);
        FillRect(fill, 8, 20, 16, 8);

        FillRect(fill, 8, 8, 3, 14);
        FillEllipse(fill, 9.5f, 9f, 1.5f, 1.5f);
        FillRect(fill, 13, 4, 3, 18);
        FillEllipse(fill, 14.5f, 5f, 1.5f, 1.5f);
        FillRect(fill, 18, 5, 3, 17);
        FillEllipse(fill, 19.5f, 6f, 1.5f, 1.5f);
        FillRect(fill, 23, 10, 3, 12);
        FillEllipse(fill, 24.5f, 11f, 1.5f, 1.5f);

        DrawThickLine(fill, 8f, 22f, 1.5f, 14f, 2.3f);
        FillEllipse(fill, 1.2f, 13f, 2.2f, 2.3f);

        FillRect(cut, 10, 29, 13, 2);
    }

    private static void DrawContraband(bool[] fill, bool[] cut, bool[] highlight)
    {
        // Police shield with a hollow centre and a six-point badge star. The
        // star is a positive shape so it stays legible at the 24 px icon size.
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

        FillPolygon(
            cut,
            new[]
            {
                new Vector2(16f, 5f),
                new Vector2(26f, 9.5f),
                new Vector2(24.5f, 18.5f),
                new Vector2(16f, 27.5f),
                new Vector2(7.5f, 18.5f),
                new Vector2(6f, 9.5f)
            });

        Vector2[] star = new Vector2[12];
        for (int i = 0; i < star.Length; i++)
        {
            float radius = (i & 1) == 0 ? 8.2f : 4.4f;
            float angle = (-90f + (i * 30f)) * Mathf.Deg2Rad;
            star[i] = new Vector2(
                16f + (radius * Mathf.Cos(angle)),
                15.5f + (radius * Mathf.Sin(angle)));
        }

        FillPolygon(highlight, star);
    }

    private static void DrawBroken(bool[] fill, bool[] cut)
    {
        // Symmetrical gear with the top tooth missing and a vertical split
        // through the central hole. Both signs of damage sit on the centre
        // line, so the remaining silhouette stays balanced.
        for (int i = 0; i < 8; i++)
        {
            if (i == 0)
            {
                continue;
            }

            float angle = i * 45f;
            Vector2[] tooth =
            {
                Rotate(new Vector2(-2.7f, -14f), angle),
                Rotate(new Vector2(2.7f, -14f), angle),
                Rotate(new Vector2(2.7f, -9f), angle),
                Rotate(new Vector2(-2.7f, -9f), angle)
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

        FillEllipse(fill, Center, Center, 10.5f, 10.5f);
        FillEllipse(cut, Center, Center, 5.2f, 5.2f);
        DrawThickLine(cut, Center, 4f, Center, 10.8f, 1.2f);
        DrawThickLine(cut, Center, 21.2f, Center, 28f, 1.2f);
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

                int sampleX = x + dx;
                int sampleY = y + dy;
                if (sampleX < 0 || sampleY < 0 || sampleX >= IconSize || sampleY >= IconSize)
                {
                    continue;
                }

                if (fill[(sampleY * IconSize) + sampleX])
                {
                    return true;
                }
            }
        }

        return false;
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
