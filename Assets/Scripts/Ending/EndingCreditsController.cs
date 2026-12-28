using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>スタッフロールとクリア結果を表示する。</summary>
public sealed class EndingCreditsController : MonoBehaviour
{
    [SerializeField] private RectTransform creditsContent;
    [SerializeField] private RectTransform viewport;
    [SerializeField] private float scrollSpeed = 190f;
    [SerializeField] private GameObject endLabel;
    [SerializeField] private Button returnToTitleButton;
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private TextMeshProUGUI resultText;

    [SerializeField] private TMP_FontAsset serifFont;

    public event Action Completed;
    private bool scrolling;
    private bool completed;
    private RectTransform panel;
    private CanvasGroup panelGroup;
    private TextMeshProUGUI timeValue, difficultyValue, hairValue, lostHairsValue, grapplesValue;
    private Coroutine reveal;
    private const float DesignScale = 1.92f;
    private static readonly Color Gold = Rgb(0xecd6a4);
    private static readonly Color Pale = Rgb(0xfff0cb);
    private static readonly Color Rim = Rgb(0xa68e60);
    private static readonly Color MutedRim = Rgb(0x645d45);
    private static Sprite rounded;

    private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    private void Awake()
    {
        if (serifFont != null && endLabel != null && endLabel.transform.parent != null)
            foreach (var label in endLabel.transform.parent.GetComponentsInChildren<TMP_Text>(true))
                label.font = serifFont;
        if (endLabel != null) endLabel.SetActive(false);
        if (resultText != null) resultText.gameObject.SetActive(false);
        if (returnToTitleButton != null)
        {
            returnToTitleButton.gameObject.SetActive(false);
            returnToTitleButton.onClick.AddListener(ReturnToTitle);
        }
        if (viewport != null)
        {
            // 地球と金髪を左側に残し、スタッフ名を右側の列に表示する。
            viewport.anchorMin = new Vector2(.53f, .05f);
            viewport.anchorMax = new Vector2(.96f, .95f);
            viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            viewport.gameObject.SetActive(false);
        }
    }

    public void StartCredits()
    {
        if (creditsContent == null || viewport == null) return;
        completed = false;
        viewport.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        creditsContent.anchoredPosition = new Vector2(creditsContent.anchoredPosition.x, -creditsContent.rect.height);
        scrolling = true;
    }

    private void Update()
    {
        if (!scrolling || completed) return;
        creditsContent.anchoredPosition += Vector2.up * (scrollSpeed * Time.unscaledDeltaTime);
        var contentCorners = new Vector3[4];
        var viewportCorners = new Vector3[4];
        creditsContent.GetWorldCorners(contentCorners);
        viewport.GetWorldCorners(viewportCorners);
        if (contentCorners[0].y > viewportCorners[1].y) CompleteCredits();
    }

    public void SkipToEnd() => CompleteCredits();

    private void CompleteCredits()
    {
        if (completed) return;
        completed = true;
        scrolling = false;
        if (viewport != null) viewport.gameObject.SetActive(false);
        BuildPanel();
        if (panel == null) return;
        timeValue.text = RunSummary.FormatTime(RunSummary.TotalSeconds);
        difficultyValue.text = RunSummary.DifficultyName;
        hairValue.text = RunSummary.HairResult;
        lostHairsValue.text = $"{RunSummary.LostHairs:#,0}本";
        grapplesValue.text = $"{RunSummary.Grapples:#,0}回";
        panel.gameObject.SetActive(true);
        if (reveal != null) StopCoroutine(reveal);
        reveal = StartCoroutine(Reveal());
        Completed?.Invoke();
    }

    private void BuildPanel()
    {
        if (panel != null || endLabel == null || endLabel.transform.parent == null) return;
        var template = creditsContent != null ? creditsContent.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        var font = serifFont != null ? serifFont : (template != null ? template.font : null);
        panel = Rect("Clear results", endLabel.transform.parent, new Vector2(430, 442) * DesignScale, Vector2.zero);
        panel.anchorMin = panel.anchorMax = new Vector2(.763f, .496f);
        panelGroup = panel.gameObject.AddComponent<CanvasGroup>();

        // 素材画像の縁に含まれる白いマットを避け、単色の透過形状で描画する。
        Rounded("Shadow outer", panel, -5, -1, 440, 453, new Color32(10, 16, 12, 45));
        Rounded("Shadow inner", panel, -2, 1, 434, 448, new Color32(10, 16, 12, 100));
        Rounded("Surface rim", panel, 0, 0, 430, 442, Rim);
        Rounded("Surface", panel, 2, 2, 426, 438, Rgb(0x202d26));
        Rounded("Inner rim", panel, 8, 8, 414, 426, MutedRim);
        Rounded("Inner surface", panel, 9, 9, 412, 424, Rgb(0x202d26));
        foreach (var x in new[] { 16f, 408f })
        foreach (var y in new[] { 16f, 420f })
            Rounded("Corner stud", panel, x, y, 6, 6, Rim);

        DesignText("Chapter", panel, "GAME CLEAR", 13, Gold, 45, 37, 340, 22, font, TextAlignmentOptions.Center, 3);
        var title = DesignText("End title", panel, "END", 50, Pale, 45, 59, 340, 58,
            serifFont != null ? serifFont : font, TextAlignmentOptions.Center, 6);
        title.fontStyle = FontStyles.Bold;
        Fill(DesignRect("Divider left", panel, 147, 125, 58, 1), Rim);
        Fill(DesignRect("Divider right", panel, 225, 125, 58, 1), Rim);
        Diamond("Divider jewel", panel, 211, 122, 8, Rim);

        Rounded("Results rim", panel, 48, 148, 334, 172, MutedRim);
        Rounded("Results surface", panel, 49, 149, 332, 170, Rgb(0x16221b));
        timeValue = Row("総プレイ時間", 0, font);
        difficultyValue = Row("難易度", 1, font);
        hairValue = Row("黄金の髪", 2, font);
        lostHairsValue = Row("抜けた髪の本数", 3, font);
        grapplesValue = Row("髪を刺した回数", 4, font);

        if (returnToTitleButton != null)
        {
            var buttonRect = (RectTransform)returnToTitleButton.transform;
            buttonRect.SetParent(panel, false);
            SetDesignRect(buttonRect, 89, 338, 252, 60);
            var image = returnToTitleButton.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = RoundedSprite();
                image.type = Image.Type.Sliced;
                image.color = Rgb(0x513519);
            }
            // 既存のボタンとクリック処理を維持し、装飾を差し替える。
            foreach (Transform child in buttonRect) child.gameObject.SetActive(false);
            Rounded("Button rim", buttonRect, 0, 0, 252, 56, Rgb(0x775026));
            Rounded("Button face", buttonRect, 2, 2, 248, 52, Gold);
            Rounded("Button inset rim", buttonRect, 5, 5, 242, 46, Rgb(0x94672d));
            Rounded("Button inset face", buttonRect, 6, 6, 240, 44, Gold);
            Diamond("Button jewel", buttonRect, 15, 24, 8, Rgb(0x775026));
            var label = DesignText("Title label", buttonRect, "タイトルへ", 21, Rgb(0x35230f),
                32, 4, 172, 48, serifFont != null ? serifFont : font, TextAlignmentOptions.Center, 2);
            label.fontStyle = FontStyles.Bold;
            Rounded("Arrow box", buttonRect, 211, 13, 30, 30, Rgb(0x5c3d20));
            DesignText("Arrow", buttonRect, "›", 24, Pale, 211, 11, 30, 32, font, TextAlignmentOptions.Center);
            returnToTitleButton.gameObject.SetActive(true);
        }
        endLabel.SetActive(false);
        if (resultText != null) resultText.gameObject.SetActive(false);
    }

    private TextMeshProUGUI Row(string caption, int index, TMP_FontAsset font)
    {
        float y = 149 + 34 * index;
        DesignText(caption, panel, caption, 16, Gold, 65, y, 155, 34, font, TextAlignmentOptions.Left);
        var value = DesignText(caption + " value", panel, "", 19, Pale, 218, y, 147, 34, font, TextAlignmentOptions.Right);
        if (index < 4) Fill(DesignRect("Row rule", panel, 61, y + 33, 308, 1), Rgb(0x5d5944));
        return value;
    }

    private static void SetDesignRect(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(w, h) * DesignScale;
        var parent = (RectTransform)rect.parent;
        rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2) * DesignScale
            + new Vector2(-parent.sizeDelta.x / 2, parent.sizeDelta.y / 2);
    }

    private static RectTransform DesignRect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = Rect(name, parent, Vector2.zero, Vector2.zero);
        SetDesignRect(rect, x, y, w, h);
        return rect;
    }

    private static void Art(string name, Transform parent, float x, float y, float w, float h, Sprite sprite, Color color)
    {
        var image = DesignRect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
    }

    private static void Rounded(string name, Transform parent, float x, float y, float w, float h, Color color)
        => Art(name, parent, x, y, w, h, RoundedSprite(), color);

    private static void Diamond(string name, Transform parent, float x, float y, float size, Color color)
    {
        var rect = DesignRect(name, parent, x, y, size, size);
        Fill(rect, color);
        rect.localRotation = Quaternion.Euler(0, 0, 45);
    }

    private static Sprite RoundedSprite()
    {
        if (rounded != null) return rounded;
        const int n = 64;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
        texture.name = "Ending rounded corners";
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x + .5f - n / 2f) - 16);
            float dy = Mathf.Max(0, Mathf.Abs(y + .5f - n / 2f) - 16);
            byte alpha = (byte)(255 * Mathf.Clamp01(16.5f - Mathf.Sqrt(dx * dx + dy * dy)));
            pixels[y * n + x] = new Color32(255, 255, 255, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        rounded = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        return rounded;
    }

    private static TextMeshProUGUI DesignText(string name, Transform parent, string content, float size,
        Color color, float x, float y, float w, float h, TMP_FontAsset font, TextAlignmentOptions alignment, float spacing = 0)
    {
        var text = DesignRect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = size * DesignScale;
        text.color = color;
        text.alignment = alignment;
        text.characterSpacing = spacing;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = pos;
        return rect;
    }

    private static void Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static TextMeshProUGUI Text(string name, Transform parent, string content, float size,
        Color color, Vector2 dimensions, Vector2 pos, TMP_FontAsset font)
    {
        var text = Rect(name, parent, dimensions, pos).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private IEnumerator Reveal()
    {
        float elapsed = 0f;
        while (elapsed < .65f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .65f));
            panelGroup.alpha = t;
            panel.localScale = Vector3.one * Mathf.Lerp(.96f, 1f, t);
            yield return null;
        }
        panelGroup.alpha = 1f;
        panel.localScale = Vector3.one;
    }

    public void ReturnToTitle()
    {
        Time.timeScale = 1f;
        SceneTransition.Load(titleSceneName);
    }
}
