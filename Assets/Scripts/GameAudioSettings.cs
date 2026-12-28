using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public enum GameAudioChannel { Music = 0, Effects = 1 }

/// <summary>音源の元の音量を保持し、保存した設定を掛け合わせる。</summary>
public static class GameAudioSettings
{
	public const string Bgm = "BGM_Volume";
	public const string Sfx = "SE_Volume";

	private sealed class SourceState
	{
		public float volume;
		public float gain = 1f;
		public GameAudioChannel channel;
	}

	private static readonly Dictionary<AudioSource, SourceState> sources = new Dictionary<AudioSource, SourceState>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		sources.Clear();
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		foreach (var root in scene.GetRootGameObjects())
		{
			foreach (var source in root.GetComponentsInChildren<AudioSource>(true))
			{
				var tag = source.GetComponent<GameAudioSource>();
				Register(source, tag != null ? tag.channel : LooksLikeMusic(source) ? GameAudioChannel.Music : GameAudioChannel.Effects);
			}
			foreach (var director in root.GetComponentsInChildren<PlayableDirector>(true))
			{
				if (director.playableAsset == null) continue;
				foreach (var binding in director.playableAsset.outputs)
				{
					if (binding.sourceObject == null || !IsMusicName(binding.sourceObject.name)) continue;
					var source = director.GetGenericBinding(binding.sourceObject) as AudioSource;
					if (source != null && source.GetComponent<GameAudioSource>() == null)
						Register(source, GameAudioChannel.Music);
				}
			}
		}
		Refresh();
	}

	private static bool LooksLikeMusic(AudioSource source)
	{
		string name = source.gameObject.name + " " + (source.clip != null ? source.clip.name : "");
		return IsMusicName(name);
	}

	private static bool IsMusicName(string name) =>
		name.IndexOf("bgm", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
		name.IndexOf("music", System.StringComparison.OrdinalIgnoreCase) >= 0;

	public static void Register(AudioSource source, GameAudioChannel channel, float baseVolume = -1f)
	{
		if (source == null) return;
		if (!sources.TryGetValue(source, out var state))
		{
			state = new SourceState { volume = baseVolume >= 0f ? baseVolume : source.volume };
			sources.Add(source, state);
		}
		else if (baseVolume >= 0f) state.volume = baseVolume;
		state.channel = channel;
		Apply(source, state);
	}

	public static float Get(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, key == Bgm ? 0.15f : key == Sfx ? 0.5f : 1f));

	public static void SetSourceGain(AudioSource source, float gain)
	{
		if (source == null || !sources.TryGetValue(source, out var state)) return;
		state.gain = Mathf.Clamp(gain, 0f, 4f);
		Apply(source, state);
	}

	public static void Set(string key, float value)
	{
		PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
		Refresh();
	}

	private static void Apply(AudioSource source, SourceState state)
	{
		float gain = Get(state.channel == GameAudioChannel.Music ? Bgm : Sfx);
		source.volume = Mathf.Clamp01(state.volume * state.gain * gain);
	}

	public static void Refresh()
	{
		var removed = new List<AudioSource>();
		foreach (var pair in sources)
		{
			if (pair.Key == null) { removed.Add(pair.Key); continue; }
			Apply(pair.Key, pair.Value);
		}
		foreach (var source in removed) sources.Remove(source);
	}
}
