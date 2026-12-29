using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Keep the source typeface and existing layout, with room around each SDF glyph.
[DefaultExecutionOrder(-100)]
public sealed class PanelSerifFont : MonoBehaviour
{
    [SerializeField] Font source;
    [SerializeField] TMP_FontAsset original;
    TMP_FontAsset font;

    void Awake()
    {
        if (!source || !original) return;
        font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA,
            2048, 2048, AtlasPopulationMode.Dynamic, true);
        if (!font) return;
        font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { original };
        foreach (var label in GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (label.font != original) continue;
            label.font = font;
            label.fontSharedMaterial = font.material;
        }
    }

    void OnDestroy()
    {
        if (!font) return;
        Destroy(font.material);
        foreach (var atlas in font.atlasTextures)
            if (atlas) Destroy(atlas);
        Destroy(font);
    }
}
