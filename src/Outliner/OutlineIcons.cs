using UnityEngine;

namespace Outliner;

internal static class OutlineIcons
{
    private static Sprite ringSprite;
    private static Texture2D ringTexture;

    internal static Sprite SpriteFor(OutlineKind kind)
    {
        if (kind == OutlineKind.Search)
        {
            CustomUIManager manager = CustomUIManager.Instance;
            if (manager != null && manager.spriteMagnifier != null)
            {
                return manager.spriteMagnifier;
            }
        }
        else if (OutlineKinds.IsWarning(kind))
        {
            WarningKind warning = OutlineKinds.ToWarning(kind);
            return WarningStyle.Icon(warning, ModSettings.WarningColor(warning));
        }

        return Ring();
    }

    internal static Color TintFor(OutlineKind kind)
    {
        switch (kind)
        {
            case OutlineKind.Search:
                return ModSettings.BorderColor;
            case OutlineKind.Customer:
                return ModSettings.CustomerColor;
            default:
                return Color.white;
        }
    }

    private static Sprite Ring()
    {
        if (ringSprite != null)
        {
            return ringSprite;
        }

        const int size = 24;
        Color32[] pixels = new Color32[size * size];
        Color32 white = new Color32(255, 255, 255, 255);
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                if (distance >= 8.2f && distance <= 10.8f)
                {
                    pixels[(y * size) + x] = white;
                }
            }
        }

        ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "OutlinerOutlineRing",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        ringTexture.SetPixels32(pixels);
        ringTexture.Apply(false, false);
        ringSprite = Sprite.Create(
            ringTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        ringSprite.name = "OutlinerOutlineRing";
        return ringSprite;
    }

    internal static void ClearCache()
    {
        if (ringSprite != null)
        {
            Object.Destroy(ringSprite);
            ringSprite = null;
        }

        if (ringTexture != null)
        {
            Object.Destroy(ringTexture);
            ringTexture = null;
        }
    }
}
