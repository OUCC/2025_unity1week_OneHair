using UnityEngine;
using TMPro;

public sealed class GateStatusDisplay : MonoBehaviour
{
    [SerializeField] TMP_Text remaining;
    [SerializeField] TMP_FontAsset labelFont;
    [SerializeField] Transform needle;
    [SerializeField] SpriteRenderer dial;
    [SerializeField] Sprite switchSprite;
    [SerializeField] Sprite gateSprite;
    [SerializeField] AudioClip switchSound;
    [SerializeField] AudioClip gateSound;
    [SerializeField] AudioClip tickSound;
    AudioSource audioSource, tickSource;
    bool timerVisible = true;

    public Sprite SwitchSprite => switchSprite;
    public Sprite GateSprite => gateSprite;

    void Awake()
    {
        audioSource = (dial ? dial.gameObject : gameObject).AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.65f;
        GameAudioSettings.Register(audioSource, GameAudioChannel.Effects, 0.45f);
        tickSource = (dial ? dial.gameObject : gameObject).AddComponent<AudioSource>();
        tickSource.playOnAwake = false;
        tickSource.loop = true;
        tickSource.spatialBlend = 0.85f;
        tickSource.minDistance = 2f;
        tickSource.maxDistance = 12f;
        tickSource.clip = tickSound;
        GameAudioSettings.Register(tickSource, GameAudioChannel.Effects, 0.28f);
        if (dial && !remaining)
        {
            var label = new GameObject("Remaining switches", typeof(RectTransform));
            label.transform.SetParent(dial.transform, false);
            label.GetComponent<RectTransform>().sizeDelta = new Vector2(12, 2);
            label.transform.localPosition = Vector3.down * dial.sprite.bounds.size.y * .65f;
            label.transform.localScale = Vector3.one / Mathf.Max(.001f, dial.transform.localScale.x);
            var tmp = label.AddComponent<TextMeshPro>();
            if (labelFont) tmp.font = labelFont;
            tmp.fontSize = 2.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color32(236, 214, 164, 255);
            tmp.sortingOrder = 12;
            remaining = tmp;
        }
        if (dial && !needle)
        {
            var pointer = new GameObject("Countdown needle");
            pointer.transform.SetParent(dial.transform, false);
            needle = pointer.transform;
            var line = pointer.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, Vector3.up * dial.sprite.bounds.size.y * .3f);
            line.startWidth = line.endWidth = .035f / Mathf.Max(.001f, dial.transform.localScale.x);
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = line.endColor = new Color(1,.7f,.2f);
            line.sortingOrder = 11;
        }
    }

    public void Show(int count, float seconds, float fraction, bool running, bool completed)
    {
        bool visible = !completed;
        if (visible != timerVisible)
        {
            timerVisible = visible;
            if (dial) dial.enabled = visible;
            if (remaining) remaining.gameObject.SetActive(visible);
            if (needle) needle.gameObject.SetActive(visible);
        }
        bool shouldTick = running && visible && Time.timeScale > 0f;
        if (tickSource)
        {
            if (shouldTick && !tickSource.isPlaying && tickSource.clip) tickSource.Play();
            else if (!shouldTick && tickSource.isPlaying) tickSource.Stop();
        }
        if (remaining) remaining.text = $"残りスイッチ {count}  /  {Mathf.CeilToInt(seconds)}s";
        if (needle) needle.localRotation = Quaternion.Euler(0, 0, -360f * Mathf.Clamp01(fraction));
        if (dial) dial.color = Color.Lerp(new Color(1, .35f, .2f), Color.white, Mathf.Clamp01(fraction * 3));
    }

    void OnDisable()
    {
        if (tickSource) tickSource.Stop();
    }

    public void Click() { if (audioSource && switchSound) audioSource.PlayOneShot(switchSound); }
    public void OpenSound() { if (audioSource && gateSound) audioSource.PlayOneShot(gateSound); }

    public void ResetDisplay(int count, float seconds)
    {
        // Both door pairs can be retracting at the same time.
        StopAllCoroutines();
        if (audioSource) audioSource.Stop();
        if (tickSource) tickSource.Stop();
        Show(count, seconds, 1f, false, false);
    }

    public void OpenDoors(Rigidbody2D[] doors)
    {
        if (doors != null && doors.Length > 0) StartCoroutine(Retract(doors));
    }

    System.Collections.IEnumerator Retract(Rigidbody2D[] doors)
    {
        var positions = new Vector3[doors.Length];
        var scales = new Vector3[doors.Length];
        for (int i = 0; i < doors.Length; i++)
            if (doors[i]) { positions[i] = doors[i].transform.localPosition; scales[i] = doors[i].transform.localScale; }
        float elapsed = 0;
        while (elapsed < .85f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .85f));
            for (int i = 0; i < doors.Length; i++)
            {
                if (!doors[i]) continue;
                var tr = doors[i].transform;
                var scale = scales[i];
                scale.x *= Mathf.Max(.001f, 1 - t);
                tr.localScale = scale;
                // Door pairs retract toward their outer edges.
                var pos = positions[i];
                var box = doors[i].GetComponent<BoxCollider2D>();
                float half = box ? box.size.x * scales[i].x * .5f : .5f;
                pos.x += (i % 2 == 0 ? -1 : 1) * half * t;
                tr.localPosition = pos;
            }
            yield return null;
        }
        foreach (var door in doors) if (door) door.gameObject.SetActive(false);
    }
}
