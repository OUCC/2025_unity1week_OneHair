using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>カットシーンの長押し表示を作る。</summary>
public static class CutsceneSkipStyle
{
    private static Sprite rounded;
    private static readonly Color Rim = Rgb(0xa68e60);
    private static readonly Color Surface = Rgb(0x202d26);
    private static readonly Color Gold = Rgb(0xecd6a4);
    private static readonly Color Pale = Rgb(0xfff0cb);

    private static Color Rgb(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

    public static Image Build(RectTransform root, TMP_FontAsset font, bool touch)
    {
        foreach (Transform child in root) child.gameObject.SetActive(false);
        root.anchorMin = root.anchorMax = new Vector2(0, 0);
        root.pivot = new Vector2(0, 0);
        root.sizeDelta = new Vector2(touch ? 420 : 350, touch ? 110 : 88);
        var hit = root.GetComponent<Image>();
        if (hit == null) hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        hit.raycastTarget = touch;

        var size = root.sizeDelta;
        var center = size / 2;
        Shape(root, "Shadow", size + new Vector2(8, 8), center + new Vector2(0, -4), Rgb(0x111a15));
        Shape(root, "Gold rim", size, center, Rim);
        Shape(root, "Surface", size - new Vector2(4, 4), center, Surface);
        Shape(root, "Inset rim", size - new Vector2(16, 16), center, Rgb(0x645d45));
        Shape(root, "Inset surface", size - new Vector2(18, 18), center, Surface);

        float cy = size.y * .57f;
        Shape(root, "Key rim", new Vector2(touch ? 88 : 54, 46), new Vector2(38 + (touch ? 17 : 0), cy), Rim);
        Shape(root, "Key face", new Vector2(touch ? 84 : 50, 42), new Vector2(38 + (touch ? 17 : 0), cy), Rgb(0x16221b));
        Label(root, touch ? "長押し" : "S", font, touch ? 20 : 28, Gold,
            new Vector2(touch ? 88 : 54, 44), new Vector2(38 + (touch ? 17 : 0), cy));
        Label(root, "スキップ", font, touch ? 30 : 27, Pale,
            new Vector2(size.x - (touch ? 138 : 110), 44), new Vector2((size.x + (touch ? 108 : 84)) / 2, cy));
        var track = new Vector2(size.x - 38, 7);
        Shape(root, "Progress track", track, new Vector2(center.x, 17), Rgb(0x111b15));
        var fill = Shape(root, "Hold progress", track - new Vector2(4, 2), new Vector2(center.x, 17), Gold);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 0;
        return fill;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        return r;
    }

    private static Image Shape(Transform parent, string name, Vector2 size, Vector2 pos, Color color)
    {
        var image = Rect(parent, name, size, pos).gameObject.AddComponent<Image>();
        image.sprite = Rounded();
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Label(Transform parent, string value, TMP_FontAsset font, float size,
        Color color, Vector2 dimensions, Vector2 pos)
    {
        var label = Rect(parent, value, dimensions, pos).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private static Sprite Rounded()
    {
        if (rounded != null) return rounded;
        const int n = 48;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.DontSave;
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x + .5f - n / 2f) - 12);
            float dy = Mathf.Max(0, Mathf.Abs(y + .5f - n / 2f) - 12);
            byte a = (byte)(255 * Mathf.Clamp01(12.5f - Mathf.Sqrt(dx * dx + dy * dy)));
            pixels[y * n + x] = new Color32(255, 255, 255, a);
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
        rounded.hideFlags = HideFlags.DontSave;
        return rounded;
    }
}
