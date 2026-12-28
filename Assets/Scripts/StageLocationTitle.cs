using TMPro;
using UnityEngine;

/// <summary>シーンに配置した場所名UIを表示する。</summary>
public sealed class StageLocationTitle : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private float fadeInDuration = 0.35f;
    [SerializeField] private float visibleDuration = 2.1f;
    [SerializeField] private float fadeOutDuration = 0.7f;

    private bool pending, playing;
    private float elapsed;
    private string pendingTitle, pendingSubtitle;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (titleText == null || subtitleText == null)
        {
            var texts = GetComponentsInChildren<TextMeshProUGUI>(true);
            if (texts.Length > 0 && titleText == null) titleText = texts[0];
            if (texts.Length > 1 && subtitleText == null) subtitleText = texts[1];
        }
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }

    private void OnEnable() => GameOverlayPriority.Changed += OnOverlayChanged;

    private void OnDisable()
    {
        GameOverlayPriority.Changed -= OnOverlayChanged;
        pending = playing = false;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    public void Show(string title, string subtitle)
    {
        if (canvasGroup == null || titleText == null || subtitleText == null)
        {
            Debug.LogWarning("StageLocationTitle の CanvasGroup とテキストを設定してください。", this);
            return;
        }
        playing = false;
        canvasGroup.alpha = 0f;
        pendingTitle = title;
        pendingSubtitle = subtitle;
        pending = true;
        TryStart();
    }

    private void TryStart()
    {
        if (!pending || GameOverlayPriority.IsPaused || GameOverlayPriority.HasTutorial) return;
        pending = false;
        playing = true;
        elapsed = 0f;
        titleText.text = pendingTitle;
        subtitleText.text = pendingSubtitle;
        UpdateAlpha();
    }

    private void OnOverlayChanged()
    {
        // チュートリアルが始まった場合、表示中の場所名は終了する。
        if (GameOverlayPriority.HasTutorial && playing)
        {
            playing = false;
            canvasGroup.alpha = 0f;
        }
        if (GameOverlayPriority.IsPaused) canvasGroup.alpha = 0f;
        else if (playing) UpdateAlpha();
        TryStart();
    }

    private void Update()
    {
        if (GameOverlayPriority.IsPaused || GameOverlayPriority.HasTutorial) return;
        TryStart();
        if (!playing) return;
        elapsed += Time.unscaledDeltaTime;
        UpdateAlpha();
    }

    private void UpdateAlpha()
    {
        float fadeIn = Mathf.Max(0f, fadeInDuration);
        float visible = Mathf.Max(0f, visibleDuration);
        float fadeOut = Mathf.Max(0f, fadeOutDuration);
        if (elapsed >= fadeIn + visible + fadeOut)
        {
            playing = false;
            canvasGroup.alpha = 0f;
        }
        else if (elapsed < fadeIn) canvasGroup.alpha = elapsed / fadeIn;
        else if (elapsed < fadeIn + visible) canvasGroup.alpha = 1f;
        else canvasGroup.alpha = fadeOut > 0f ? 1f - (elapsed - fadeIn - visible) / fadeOut : 0f;
    }
}
