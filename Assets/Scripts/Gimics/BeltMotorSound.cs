using UnityEngine;

/// <summary>ベルトの最寄りの位置から、距離に応じてモーター音を再生する。</summary>
public sealed class BeltMotorSound : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float volume = 0.18f;
    [SerializeField, Min(0.1f)] private float fullVolumeDistance = 2f;
    [SerializeField, Min(0.2f)] private float audibleDistance = 14f;
    private AudioSource source;
    private Collider2D beltCollider;
    private ConveyorBelt belt;
    private Transform listener;
    private float nextListenerSearch;
    private static AudioClip motor;

    private void Awake()
    {
        beltCollider = GetComponent<Collider2D>();
        belt = GetComponent<ConveyorBelt>();
        if (!motor) motor = Resources.Load<AudioClip>("FeelAudio/ConveyorMotor");
        var emitter = new GameObject("Belt motor audio");
        emitter.transform.SetParent(transform, false);
        source = emitter.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        // 2D の XY 距離で減衰させる。カメラの Z 座標は音量に影響させない。
        source.spatialBlend = 0f;
        source.clip = motor;
        GameAudioSettings.Register(source, GameAudioChannel.Effects, volume);
        GameAudioSettings.SetSourceGain(source, 0f);
    }

    private void LateUpdate()
    {
        if (!source || !motor) return;
        if (!listener && Time.unscaledTime >= nextListenerSearch)
        {
            var audioListener = FindFirstObjectByType<AudioListener>();
            listener = audioListener ? audioListener.transform : null;
            nextListenerSearch = Time.unscaledTime + 1f;
        }
        bool running = (!belt || belt.IsRunning) &&
            (!GameManager.Instance || GameManager.Instance.IsPlaying());
        if (!listener || !running)
        {
            if (source.isPlaying) source.Pause();
            return;
        }

        Vector2 listenerPos = listener.position;
        Vector2 nearest = beltCollider ? beltCollider.ClosestPoint(listenerPos) : (Vector2)transform.position;
        Vector2 delta = nearest - listenerPos;
        float distance = delta.magnitude;
        float range = Mathf.Max(fullVolumeDistance + 0.1f, audibleDistance);
        float gain = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fullVolumeDistance, range, distance));
        GameAudioSettings.SetSourceGain(source, gain);
        source.panStereo = Mathf.Clamp(delta.x / range, -0.65f, 0.65f);
        if (gain > 0f)
        {
            if (!source.isPlaying) source.UnPause();
            if (!source.isPlaying) source.Play();
        }
        else if (source.isPlaying) source.Pause();
    }

    private void OnDisable()
    {
        if (source) source.Stop();
    }
}
