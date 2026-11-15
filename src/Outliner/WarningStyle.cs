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
/// Fixed colours and hand-built 16x16 pixel badges for the four warning
/// states. Keeping the art generated in code avoids shipping external assets
/// and keeps the badges sharp at every UI scale.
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

    private const int IconSize = 16;

    private static readonly Dictionary<WarningKind, Sprite> Icons =
        new Dictionary<WarningKind, Sprite>();

    private static readonly List<Sprite> Sprites = new List<Sprite>();
    private static readonly List<Texture2D> Textures = new List<Texture2D>();

    private static readonly string[] PowerGlyph =
    {
        "................",
        ".........###....",
        "........###.....",
        ".......###......",
        "......###.......",
        ".....###........",
        "....#######.....",
        ".......####.....",
        "......####......",
        ".....####.......",
        "....####........",
        "...#######......",
        "......###.......",
        ".....###........",
        "....###.........",
        "................"
    };

    private static readonly string[] StolenGlyph =
    {
        "................",
        "......#.#.#.....",
        ".....#.#.#.#....",
        ".....#.#.#.#....",
        ".....#.#.#.#....",
        ".....#.#.#.#....",
        "....#########...",
        "...#.#######.#..",
        "...#.#######.#..",
        "....#########...",
        ".....#######....",
        "......#####.....",
        ".......###......",
        "................",
        "................",
        "................"
    };

    private static readonly string[] ContrabandGlyph =
    {
        "................",
        "................",
        "...##########...",
        "..#..........#..",
        "..#.##....##.#..",
        "..#..##..##..#..",
        "..#...####...#..",
        "..#..##..##..#..",
        "..#.##....##.#..",
        "..#..........#..",
        "...##########...",
        "................",
        "................",
        "................",
        "................",
        "................"
    };

    private static readonly string[] BrokenGlyph =
    {
        "................",
        "................",
        "...##......##...",
        "..####....####..",
        ".######..######.",
        ".#######.######.",
        ".########.#####.",
        ".########.#####.",
        ".#########.####.",
        "..########.####.",
        "...#######.###..",
        "....######.##...",
        ".....#####.#....",
        "......####......",
        ".......##.......",
        "................"
    };

    internal static Color KindColor(WarningKind kind)
    {
        switch (kind)
        {
            case WarningKind.Power:
                return new Color32(255, 176, 0, 255);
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

    internal static Sprite Icon(WarningKind kind)
    {
        if (Icons.TryGetValue(kind, out Sprite cached) && cached != null)
        {
            return cached;
        }

        string[] glyph;
        switch (kind)
        {
            case WarningKind.Power:
                glyph = PowerGlyph;
                break;
            case WarningKind.Stolen:
                glyph = StolenGlyph;
                break;
            case WarningKind.Contraband:
                glyph = ContrabandGlyph;
                break;
            case WarningKind.Broken:
                glyph = BrokenGlyph;
                break;
            default:
                return null;
        }

        Color32 ring = KindColor(kind);
        Color32 dark = new Color32(9, 12, 18, 255);
        Color32 white = new Color32(247, 249, 252, 255);
        Color32[] pixels = new Color32[IconSize * IconSize];

        float center = IconSize * 0.5f;
        for (int y = 0; y < IconSize; y++)
        {
            for (int x = 0; x < IconSize; x++)
            {
                float dx = (x + 0.5f) - center;
                float dy = (y + 0.5f) - center;
                float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                if (distance > 7.4f)
                {
                    continue;
                }

                pixels[(y * IconSize) + x] = distance >= 6.2f ? ring : dark;
            }
        }

        for (int y = 0; y < IconSize && y < glyph.Length; y++)
        {
            string row = glyph[y];
            for (int x = 0; x < IconSize && x < row.Length; x++)
            {
                if (row[x] != '#')
                {
                    continue;
                }

                // Keep the coloured rim intact even when a glyph reaches it.
                float dx = (x + 0.5f) - center;
                float dy = (y + 0.5f) - center;
                if ((dx * dx) + (dy * dy) >= 6.2f * 6.2f)
                {
                    continue;
                }

                // Texture rows are built bottom-up; the glyph arrays are
                // authored top-down, so flip the row index.
                pixels[((IconSize - 1 - y) * IconSize) + x] = white;
            }
        }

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
        Icons[kind] = sprite;
        return sprite;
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
