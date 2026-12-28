using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Player.LateUpdate が描画した曲線をそのまま取得判定に使う。
[DefaultExecutionOrder(100)]
public sealed class GoldenHairChallenge : MonoBehaviour
{
    [SerializeField] Sprite strand;
    [SerializeField] TextMeshProUGUI counter;
    [SerializeField] TextMeshProUGUI notice;
    [SerializeField] Font noticeFontSource;
    TMP_FontAsset noticeFont;
    [SerializeField] CanvasGroup banner;
    [SerializeField] AudioClip milestoneSound;

    public static int Total { get; private set; }
    static GoldenHairChallenge instance;
#if UNITY_EDITOR
    public Sprite Strand => strand;
#endif

    static readonly (int height, string message)[] milestones =
    {
        (50, "毛根、異常なし。"), (100, "一本でここまで来た。"),
        (150, "もう十分高い。"), (200, "まだ抜けていない。"),
        (300, "地上が遠くなってきた。"), (400, "常識外れの毛根。"),
        (500, "毛根の限界を超えた。"), (600, "人類未踏の毛髪。"),
        (700, "あと少し。頼む、抜けるな。")
    };

    readonly List<GoldenHairPlacement> remaining = new();
    Player player;
    Collider2D body;
    int arrival = -1;
    float pulse, elapsed;
    bool announcing;

    void Start()
    {
        if (gameObject.scene.name == "GameScene") player = FindFirstObjectByType<Player>();
        if (!player)
        {
            counter.transform.parent.gameObject.SetActive(false);
            enabled = false;
            return;
        }
        body = player.GetComponent<Collider2D>();
        PrepareNoticeFont();
        counter.text = RunSummary.HairResult;
        remaining.AddRange(FindObjectsByType<GoldenHairPlacement>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        Total = remaining.Count;
        foreach (var hair in remaining)
            hair.SetCollected(RunSummary.HasHair(hair.Id));
        remaining.RemoveAll(hair => RunSummary.HasHair(hair.Id));
    }

    void PrepareNoticeFont()
    {
        if (!noticeFontSource) return;
        // 共有アトラスは文字間の余白がないため、通知用に余白付きのSDFを作る。
        noticeFont = TMP_FontAsset.CreateFontAsset(noticeFontSource, 64, 7,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        if (!noticeFont) return;

        var characters = new System.Text.StringBuilder("0123456789m 突破！");
        foreach (var milestone in milestones) characters.Append(milestone.message);
        if (!noticeFont.TryAddCharacters(characters.ToString(), out _)) return;
        notice.font = noticeFont;
        notice.fontSharedMaterial = noticeFont.material;
    }

    void Awake()
    {
        instance = this;
        Total = FindObjectsByType<GoldenHairPlacement>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (!noticeFont) return;
        Destroy(noticeFont.material);
        foreach (var atlas in noticeFont.atlasTextures)
            if (atlas) Destroy(atlas);
        Destroy(noticeFont);
    }

    void LateUpdate()
    {
        var gm = GameManager.Instance;
        bool active = player && gm && gm.IsPlaying() && !player.isDead &&
            Time.timeScale > 0 && !GameOverlayPriority.IsPaused;
        if (!active)
        {
            banner.alpha = 0;
            if (!player || player.isDead || !gm || !gm.IsPlaying()) announcing = false;
            return;
        }
        TrackHeight(gm.playerHeight);
        AnimateBanner();
        Vector2 pos = player.transform.position;
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            var item = remaining[i];
            if (!item || !item.isActiveAndEnabled) continue;
            Vector2 center = item.Center;
            Vector2 distance = center - pos;
            if (distance.sqrMagnitude > 625f) continue;
            Vector2 point = item.Animate();
            if (distance.sqrMagnitude > 16f || !Touches(point) || !RunSummary.CollectHair(item.Id)) continue;
            remaining.RemoveAt(i);
            item.SetCollected(true);
            HairContactPulse.Spawn(point, Vector2.up);
            ButtonSE.PlayGoldenHair();
            counter.text = RunSummary.HairResult;
            pulse = 1;
        }
        if (pulse > 0)
        {
            pulse = Mathf.Max(0, pulse - Time.deltaTime * 3);
            counter.transform.localScale = Vector3.one * (1 + .16f * Mathf.Sin(pulse * Mathf.PI));
        }
    }

    bool Touches(Vector2 point)
    {
        const float radius = .36f;
        if (body && (body.ClosestPoint(point) - point).sqrMagnitude <= radius * radius) return true;
        var line = player.hairRenderer;
        if (!line || !line.enabled || line.positionCount < 2) return false;
        Vector2 a = line.GetPosition(0);
        for (int i = 1; i < line.positionCount; i++)
        {
            Vector2 b = line.GetPosition(i);
            Vector2 edge = b - a;
            float u = Mathf.Clamp01(Vector2.Dot(point - a, edge) / Mathf.Max(edge.sqrMagnitude, .000001f));
            if ((point - (a + edge * u)).sqrMagnitude <= radius * radius) return true;
            a = b;
        }
        return false;
    }

    void TrackHeight(float height)
    {
        float previous = RunSummary.MaxMeters;
        RunSummary.RecordHeight(height);
        if (player.ArrivalVersion != arrival)
        {
            arrival = player.ArrivalVersion;
            announcing = false;
            return;
        }
        if (height <= previous) return;
        foreach (var milestone in milestones)
        {
            if (previous >= milestone.height || height < milestone.height) continue;
            notice.text = $"<color=#ECD6A4><size=32>{milestone.height}m 突破！</size></color>\n{milestone.message}";
            RunSummary.SaveProgress();
            elapsed = 0;
            announcing = true;
        }
    }

    void AnimateBanner()
    {
        banner.alpha = 0;
        if (!announcing || GameOverlayPriority.HasTutorial ||
            (CheckpointNotice.Instance && CheckpointNotice.Instance.IsShowing)) return;
        if (elapsed == 0 && player.sfxSource && milestoneSound)
            player.sfxSource.PlayOneShot(milestoneSound, .45f);
        elapsed += Time.deltaTime;
        float enter = Mathf.Clamp01(elapsed / .22f);
        banner.alpha = Mathf.Min(enter, Mathf.Clamp01((2.55f - elapsed) / .45f));
        banner.transform.localScale = Vector3.one * Mathf.Lerp(.88f, 1, enter);
        if (elapsed >= 2.55f) announcing = false;
    }
}
