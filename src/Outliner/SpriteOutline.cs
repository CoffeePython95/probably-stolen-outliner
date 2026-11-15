using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Outliner;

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

    private const int GapPixels = 1;
    internal static int MaxPreviewMargin => GapPixels + 3 + 2;
    private const int MaxSpriteSize = 1024;

    // Combined key: (extraGap << 8) | thickness.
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

    private readonly List<RectTransform> badgeRects = new List<RectTransform>();
    private Sprite cachedSprite;
    private int cachedThickness = -1;
    private int cachedExtraGap = -1;
    private Texture2D maskedTexture;
    private Sprite maskedSprite;
    private Texture2D maskedBase;
    private int maskedHash;
    private int extraGap;
    private bool visible;
    private Color color = Color.white;
    private float width = 3f;

    internal bool Visible => visible;

    internal SpriteOutline(TreeNodeRender background, int extraGap = 0)
    {
        this.background = background;
        this.extraGap = Mathf.Clamp(extraGap, 0, 24);
        CreateOutlineObject();
        Hide();
    }

    internal void SetStyle(Color value, float valueWidth)
    {
        color = value;
        width = Mathf.Clamp(valueWidth, 0.5f, 3f);
        if (visible)
        {
            Apply();
        }
    }

    internal void SetExtraGap(int value)
    {
        value = Mathf.Clamp(value, 0, 24);
        if (extraGap == value)
        {
            return;
        }

        extraGap = value;
        if (visible)
        {
            Apply();
        }
    }

    internal void Draw()
    {
        Draw(null);
    }

    internal void Draw(List<RectTransform> badges)
    {
        badgeRects.Clear();
        if (badges != null)
        {
            for (int i = 0; i < badges.Count; i++)
            {
                if (badges[i] != null)
                {
                    badgeRects.Add(badges[i]);
                }
            }
        }

        if (background == null || background.image == null)
        {
            return;
        }

        bool wasVisible = visible;
        Apply();
        visible = true;
        if (!wasVisible && outlineObject != null && outlineObject.activeSelf &&
            outlineRect != null)
        {
            // Bring a newly shown ring above item art, but do not reorder it on
            // every refresh; repeated reordering is what made touching rings
            // flip their draw order.
            outlineRect.SetAsLastSibling();
        }
    }

    private void Apply()
    {
        if (background == null || background.image == null || background.image.sprite == null)
        {
            UseFallback();
            return;
        }

        int thickness = Mathf.Clamp(Mathf.RoundToInt(width), 1, 3);
        if (cachedSprite != background.image.sprite || cachedThickness != thickness ||
            cachedExtraGap != extraGap)
        {
            cachedSprite = background.image.sprite;
            cachedThickness = thickness;
            cachedExtraGap = extraGap;
        }

        Generated generated = GetGenerated(cachedSprite, thickness, extraGap);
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
        outlineImage.sprite = GetDisplaySprite(generated.Sprite);
        outlineImage.color = color;
        outlineImage.enabled = true;
        outlineObject.SetActive(true);
    }

    private Sprite GetDisplaySprite(Sprite source)
    {
        if (source == null || source.texture == null || badgeRects.Count == 0 ||
            outlineRect == null)
        {
            DestroyMaskedSprite();
            return source;
        }

        Texture2D texture = source.texture;
        int textureWidth = texture.width;
        int textureHeight = texture.height;
        Rect localRect = outlineRect.rect;
        if (textureWidth <= 0 || textureHeight <= 0 ||
            localRect.width <= 0.01f || localRect.height <= 0.01f)
        {
            DestroyMaskedSprite();
            return source;
        }

        List<Rect> holes = new List<Rect>(badgeRects.Count);
        Vector3[] corners = new Vector3[4];
        float scaleX = textureWidth / localRect.width;
        float scaleY = textureHeight / localRect.height;
        for (int i = 0; i < badgeRects.Count; i++)
        {
            RectTransform badge = badgeRects[i];
            if (badge == null || !badge.gameObject.activeInHierarchy)
            {
                continue;
            }

            badge.GetWorldCorners(corners);
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int c = 0; c < corners.Length; c++)
            {
                Vector3 local = outlineRect.InverseTransformPoint(corners[c]);
                if (local.x < minX)
                {
                    minX = local.x;
                }

                if (local.y < minY)
                {
                    minY = local.y;
                }

                if (local.x > maxX)
                {
                    maxX = local.x;
                }

                if (local.y > maxY)
                {
                    maxY = local.y;
                }
            }

            if (maxX <= minX || maxY <= minY ||
                maxX < localRect.xMin - 1f || minX > localRect.xMax + 1f ||
                maxY < localRect.yMin - 1f || minY > localRect.yMax + 1f)
            {
                continue;
            }

            Image badgeImage = badge.GetComponent<Image>();
            Vector4 opaque = OutlineIconBounds.GetNormalized(badgeImage);
            float badgeWidth = maxX - minX;
            float badgeHeight = maxY - minY;
            float opaqueMinX = minX + (badgeWidth * opaque.x);
            float opaqueMinY = minY + (badgeHeight * opaque.y);
            float opaqueMaxX = minX + (badgeWidth * opaque.z);
            float opaqueMaxY = minY + (badgeHeight * opaque.w);
            minX = opaqueMinX;
            minY = opaqueMinY;
            maxX = opaqueMaxX;
            maxY = opaqueMaxY;

            int xMin = Mathf.Clamp(
                Mathf.FloorToInt((minX - localRect.xMin - 1f) * scaleX),
                0,
                textureWidth - 1);
            int xMax = Mathf.Clamp(
                Mathf.CeilToInt((maxX - localRect.xMin + 1f) * scaleX),
                0,
                textureWidth - 1);
            int yMin = Mathf.Clamp(
                Mathf.FloorToInt((minY - localRect.yMin - 1f) * scaleY),
                0,
                textureHeight - 1);
            int yMax = Mathf.Clamp(
                Mathf.CeilToInt((maxY - localRect.yMin + 1f) * scaleY),
                0,
                textureHeight - 1);
            if (xMax >= xMin && yMax >= yMin)
            {
                holes.Add(Rect.MinMaxRect(xMin, yMin, xMax, yMax));
            }
        }

        if (holes.Count == 0)
        {
            DestroyMaskedSprite();
            return source;
        }

        int hash = HashHoles(holes);
        if (maskedSprite != null && maskedBase == texture && maskedHash == hash)
        {
            return maskedSprite;
        }

        DestroyMaskedSprite();
        Color32[] pixels = texture.GetPixels32();
        for (int h = 0; h < holes.Count; h++)
        {
            Rect hole = holes[h];
            int left = Mathf.Clamp(Mathf.FloorToInt(hole.xMin), 0, textureWidth - 1);
            int right = Mathf.Clamp(Mathf.CeilToInt(hole.xMax), 0, textureWidth - 1);
            int bottom = Mathf.Clamp(Mathf.FloorToInt(hole.yMin), 0, textureHeight - 1);
            int top = Mathf.Clamp(Mathf.CeilToInt(hole.yMax), 0, textureHeight - 1);
            for (int y = bottom; y <= top; y++)
            {
                int row = y * textureWidth;
                for (int x = left; x <= right; x++)
                {
                    pixels[row + x] = new Color32(0, 0, 0, 0);
                }
            }
        }

        maskedTexture = new Texture2D(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false)
        {
            name = "OutlinerMaskedOutline",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        maskedTexture.SetPixels32(pixels);
        maskedTexture.Apply(false, false);

        maskedSprite = Sprite.Create(
            maskedTexture,
            new Rect(0f, 0f, textureWidth, textureHeight),
            new Vector2(0.5f, 0.5f),
            source.pixelsPerUnit > 0f ? source.pixelsPerUnit : 100f,
            0,
            SpriteMeshType.FullRect);
        maskedSprite.name = "OutlinerMaskedOutlineSprite";
        maskedBase = texture;
        maskedHash = hash;
        return maskedSprite;
    }

    private static int HashHoles(List<Rect> holes)
    {
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < holes.Count; i++)
            {
                Rect hole = holes[i];
                hash = (hash * 31) + Mathf.RoundToInt(hole.xMin * 10f);
                hash = (hash * 31) + Mathf.RoundToInt(hole.yMin * 10f);
                hash = (hash * 31) + Mathf.RoundToInt(hole.width * 10f);
                hash = (hash * 31) + Mathf.RoundToInt(hole.height * 10f);
            }

            return hash;
        }
    }

    private void DestroyMaskedSprite()
    {
        if (maskedSprite != null)
        {
            UnityEngine.Object.Destroy(maskedSprite);
            maskedSprite = null;
        }

        if (maskedTexture != null)
        {
            UnityEngine.Object.Destroy(maskedTexture);
            maskedTexture = null;
        }

        maskedBase = null;
        maskedHash = 0;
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

        outlineObject = new GameObject("OutlinerOutline", typeof(RectTransform), typeof(Image));
        outlineRect = outlineObject.GetComponent<RectTransform>();
        outlineRect.SetParent(background.rectTransform.parent, false);
        outlineRect.SetAsLastSibling();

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

        PixelWindow window = background.FindParentWindow();
        RectTransform target = window != null && window.handler != null
            ? window.handler.rectTransform
            : null;

        if (target == null)
        {
            // Fallback: use the source hierarchy if the parent window could
            // not be resolved.
            target = source.parent as RectTransform;
        }

        if (target == null)
        {
            return;
        }

        // Keep the outline inside its own window, above that window's items
        // but below other windows. This makes overlapping windows clip/hide
        // the outline naturally and makes the outline follow window drags.
        if (outlineRect.parent != target)
        {
            outlineRect.SetParent(target, false);
            outlineRect.SetAsLastSibling();
        }

        outlineRect.pivot = new Vector2(0.5f, 0.5f);
        outlineRect.position = center;
        outlineRect.rotation = source.rotation;
        Vector3 sourceScale = source.lossyScale;
        Vector3 targetScale = target.lossyScale;
        outlineRect.localScale = new Vector3(
            targetScale.x != 0f ? sourceScale.x / targetScale.x : 1f,
            targetScale.y != 0f ? sourceScale.y / targetScale.y : 1f,
            targetScale.z != 0f ? sourceScale.z / targetScale.z : 1f);

        Vector2 sourceSize = source.rect.size;
        outlineRect.sizeDelta = sourceSize + new Vector2(margin * 2, margin * 2);
    }

    internal void BringToFront()
    {
        if (outlineRect != null && outlineObject != null && outlineObject.activeSelf)
        {
            outlineRect.SetAsLastSibling();
        }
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
        DestroyMaskedSprite();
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

    internal static Sprite GetGeneratedPreview(Sprite source, int thickness, out int margin)
    {
        Generated generated = GetGenerated(source, Mathf.Clamp(thickness, 1, 3), 0);
        margin = generated.Margin;
        return generated.Sprite;
    }

    private static Generated GetGenerated(Sprite source, int thickness, int extraGap)
    {
        if (source == null || source.texture == null)
        {
            return default;
        }

        int cacheKey = (extraGap << 8) | thickness;
        if (Cache.TryGetValue(source, out Dictionary<int, Generated> byKey) &&
            byKey.TryGetValue(cacheKey, out Generated cached))
        {
            return cached;
        }

        Color[] pixels = ReadPixels(source, out int width, out int height);
        if (pixels == null || width <= 0 || height <= 0)
        {
            return default;
        }

        int margin = GapPixels + extraGap + thickness + 2;
        int textureWidth = width + (margin * 2);
        int textureHeight = height + (margin * 2);
        if (textureWidth > 2048 || textureHeight > 2048)
        {
            return default;
        }

        bool[] sourceMask = BuildOpaqueMask(pixels, width, height);
        bool[] opaque = new bool[textureWidth * textureHeight];
        for (int y = 0; y < height; y++)
        {
            int sourceRow = y * width;
            int targetRow = (y + margin) * textureWidth + margin;
            for (int x = 0; x < width; x++)
            {
                opaque[targetRow + x] = sourceMask[sourceRow + x];
            }
        }

        int ringStart = GapPixels + extraGap;
        int[] distance = ComputeDistance(
            opaque,
            textureWidth,
            textureHeight,
            ringStart + thickness + 1);

        Color32[] output = new Color32[textureWidth * textureHeight];
        Color32 white = new Color32(255, 255, 255, 255);
        for (int i = 0; i < distance.Length; i++)
        {
            if (distance[i] > ringStart && distance[i] <= ringStart + thickness)
            {
                output[i] = white;
            }
        }

        Texture2D texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "OutlinerOutline"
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
        sprite.name = "OutlinerOutlineSprite";

        Generated generated = new Generated
        {
            Sprite = sprite,
            Margin = margin
        };

        if (!Cache.TryGetValue(source, out byKey))
        {
            byKey = new Dictionary<int, Generated>();
            Cache.Add(source, byKey);
        }

        byKey[cacheKey] = generated;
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
                name = "OutlinerReadableTexture"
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

    private static bool[] BuildOpaqueMask(Color[] pixels, int width, int height)
    {
        int count = width * height;
        bool[] alphaMask = new bool[count];
        for (int i = 0; i < count; i++)
        {
            alphaMask[i] = pixels[i].a > 0.01f;
        }

        if (width < 3 || height < 3)
        {
            return alphaMask;
        }

        int borderPixels = 0;
        int opaqueBorderPixels = 0;
        for (int x = 0; x < width; x++)
        {
            CountBorder(alphaMask, x, borderPixels++, ref opaqueBorderPixels);
            if (height > 1)
            {
                CountBorder(alphaMask, ((height - 1) * width) + x, borderPixels++, ref opaqueBorderPixels);
            }
        }

        for (int y = 1; y < height - 1; y++)
        {
            CountBorder(alphaMask, y * width, borderPixels++, ref opaqueBorderPixels);
            CountBorder(alphaMask, (y * width) + width - 1, borderPixels++, ref opaqueBorderPixels);
        }

        if (opaqueBorderPixels < borderPixels * 0.8f)
        {
            return alphaMask;
        }

        Color c0 = pixels[0];
        Color c1 = pixels[width - 1];
        Color c2 = pixels[(height - 1) * width];
        Color c3 = pixels[((height - 1) * width) + width - 1];
        if (!Similar(c0, c1) || !Similar(c0, c2) || !Similar(c0, c3))
        {
            return alphaMask;
        }

        Color reference = (c0 + c1 + c2 + c3) * 0.25f;
        bool[] background = new bool[count];
        Queue<int> queue = new Queue<int>();

        for (int x = 0; x < width; x++)
        {
            SeedBackground(pixels, background, queue, x, reference);
            SeedBackground(pixels, background, queue, ((height - 1) * width) + x, reference);
        }

        for (int y = 1; y < height - 1; y++)
        {
            SeedBackground(pixels, background, queue, y * width, reference);
            SeedBackground(pixels, background, queue, (y * width) + width - 1, reference);
        }

        int[] offsetX = { -1, 1, 0, 0 };
        int[] offsetY = { 0, 0, -1, 1 };
        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % width;
            int y = index / width;
            for (int i = 0; i < 4; i++)
            {
                int nx = x + offsetX[i];
                int ny = y + offsetY[i];
                if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                {
                    continue;
                }

                int next = (ny * width) + nx;
                if (background[next] || !alphaMask[next])
                {
                    continue;
                }

                if (!Similar(pixels[next], reference))
                {
                    continue;
                }

                background[next] = true;
                queue.Enqueue(next);
            }
        }

        int remaining = 0;
        for (int i = 0; i < count; i++)
        {
            if (alphaMask[i] && !background[i])
            {
                remaining++;
            }
        }

        if (remaining < count / 20)
        {
            return alphaMask;
        }

        bool[] result = new bool[count];
        for (int i = 0; i < count; i++)
        {
            result[i] = alphaMask[i] && !background[i];
        }

        return result;
    }

    private static void CountBorder(bool[] mask, int index, int borderIndex, ref int opaqueBorderPixels)
    {
        if (mask[index])
        {
            opaqueBorderPixels++;
        }
    }

    private static void SeedBackground(
        Color[] pixels,
        bool[] background,
        Queue<int> queue,
        int index,
        Color reference)
    {
        if (background[index] || pixels[index].a <= 0.01f || !Similar(pixels[index], reference))
        {
            return;
        }

        background[index] = true;
        queue.Enqueue(index);
    }

    private static bool Similar(Color first, Color second)
    {
        return Mathf.Abs(first.r - second.r) <= 0.12f &&
               Mathf.Abs(first.g - second.g) <= 0.12f &&
               Mathf.Abs(first.b - second.b) <= 0.12f;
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
