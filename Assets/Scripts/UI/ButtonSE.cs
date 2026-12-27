using UnityEngine;

/// <summary>Button.onClick またはタッチ操作から呼び出す。クリップ未設定なら無音。</summary>
[DisallowMultipleComponent]
public sealed class ButtonSE : MonoBehaviour
{
	[SerializeField] private AudioClip clip;
	[SerializeField, Range(0f, 1f)] private float volume = 0.2f;
	private static AudioSource source;

	public void Play()
	{
		if (!enabled || clip == null || volume <= 0f) return;

		// ボタンが非表示になった後やシーン遷移中も最後まで再生する。
		if (source == null)
		{
			source = new GameObject("UI Button SE").AddComponent<AudioSource>();
			source.playOnAwake = false;
			DontDestroyOnLoad(source.gameObject);
			GameAudioSettings.Register(source, GameAudioChannel.Effects);
		}
		source.PlayOneShot(clip, volume);
	}
}
