using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class SwitchPulse : MonoBehaviour
{
    static Sprite lensSprite;
    SpriteRenderer lens;
    bool pressed;

    void Awake() => EnsureLens();

    public void SetPressed(bool value)
    {
        pressed = value;
        EnsureLens();
        ApplyColor(1);
    }

    void EnsureLens()
    {
        if (lens) return;
        var housing = GetComponent<SpriteRenderer>();
        if (!housing || !housing.sprite) return;
        if (!lensSprite)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Switch lens";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2 - 1;
                float v = (y + .5f) / size * 2 - 1;
                float r = Mathf.Sqrt(u * u + v * v);
                float alpha = 1 - Mathf.Clamp01((r - .94f) / .06f);
                float highlight = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(u, v), new Vector2(-.3f, .4f)) * 2);
                float light = Mathf.Clamp01(.72f + v * .16f - r * .12f + highlight * .4f);
                pixels[y * size + x] = new Color(light, light, light, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            lensSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }
        var child = new GameObject("Switch indicator");
        child.transform.SetParent(transform, false);
        var bounds = housing.sprite.bounds;
        child.transform.localPosition = new Vector3(bounds.center.x, bounds.center.y, 0);
        child.transform.localScale = new Vector3(bounds.size.x * .34f, bounds.size.y * .34f, 1);
        lens = child.AddComponent<SpriteRenderer>();
        lens.sprite = lensSprite;
        lens.sortingLayerID = housing.sortingLayerID;
        lens.sortingOrder = housing.sortingOrder + 1;
        ApplyColor(1);
    }

    void Update()
    {
        if (!lens) return;
        float pulse = .88f + .12f * Mathf.Pow(.5f + .5f * Mathf.Sin(Time.time * 7), 4);
        ApplyColor(pulse);
    }

    void ApplyColor(float brightness)
    {
        if (!lens) return;
        Color color = pressed ? new Color(.22f, 1, .32f) : new Color(1, .16f, .10f);
        lens.color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1);
    }
}
