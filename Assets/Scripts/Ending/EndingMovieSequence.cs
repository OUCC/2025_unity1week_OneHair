using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>本編から無音のループ映像へクロスフェードし、スタッフロールを表示する。</summary>
public sealed class EndingMovieSequence : MonoBehaviour
{
    [SerializeField] private VideoPlayer player;
    [SerializeField] private RawImage movieImage;
    [SerializeField] private GameObject stillBackground;
    [SerializeField] private GameObject movieSurface;
    [SerializeField] private EndingCreditsController credits;
    [SerializeField] private CutSceneController skipController;
    [SerializeField] private VideoClip loopMovie;
    [SerializeField] private Texture2D spaceBackground;
    [SerializeField] private AudioClip endingBgm;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.5f;
    [SerializeField, Range(.1f, 1f)] private float loopPlaybackSpeed = .25f;
    [SerializeField, Range(1f, 1.6f)] private float loopZoom = 1.1f;
    [SerializeField, Range(-.25f, .25f)] private float loopHairOffsetX = -.14f;
    [SerializeField, Range(-.15f, .15f)] private float loopHairOffsetY = 0f;
    [SerializeField, Min(.1f)] private float crossfadeSeconds = .65f;
    [SerializeField, Range(0f, .2f)] private float letterboxHeight = .095f;
    [SerializeField, Min(0f)] private float stillHoldSeconds = .25f;
    [SerializeField, Min(0f)] private float creditsAdvanceSeconds = 3f;
    [SerializeField, Range(0f, 1f)] private float movieVolume = 1f;

    private VideoPlayer loopPlayer;
    private RawImage loopImage, loopUnderlay, mainImage;
    private RenderTexture target, loopTarget, frozenTarget;
    private Material slideMaterial, loopMaterial;
    private AudioSource movieAudio;
    private AudioSource bgmAudio;
    private Coroutine routine;
    private bool finished, mainEnded, creditsStarted;
    private string mainError;
    private RectTransform topMatte, bottomMatte;
    private int matteWidth, matteHeight;

    private void Start()
    {
        if (credits != null) credits.Completed += OnCreditsCompleted;
        routine = StartCoroutine(PlaySequence());
    }

    private void StartEndingBgm()
    {
        if (endingBgm == null || bgmAudio != null) return;
        var musicObject = new GameObject("Ending BGM");
        musicObject.transform.SetParent(transform, false);
        bgmAudio = musicObject.AddComponent<AudioSource>();
        bgmAudio.playOnAwake = false;
        bgmAudio.spatialBlend = 0f;
        bgmAudio.loop = true;
        bgmAudio.clip = endingBgm;
        GameAudioSettings.Register(bgmAudio, GameAudioChannel.Music, bgmVolume);
        GameAudioSettings.SetSourceGain(bgmAudio, 0f);
        bgmAudio.Play();
        StartCoroutine(FadeInBgm());
    }

    private IEnumerator FadeInBgm()
    {
        float elapsed = 0f;
        const float duration = 1.2f;
        while (elapsed < duration && bgmAudio != null)
        {
            elapsed += Time.unscaledDeltaTime;
            GameAudioSettings.SetSourceGain(bgmAudio, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        if (bgmAudio != null) GameAudioSettings.SetSourceGain(bgmAudio, 1f);
    }

    private static RenderTexture CreateTarget(string name)
    {
        var texture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        texture.name = name;
        texture.Create();
        return texture;
    }

    private void ConfigureMainAudio()
    {
        movieAudio = gameObject.AddComponent<AudioSource>();
        movieAudio.playOnAwake = false;
        movieAudio.spatialBlend = 0f;
        movieAudio.volume = movieVolume;
        GameAudioSettings.Register(movieAudio, GameAudioChannel.Effects, movieVolume);
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        ushort tracks = player.clip.audioTrackCount;
        player.controlledAudioTrackCount = tracks;
        for (ushort i = 0; i < tracks; i++)
        {
            player.EnableAudioTrack(i, true);
            player.SetTargetAudioSource(i, movieAudio);
        }
    }

    private void CreateMainLayer()
    {
        // 本編の座標を固定し、ループ側だけを変形して髪の位置を合わせる。
        movieImage.texture = spaceBackground;
        movieImage.color = spaceBackground != null ? Color.white : Color.black;
        if (movieImage.GetComponent<RectMask2D>() == null)
            movieImage.gameObject.AddComponent<RectMask2D>();

        var layer = new GameObject("Ending main layer", typeof(RectTransform), typeof(RawImage));
        var rect = (RectTransform)layer.transform;
        rect.SetParent(movieImage.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        mainImage = layer.GetComponent<RawImage>();
        mainImage.texture = target;
        mainImage.raycastTarget = false;
        var shader = Resources.Load<Shader>("EndingSlideBlend");
        if (shader != null)
        {
            slideMaterial = new Material(shader);
            mainImage.material = slideMaterial;
        }
    }

    private void AlignLoop(float zoom)
    {
        if (loopImage == null) return;
        var rect = loopImage.rectTransform;
        rect.localScale = Vector3.one * zoom;
        rect.anchorMin = new Vector2(loopHairOffsetX, loopHairOffsetY);
        rect.anchorMax = new Vector2(1 + loopHairOffsetX, 1 + loopHairOffsetY);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void SetTransitionZoom(float progress)
    {
        float zoom = Mathf.Lerp(1f, loopZoom, progress);
        if (mainImage != null) mainImage.rectTransform.localScale = Vector3.one * zoom;
        AlignLoop(zoom);
    }

    private void CreateLetterbox()
    {
        if (movieImage == null) return;
        var canvas = movieImage.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var root = canvas.rootCanvas.transform;
        for (int i = 0; i < 2; i++)
        {
            var bar = new GameObject(i == 0 ? "Screen top matte" : "Screen bottom matte",
                typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)bar.transform;
            rect.SetParent(root, false);
            // 映像の直後、スタッフロールや操作 UI の手前に置く。
            rect.SetSiblingIndex(movieImage.transform.GetSiblingIndex() + 1 + i);
            var image = bar.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            if (i == 0) topMatte = rect; else bottomMatte = rect;
        }
        Canvas.ForceUpdateCanvases();
        UpdateLetterbox();
    }

    private void LateUpdate()
    {
        if (topMatte != null && (matteWidth != Screen.width || matteHeight != Screen.height))
            UpdateLetterbox();
    }

    private void UpdateLetterbox()
    {
        if (topMatte == null || bottomMatte == null || movieImage == null) return;
        var root = (RectTransform)topMatte.parent;
        var corners = new Vector3[4];
        movieImage.rectTransform.GetWorldCorners(corners);
        float bottom = root.InverseTransformPoint(corners[0]).y;
        float top = root.InverseTransformPoint(corners[1]).y;
        float inset = (top - bottom) * letterboxHeight;
        float bottomHeight = Mathf.Max(0, bottom + inset - root.rect.yMin + 1);
        float topHeight = Mathf.Max(0, root.rect.yMax - top + inset + 1);
        bottomMatte.anchorMin = new Vector2(0, 0);
        bottomMatte.anchorMax = new Vector2(1, 0);
        bottomMatte.pivot = new Vector2(.5f, 0);
        bottomMatte.offsetMin = Vector2.zero;
        bottomMatte.offsetMax = new Vector2(0, bottomHeight);
        topMatte.anchorMin = new Vector2(0, 1);
        topMatte.anchorMax = new Vector2(1, 1);
        topMatte.pivot = new Vector2(.5f, 1);
        topMatte.offsetMin = new Vector2(0, -topHeight);
        topMatte.offsetMax = Vector2.zero;
        matteWidth = Screen.width;
        matteHeight = Screen.height;
    }

    private void FreezeMain()
    {
        if (target == null || frozenTarget != null) return;
        frozenTarget = CreateTarget("Ending last frame");
        Graphics.Blit(target, frozenTarget);
    }

    private void PrepareLoop()
    {
        if (loopMovie == null || movieImage == null) return;
        var loopObject = new GameObject("Ending loop player");
        loopObject.transform.SetParent(transform, false);
        loopPlayer = loopObject.AddComponent<VideoPlayer>();
        loopPlayer.playOnAwake = false;
        loopPlayer.clip = loopMovie;
        loopPlayer.isLooping = true;
        loopPlayer.audioOutputMode = VideoAudioOutputMode.None;
        loopPlayer.renderMode = VideoRenderMode.RenderTexture;
        loopTarget = CreateTarget("Ending loop");
        loopPlayer.targetTexture = loopTarget;

        // 位置合わせで露出する端を、同じループ映像で補う。
        var underlay = new GameObject("Ending loop edge fill", typeof(RectTransform), typeof(RawImage));
        var fillRect = (RectTransform)underlay.transform;
        fillRect.SetParent(movieImage.transform, false);
        fillRect.SetSiblingIndex(mainImage.transform.GetSiblingIndex());
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        loopUnderlay = underlay.GetComponent<RawImage>();
        loopUnderlay.texture = loopTarget;
        loopUnderlay.raycastTarget = false;
        loopUnderlay.enabled = false;

        var overlay = new GameObject("Ending loop dissolve", typeof(RectTransform), typeof(RawImage));
        var rect = (RectTransform)overlay.transform;
        rect.SetParent(movieImage.transform, false);
        rect.SetSiblingIndex(mainImage.transform.GetSiblingIndex());
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        loopImage = overlay.GetComponent<RawImage>();
        loopImage.texture = loopTarget;
        loopImage.raycastTarget = false;
        loopImage.color = new Color(1, 1, 1, 0);
        var shader = Resources.Load<Shader>("EndingSlideBlend");
        if (shader != null)
        {
            loopMaterial = new Material(shader);
            loopMaterial.SetFloat("_RightFeather", .12f);
            loopImage.material = loopMaterial;
        }
        AlignLoop(1f);
        loopPlayer.Prepare();
    }

    private IEnumerator PlaySequence()
    {
        if (stillBackground != null) stillBackground.SetActive(true);
        if (movieSurface != null) movieSurface.SetActive(true);
        if (player == null || player.clip == null || movieImage == null)
        {
            yield return HoldStillThenCredits();
            yield break;
        }

        target = CreateTarget("Ending main");
        player.playOnAwake = false;
        player.isLooping = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = target;
        CreateMainLayer();
        ConfigureMainAudio();
        PrepareLoop();
        CreateLetterbox();
        player.loopPointReached += OnMainEnd;
        player.errorReceived += OnMainError;
        player.Prepare();
        float deadline = Time.unscaledTime + 15f;
        while (!player.isPrepared && mainError == null && !finished && Time.unscaledTime < deadline)
            yield return null;
        if (finished) yield break;
        if (!player.isPrepared)
        {
            Debug.LogWarning("EndingMovie: 本編を準備できませんでした。", this);
            yield return ActivateLoopOrFallback();
            yield break;
        }

        player.Play();
        double length = player.length;
        deadline = Time.unscaledTime + (float)length + 15f;
        double creditsStart = System.Math.Max(0, length + crossfadeSeconds + stillHoldSeconds - creditsAdvanceSeconds);
        while (!finished && !mainEnded && mainError == null && Time.unscaledTime < deadline)
        {
            if (player.time >= creditsStart) BeginCredits();
            // 終端直前にも保存し、デコーダーが停止時にテクスチャを消す場合に備える。
            if (player.time >= length - 2.0 / System.Math.Max(1.0, player.frameRate))
                FreezeMain();
            yield return null;
        }
        if (finished) yield break;
        yield return ActivateLoopOrFallback();
    }

    private void OnMainEnd(VideoPlayer _)
    {
        FreezeMain();
        if (mainImage != null && frozenTarget != null) mainImage.texture = frozenTarget;
        mainEnded = true;
    }
    private void OnMainError(VideoPlayer _, string message) => mainError = message;

    private IEnumerator ActivateLoopOrFallback()
    {
        if (loopPlayer == null || loopImage == null)
        {
            yield return HoldStillThenCredits();
            yield break;
        }

        float deadline = Time.unscaledTime + 15f;
        while (!loopPlayer.isPrepared && !finished && Time.unscaledTime < deadline)
            yield return null;
        if (finished) yield break;
        if (!loopPlayer.isPrepared)
        {
            Debug.LogWarning("EndingMovie: ループ映像を準備できませんでした。", this);
            yield return HoldStillThenCredits();
            yield break;
        }

        if (loopPlayer.canSetPlaybackSpeed) loopPlayer.playbackSpeed = loopPlaybackSpeed;
        loopPlayer.Play();
        // 最初のループフレームが描画されるまで本編を残す。
        deadline = Time.unscaledTime + 5f;
        while (loopPlayer.frame < 0 && !finished && Time.unscaledTime < deadline)
            yield return null;
        if (finished) yield break;
        if (loopPlayer.frame < 0)
        {
            Debug.LogWarning("EndingMovie: ループ映像の描画を待機できませんでした。", this);
            yield return HoldStillThenCredits();
            yield break;
        }

        FreezeMain();
        player.Stop();
        StartEndingBgm();
        if (frozenTarget == null)
        {
            if (mainImage != null) mainImage.enabled = false;
            loopImage.color = Color.white;
            BeginCredits();
            yield break;
        }

        // 本編は固定したまま、位置合わせ済みのループを背面に表示する。
        mainImage.texture = frozenTarget;
        if (loopUnderlay != null) loopUnderlay.enabled = true;
        SetTransitionZoom(0f);
        loopImage.color = Color.white;
        float elapsed = 0f;
        float duration = Mathf.Max(.1f, crossfadeSeconds);
        while (elapsed < duration && !finished)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            SetTransitionZoom(t);
            mainImage.color = new Color(1, 1, 1, 1 - t);
            yield return null;
        }
        if (finished) yield break;
        mainImage.enabled = false;
        yield return new WaitForSecondsRealtime(stillHoldSeconds);
        BeginCredits();
    }

    private IEnumerator HoldStillThenCredits()
    {
        if (player != null) player.Stop();
        StartEndingBgm();
        if (loopPlayer != null) loopPlayer.Stop();
        if (movieSurface != null) movieSurface.SetActive(false);
        if (stillBackground != null) stillBackground.SetActive(true);
        yield return new WaitForSecondsRealtime(stillHoldSeconds);
        BeginCredits();
    }

    private void BeginCredits()
    {
        if (finished || creditsStarted || credits == null) return;
        creditsStarted = true;
        credits.StartCredits();
    }

    public void SkipToEnd()
    {
        if (finished) return;
        finished = true;
        if (routine != null) StopCoroutine(routine);
        if (player != null) player.Stop();
        StartEndingBgm();
        if (skipController != null) skipController.DismissSkipUI();
        // 先読み中でも準備が完了すれば結果画面にループを表示する。
        if (loopPlayer != null && loopImage != null)
            StartCoroutine(ShowLoopAfterSkip());
        else
        {
            if (movieSurface != null) movieSurface.SetActive(false);
            if (stillBackground != null) stillBackground.SetActive(true);
        }
        if (credits != null) credits.SkipToEnd();
    }

    private IEnumerator ShowLoopAfterSkip()
    {
        float deadline = Time.unscaledTime + 15f;
        while (!loopPlayer.isPrepared && Time.unscaledTime < deadline) yield return null;
        if (loopPlayer.isPrepared)
        {
            if (loopPlayer.canSetPlaybackSpeed) loopPlayer.playbackSpeed = loopPlaybackSpeed;
            loopPlayer.Play();
            deadline = Time.unscaledTime + 5f;
            while (loopPlayer.frame < 0 && Time.unscaledTime < deadline) yield return null;
        }
        if (loopPlayer.frame >= 0)
        {
            if (mainImage != null) mainImage.enabled = false;
            loopImage.texture = loopTarget;
            loopImage.enabled = true;
            if (loopUnderlay != null) loopUnderlay.enabled = true;
            AlignLoop(loopZoom);
            loopImage.color = Color.white;
            if (player != null) player.Stop();
        }
        else if (movieSurface != null) movieSurface.SetActive(false);
    }

    private void OnCreditsCompleted()
    {
        if (skipController != null) skipController.DismissSkipUI();
    }

    private void OnDestroy()
    {
        if (credits != null) credits.Completed -= OnCreditsCompleted;
        if (player != null)
        {
            player.loopPointReached -= OnMainEnd;
            player.errorReceived -= OnMainError;
            player.Stop();
            player.targetTexture = null;
        }
        if (loopPlayer != null) { loopPlayer.Stop(); loopPlayer.targetTexture = null; }
        if (target != null) { target.Release(); Destroy(target); }
        if (loopTarget != null) { loopTarget.Release(); Destroy(loopTarget); }
        if (frozenTarget != null) { frozenTarget.Release(); Destroy(frozenTarget); }
        if (slideMaterial != null) Destroy(slideMaterial);
        if (loopMaterial != null) Destroy(loopMaterial);
    }
}
