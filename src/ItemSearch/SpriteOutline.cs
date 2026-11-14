using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSearch;

/// <summary>
/// Builds a silhouette outline from the item's sprite alpha. The outline is a
/// solid band with a small transparent gap, so it sits beside the item art
/// instead of drawing a rectangular slot border around it.
/// </summary>
internal sealed class SpriteOutline
{
    private struct Generated
    {
        internal Sprite Sprite;
        internal int Margin;
    }

    private const int GapPixels = 2;
    private const int MaxSpriteSize = 1024;

    private static readonly Dictionary<Sprite, Dictionary<int, Generated>> Cache =
        new Dictionary<Sprite, Dictionary<int, Generated>>();

    private static readonly List<Texture2D> GeneratedTextures = new List<Texture2D>();
    private static readonly Dictionary<Texture2D, Texture2D> ReadableTextures =
        new Dictionary<Texture2D, Texture2D>();

    private static bool warnedFallback;

    private readonly TreeNodeRender background;

    private GameObject outlineObject;
    private RectTransform outlineRect;
    private Image outlineImage;
    private Outline fallback;

    private Sprite cachedSprite;
    private int cachedThickness = -1;
    private bool visible;
    private Color color = Color.white;
    private float width = 3f;

    internal SpriteOutline(TreeNodeRender background)
    {
        this.background = background;
        CreateOutlineObject();
        Hide();
    }

    internal void SetStyle(Color value, float valueWidth)
    {
        color = value;
        width = Mathf.Clamp(valueWidth, 0.5f, 6f);
        if (visible)
        {
            Apply();
        }
    }

    internal void Draw()
    {
        if (background == null || background.image == null)
        {
            return;
        }

        Apply();
        visible = true;
    }

    private void Apply()
    {
        if (background == null || background.image == null || background.image.sprite == null)
        {
            UseFallback();
            return;
        }

        int thickness = Mathf.Clamp(Mathf.RoundToInt(width), 1, 6);
        if (cachedSprite != background.image.sprite || cachedThickness != thickness)
        {
            cachedSprite = background.image.sprite;
            cachedThickness = thickness;
        }

        Generated generated = GetGenerated(cachedSprite, thickness);
        if (generated.Sprite == null)
        {
            UseFallback();
            return;
        }

        EnsureOutlineObject();
        if (fallback != null)
        {
            fallback.enabled = false;
        }

        CopyLayout(generated.Margin);
        outlineImage.sprite = generated.Sprite;
        outlineImage.color = color;
        outlineImage.enabled = true;
        outlineObject.SetActive(true);
    }

    private void UseFallback()
    {
        if (!warnedFallback)
        {
            warnedFallback = true;
            ModEntry.WarnOnce("Could not generate a silhouette outline for an item sprite; using the fallback outline.");
        }

        if (outlineObject != null)
        {
            outlineObject.SetActive(false);
        }

        if (fallback == null)
        {
            fallback = background.gameObject.AddComponent<Outline>();
        }

        fallback.effectColor = color;
        fallback.effectDistance = new Vector2(width, -width);
        fallback.useGraphicAlpha = true;
        fallback.enabled = true;
    }

    private void CreateOutlineObject()
    {
        if (background == null)
        {
            return;
        }

        outlineObject = new GameObject("ItemSearchOutline", typeof(RectTransform), typeof(Image));
        outlineRect = outlineObject.GetComponent<RectTransform>();
        outlineRect.SetParent(background.rectTransform.parent, false);
        outlineRect.SetAsFirstSibling();

        outlineImage = outlineObject.GetComponent<Image>();
        outlineImage.raycastTarget = false;
        outlineImage.preserveAspect = false;
        outlineImage.type = Image.Type.Simple;
        outlineImage.enabled = false;
        outlineObject.SetActive(false);
    }

    private void EnsureOutlineObject()
    {
        if (outlineObject == null)
        {
            CreateOutlineObject();
        }
    }

    private void CopyLayout(int margin)
    {
        RectTransform source = background.rectTransform;
        Vector3 center = source.TransformPoint(source.rect.center);

        outlineRect.SetParent(source.parent, false);
        outlineRect.pivot = new Vector2(0.5f, 0.5f);
        outlineRect.localScale = source.localScale;
        outlineRect.localRotation = source.localRotation;
        outlineRect.position = center;

        Vector2 sourceSize = source.rect.size;
        outlineRect.sizeDelta = sourceSize + new Vector2(margin * 2, margin * 2);
        outlineRect.SetAsFirstSibling();
    }

    internal void Hide()
    {
        visible = false;
        if (outlineImage != null)
        {
            outlineImage.enabled = false;
        }

        if (outlineObject != null)
        {
            outlineObject.SetActive(false);
        }

        if (fallback != null)
        {
            fallback.enabled = false;
        }
    }

    internal void Dispose()
    {
        Hide();
        if (outlineObject != null)
        {
            UnityEngine.Object.Destroy(outlineObject);
            outlineObject = null;
        }

        if (fallback != null)
        {
            UnityEngine.Object.Destroy(fallback);
            fallback = null;
        }
    }

    internal static void ClearCache()
    {
        for (int i = 0; i < GeneratedTextures.Count; i++)
        {
            if (GeneratedTextures[i] != null)
            {
                UnityEngine.Object.Destroy(GeneratedTextures[i]);
            }
        }

        GeneratedTextures.Clear();
        Cache.Clear();
        foreach (Texture2D texture in ReadableTextures.Values)
        {
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
            }
        }

        ReadableTextures.Clear();
    }

    private static Generated GetGenerated(Sprite source, int thickness)
    {
        if (source == null || source.texture == null)
        {
            return default;
        }

        if (Cache.TryGetValue(source, out Dictionary<int, Generated> byThickness) &&
            byThickness.TryGetValue(thickness, out Generated cached))
        {
            return cached;
        }

        Color[] pixels = ReadPixels(source, out int width, out int height);
        if (pixels == null || width <= 0 || height <= 0)
        {
            return default;
        }

        int margin = GapPixels + thickness + 2;
        int textureWidth = width + (margin * 2);
        int textureHeight = height + (margin * 2);
        if (textureWidth > 2048 || textureHeight > 2048)
        {
            return default;
        }

        bool[] opaque = new bool[textureWidth * textureHeight];
        for (int y = 0; y < height; y++)
        {
            int sourceRow = y * width;
            int targetRow = (y + margin) * textureWidth + margin;
            for (int x = 0; x < width; x++)
            {
                opaque[targetRow + x] = pixels[sourceRow + x].a > 0.01f;
            }
        }

        int[] distance = ComputeDistance(
            opaque,
            textureWidth,
            textureHeight,
            GapPixels + thickness + 1);

        Color32[] output = new Color32[textureWidth * textureHeight];
        Color32 white = new Color32(255, 255, 255, 255);
        for (int i = 0; i < distance.Length; i++)
        {
            if (distance[i] > GapPixels && distance[i] <= GapPixels + thickness)
            {
                output[i] = white;
            }
        }

        Texture2D texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "ItemSearchOutline"
        };
        texture.SetPixels32(output);
        texture.Apply(false, false);
        GeneratedTextures.Add(texture);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, textureWidth, textureHeight),
            new Vector2(0.5f, 0.5f),
            source.pixelsPerUnit > 0f ? source.pixelsPerUnit : 100f,
            0,
            SpriteMeshType.FullRect);
        sprite.name = "ItemSearchOutlineSprite";

        Generated generated = new Generated
        {
            Sprite = sprite,
            Margin = margin
        };

        if (!Cache.TryGetValue(source, out byThickness))
        {
            byThickness = new Dictionary<int, Generated>();
            Cache.Add(source, byThickness);
        }

        byThickness[thickness] = generated;
        return generated;
    }

    private static Color[] ReadPixels(Sprite sprite, out int width, out int height)
    {
        width = 0;
        height = 0;

        Texture2D texture = sprite.texture;
        if (texture == null)
        {
            return null;
        }

        Rect rect = sprite.textureRect;
        width = Mathf.RoundToInt(rect.width);
        height = Mathf.RoundToInt(rect.height);
        if (width <= 0 || height <= 0 || width > MaxSpriteSize || height > MaxSpriteSize)
        {
            return null;
        }

        if (texture.isReadable)
        {
            try
            {
                return texture.GetPixels(
                    Mathf.RoundToInt(rect.x),
                    Mathf.RoundToInt(rect.y),
                    width,
                    height);
            }
            catch
            {
                // Fall through to the GPU copy.
            }
        }

        Texture2D readable = GetReadableTexture(texture);
        if (readable == null)
        {
            return null;
        }

        try
        {
            return readable.GetPixels(
                Mathf.RoundToInt(rect.x),
                Mathf.RoundToInt(rect.y),
                width,
                height);
        }
        catch
        {
            return null;
        }
    }

    private static Texture2D GetReadableTexture(Texture2D texture)
    {
        if (ReadableTextures.TryGetValue(texture, out Texture2D cached) && cached != null)
        {
            return cached;
        }

        RenderTexture temporary = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            temporary = RenderTexture.GetTemporary(
                texture.width,
                texture.height,
                0,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default);
            Graphics.Blit(texture, temporary);

            RenderTexture.active = temporary;
            Texture2D copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false)
            {
                name = "ItemSearchReadableTexture"
            };
            copy.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0);
            copy.Apply(false, false);
            ReadableTextures[texture] = copy;
            return copy;
        }
        catch
        {
            return null;
        }
        finally
        {
            RenderTexture.active = previous;
            if (temporary != null)
            {
                RenderTexture.ReleaseTemporary(temporary);
            }
        }
    }

    private static int[] ComputeDistance(
        bool[] opaque,
        int width,
        int height,
        int maxDistance)
    {
        int[] distance = new int[opaque.Length];
        for (int i = 0; i < distance.Length; i++)
        {
            distance[i] = -1;
        }

        Queue<int> queue = new Queue<int>();
        for (int i = 0; i < opaque.Length; i++)
        {
            if (opaque[i])
            {
                distance[i] = 0;
                queue.Enqueue(i);
            }
        }

        int[] offsetX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        int[] offsetY = { -1, -1, -1, 0, 0, 1, 1, 1 };

        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int currentDistance = distance[index];
            if (currentDistance >= maxDistance)
            {
                continue;
            }

            int x = index % width;
            int y = index / width;
            for (int i = 0; i < 8; i++)
            {
                int nx = x + offsetX[i];
                int ny = y + offsetY[i];
                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                {
                    continue;
                }

                int next = (ny * width) + nx;
                if (distance[next] >= 0)
                {
                    continue;
                }

                distance[next] = currentDistance + 1;
                queue.Enqueue(next);
            }
        }

        return distance;
    }
}
