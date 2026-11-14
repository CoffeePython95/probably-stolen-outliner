using UnityEngine;

namespace Outliner;

/// <summary>
/// Small procedural refresh/reset icon. Kept as a texture so the icon does
/// not depend on a font containing a particular Unicode glyph.
/// </summary>
internal static class ResetIcon
{
    private static Sprite sprite;

    internal static Sprite Sprite
    {
        get
        {
            if (sprite == null)
            {
                sprite = Create();
            }

            return sprite;
        }
    }

    private static Sprite Create()
    {
        const int size = 26;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "OutlinerResetIcon"
        };

        Color32 white = new Color32(255, 255, 255, 255);
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float radius = Mathf.Sqrt((dx * dx) + (dy * dy));
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (angle < 0f)
                {
                    angle += 360f;
                }

                bool ring = radius >= 7f && radius <= 10f && !(angle > 100f && angle < 142f);
                bool arrow =
                    (x >= 3 && x <= 9 && y >= 15 && y <= 20 && (y - 15) <= (x - 3)) ||
                    (x >= 5 && x <= 10 && y >= 17 && y <= 20);

                if (ring || arrow)
                {
                    pixels[(y * size) + x] = white;
                }
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return UnityEngine.Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
    }
}
