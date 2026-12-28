using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;

/// <summary>UI 操作音と開始音を SE 音量設定に従って再生する。</summary>
[DisallowMultipleComponent]
public sealed class ButtonSE : MonoBehaviour
{
	[SerializeField, Range(0f, 1f)] private float volume = 0.2f;
	private static AudioSource source;
	private static UiAudioClips clips;
	private static int lastTutorialClickFrame = -1;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetHooks()
	{
		source = null;
		clips = null;
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		foreach (var root in scene.GetRootGameObjects())
		{
			foreach (var button in root.GetComponentsInChildren<Button>(true))
				BindIfNeeded(button);
			foreach (var pad in root.GetComponentsInChildren<MobileControlPad>(true))
				if (pad.GetComponent<ButtonSE>() == null) pad.gameObject.AddComponent<ButtonSE>();
		}
	}

	// 実行時に複製するボタンにも使用する。
	public static void BindIfNeeded(Button button)
	{
		if (button == null) return;
		// 旧配線の操作音を無効化して、このボタン自身に一度だけ接続する。
		for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
			if (button.onClick.GetPersistentTarget(i) is ButtonSE &&
				button.onClick.GetPersistentMethodName(i) == nameof(Play))
				button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

		var sound = button.GetComponent<ButtonSE>();
		if (sound == null) sound = button.gameObject.AddComponent<ButtonSE>();
		button.onClick.RemoveListener(sound.Play);
		button.onClick.AddListener(sound.Play);
	}

	public void Play()
	{
		if (!enabled) return;
		string name = gameObject.name.ToLowerInvariant();
		float strength = 1f;
		if (ContainsAny(name, "back", "close", "cancel", "resume", "戻", "閉", "キャンセル"))
			strength = 0.6f;
		else if (ContainsAny(name, "start", "begin", "continue", "restart", "retry", "confirm", "reset", "開始", "続き", "リトライ", "確定"))
			strength = 1.35f;

		bool soft = ContainsAny(name, "back", "close", "cancel", "resume", "setting", "option", "戻", "閉", "設定", "キャンセル");
		PlayClip(soft ? Clips?.pi : Clips?.kati, volume * strength);
	}

	private static bool ContainsAny(string value, params string[] words)
	{
		foreach (string word in words) if (value.Contains(word)) return true;
		return false;
	}

	private static UiAudioClips Clips
	{
		get
		{
			if (clips == null) clips = Resources.Load<UiAudioClips>("UiAudioClips");
			return clips;
		}
	}

	public static void PlayGoldenHair() => PlayClip(Clips?.pi, 0.42f);

	public static void PlayGameStart() => PlayClip(Clips?.gameStart, 0.55f);

	public static void PlayTutorialClick()
	{
		if (lastTutorialClickFrame == Time.frameCount) return;
		lastTutorialClickFrame = Time.frameCount;
		PlayClip(Clips?.kati, 0.2f);
	}

	private static void PlayClip(AudioClip sound, float gain)
	{
		if (sound == null || gain <= 0f) return;
		if (source == null)
		{
			source = new GameObject("UI and Game SE").AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.spatialBlend = 0f;
			DontDestroyOnLoad(source.gameObject);
			GameAudioSettings.Register(source, GameAudioChannel.Effects);
		}
		source.PlayOneShot(sound, Mathf.Clamp01(gain));
	}
}
