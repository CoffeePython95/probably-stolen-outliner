using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

/// <summary>
/// Finds the opaque part of a generated warning icon. Badge images include
/// transparent padding, and cutting the outline around the whole padded square
/// leaves a much larger hole than the visible icon needs.
/// </summary>
internal static class OutlineIconBounds
{
    private static readonly Dictionary<Sprite, Vector4> Cache =
        new Dictionary<Sprite, Vector4>();

    internal static Vector4 GetNormalized(Image image)
    {
        if (image == null || image.sprite == null || image.sprite.texture == null)
        {
            return new Vector4(0f, 0f, 1f, 1f);
        }

        Sprite sprite = image.sprite;
        if (Cache.TryGetValue(sprite, out Vector4 cached))
        {
            return cached;
        }

        Vector4 result = new Vector4(0f, 0f, 1f, 1f);
        try
        {
            Rect rect = sprite.textureRect;
            int width = Mathf.RoundToInt(rect.width);
            int height = Mathf.RoundToInt(rect.height);
            if (width > 0 && height > 0)
            {
                Color32[] pixels = sprite.texture.GetPixels32();
                int textureWidth = sprite.texture.width;
                int x0 = Mathf.RoundToInt(rect.x);
                int y0 = Mathf.RoundToInt(rect.y);
                int minX = width;
                int minY = height;
                int maxX = -1;
                int maxY = -1;
                for (int y = 0; y < height; y++)
                {
                    int row = (y0 + y) * textureWidth;
                    for (int x = 0; x < width; x++)
                    {
                        if (pixels[row + x0 + x].a == 0)
                        {
                            continue;
                        }

                        if (x < minX)
                        {
                            minX = x;
                        }

                        if (y < minY)
                        {
                            minY = y;
                        }

                        if (x > maxX)
                        {
                            maxX = x;
                        }

                        if (y > maxY)
                        {
                            maxY = y;
                        }
                    }
                }

                if (maxX >= minX && maxY >= minY)
                {
                    result = new Vector4(
                        minX / (float)width,
                        minY / (float)height,
                        (maxX + 1) / (float)width,
                        (maxY + 1) / (float)height);
                }
            }
        }
        catch
        {
            // Keep the full rectangle when the texture cannot be sampled.
        }

        Cache[sprite] = result;
        return result;
    }

    internal static void ClearCache()
    {
        Cache.Clear();
    }
}
