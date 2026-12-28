using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Player.LateUpdate が描画した曲線をそのまま取得判定に使う。
[DefaultExecutionOrder(100)]
public sealed class GoldenHairChallenge : MonoBehaviour
{
    [SerializeField] Sprite strand;
    [SerializeField] TextMeshProUGUI counter;
    [SerializeField] TextMeshProUGUI notice;
    [SerializeField] CanvasGroup banner;
    [SerializeField] AudioClip milestoneSound;

    // 復帰地点から少し外し、髪を伸ばせば届く範囲に置く。IDは配置順と独立。
    static readonly (string id, float x, float y)[] spots =
    {
        ("intro", 4.2f, 1.2f), ("sign2", 36.6f, 1.6f), ("sign3", 52.2f, 2.1f),
        ("stage_1_cp_01", 1.4f, 1.1f), ("stage_1_cp_02", 1, 1.6f),
        ("stage_1_cp_03", 1.6f, 1), ("stage_1_cp_04", -1.4f, 1.4f),
        ("stage_1_cp_05", -1.7f, 1), ("stage_1_cp_06", -1.5f, 1.2f),
        ("stage_2_cp_01", -1.7f, 1), ("stage_2_cp_02", -1.2f, 1.6f),
        ("stage_2_cp_03", -1.8f, .9f), ("stage_2_cp_04", -1.6f, 1.1f),
        ("stage_3_cp_01", 1.4f, 1.2f), ("stage_3_cp_02", -1.5f, 1.2f),
        ("stage_3_cp_03", 1.2f, 1.5f), ("stage_3_cp_04", -.9f, 1.8f),
        ("stage_3_cp_05", -1.4f, 1.3f), ("stage_3_cp_06", 1.3f, 1.4f),
        ("stage_3_cp_07", -1.5f, 1), ("stage_3_cp_08", 1.1f, 1.6f),
        ("stage_3_cp_09", 1.5f, 1.2f),
        ("stage_4_cp_02", 1.7f, .9f), ("stage_4_cp_03", .8f, 1.8f),
        ("stage_4_cp_04", 1.3f, 1.4f), ("stage_4_cp_05", -1.6f, .9f),
        ("stage_4_cp_06", -1.4f, 1.3f), ("stage_4_cp_07", -1.7f, 1),
        ("stage_4_cp_08", 1.6f, 1.1f), ("stage_4_cp_09", -1, 1.6f),
        ("stage_4_cp_10", .9f, 1.7f), ("summit", -92.2f, 704.2f)
    };
    public static int Total => spots.Length;

    static readonly (int height, string message)[] milestones =
    {
        (50, "毛根、異常なし。"), (100, "一本でここまで来た。"),
        (150, "もう十分高い。"), (200, "まだ抜けていない。"),
        (300, "地上が遠くなってきた。"), (400, "常識外れの毛根。"),
        (500, "毛根の限界を超えた。"), (600, "人類未踏の毛髪。"),
        (700, "あと少し。頼む、抜けるな。")
    };

    readonly List<(string id, Vector2 center, SpriteRenderer view)> remaining = new();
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
        counter.text = RunSummary.HairResult;
        var anchors = new Dictionary<string, Vector2>();
        foreach (var cp in FindObjectsByType<CheckPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            anchors[cp.PointId] = cp.transform.position;

        var root = new GameObject("Golden hairs").transform;
        foreach (var spot in spots)
        {
            if (RunSummary.HasHair(spot.id)) continue;
            Vector2 center = new Vector2(spot.x, spot.y);
            if (spot.id.StartsWith("stage_"))
            {
                if (!anchors.TryGetValue(spot.id, out var origin))
                {
                    Debug.LogError($"黄金の髪の配置先がありません {spot.id}", this);
                    continue;
                }
                center = OpenSpot(origin, center);
            }
            var view = new GameObject(spot.id).AddComponent<SpriteRenderer>();
            view.transform.SetParent(root, false);
            view.sprite = strand;
            view.sortingOrder = 8;
            view.transform.localScale = Vector3.one * (.94f / strand.bounds.size.y);
            view.transform.position = center - (Vector2)strand.bounds.center * view.transform.localScale.x;
            remaining.Add((spot.id, center, view));
        }
    }

    static Vector2 OpenSpot(Vector2 origin, Vector2 offset)
    {
        // 壁のある側を避ける。育毛剤とチェックポイントのトリガーは無視する。
        var filter = new ContactFilter2D { useTriggers = false };
        var hits = new RaycastHit2D[8];
        foreach (var delta in new[] {offset, new Vector2(-offset.x, offset.y), Vector2.up * 1.8f})
        {
            int count = Physics2D.CircleCast(origin, .3f, delta.normalized, filter, hits, delta.magnitude);
            bool blocked = false;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.GetComponentInParent<Player>()) blocked = true;
            if (!blocked) return origin + delta;
        }
        return origin + Vector2.up * 1.25f;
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
            Vector2 distance = item.center - pos;
            if (distance.sqrMagnitude > 625f) continue;
            float phase = Time.time * 3f + item.center.x;
            Vector2 point = item.center + Vector2.up * (.095f * Mathf.Sin(phase));
            var t = item.view.transform;
            t.rotation = Quaternion.Euler(0, 0, -15 + 9 * Mathf.Sin(phase * .65f));
            t.position = (Vector3)point - t.TransformVector(strand.bounds.center);
            if (distance.sqrMagnitude > 16f || !Touches(point) || !RunSummary.CollectHair(item.id)) continue;
            remaining.RemoveAt(i);
            Destroy(item.view.gameObject);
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
            notice.text = $"<color=#FFDC83>{milestone.height}m 突破！</color>　{milestone.message}";
            RunSummary.SaveProgress();
            elapsed = 0;
            announcing = true;
        }
    }

    void AnimateBanner()
    {
        banner.alpha = 0;
        if (!announcing || GameOverlayPriority.HasTutorial) return;
        if (elapsed == 0 && player.sfxSource && milestoneSound)
            player.sfxSource.PlayOneShot(milestoneSound, .45f);
        elapsed += Time.deltaTime;
        float enter = Mathf.Clamp01(elapsed / .22f);
        banner.alpha = Mathf.Min(enter, Mathf.Clamp01((2.55f - elapsed) / .45f));
        banner.transform.localScale = Vector3.one * Mathf.Lerp(.88f, 1, enter);
        if (elapsed >= 2.55f) announcing = false;
    }
}
