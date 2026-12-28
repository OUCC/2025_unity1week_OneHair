using UnityEngine;

/// <summary>GameScene内の背景セット、共通BGM、ステージ環境音を切り替える。</summary>
public sealed class StageEnvironmentController : MonoBehaviour
{
	private static StageEnvironmentController instance;
	private StageAudioLibrary library;
	private StageBgmPlayer bgm;
	private AudioSource ambience;
	private AudioSource effects;
	private float ambienceVolume;
	private StageVisualLibrary visuals;
	private StageCameraBackdrop backdrop;
	private StageWeather weather;
	private readonly System.Collections.Generic.Dictionary<Renderer, bool> oldParallaxRenderers = new System.Collections.Generic.Dictionary<Renderer, bool>();

	private static StageEnvironmentController Ensure()
	{
		if (instance != null) return instance;
		var root = new GameObject("Stage Environment Audio");
		instance = root.AddComponent<StageEnvironmentController>();
		return instance;
	}

	private void Awake()
	{
		library = Resources.Load<StageAudioLibrary>("StageAudioLibrary");
		visuals = Resources.Load<StageVisualLibrary>("StageVisualLibrary");
		backdrop = gameObject.AddComponent<StageCameraBackdrop>();
		weather = gameObject.AddComponent<StageWeather>();
		weather.Initialize();
		bgm = gameObject.AddComponent<StageBgmPlayer>();
		bgm.Initialize(library != null ? library.bgmVolume : 0.5f);
		ambience = CreateSource("Stage Ambience", true);
		effects = CreateSource("Stage Effects", false);
		RefreshVolumes();
		if (library != null) bgm.SwitchTo(library.globalBgm, 0f, true);
	}

	private AudioSource CreateSource(string sourceName, bool loop)
	{
		var child = new GameObject(sourceName);
		child.transform.SetParent(transform, false);
		var source = child.AddComponent<AudioSource>();
		source.playOnAwake = false;
		source.loop = loop;
		source.spatialBlend = 0f;
		return source;
	}

	public static void Apply(StageStartPoint stage)
	{
		if (stage == null) return;
		var controller = Ensure();
		var set = stage.BackgroundSet == null && controller.visuals != null ? controller.visuals.Find(stage.StageId) : null;
		controller.backdrop.Show(set);
		controller.weather.SetStage(stage.Order);
		controller.SetLegacyParallaxVisible(set == null && stage.BackgroundSet == null);
		foreach (var point in StageStartPoint.All)
			if (point != null && point.BackgroundSet != null)
				point.BackgroundSet.SetActive(point == stage);
		foreach (var sky in FindObjectsByType<BackGround>(FindObjectsSortMode.None))
			sky.ApplyStageColors(stage);
		var music = controller.library != null ? controller.library.FindBgm(stage.StageId) : null;
		controller.bgm.SwitchTo(music != null && music.clip != null ? music.clip : controller.library != null ? controller.library.globalBgm : null,
			music != null ? music.loopPeriod : 0f);
		var entry = controller.library != null ? controller.library.FindAmbience(stage.StageId) : null;
		var clip = stage.Ambience != null ? stage.Ambience : entry?.clip;
		controller.ambienceVolume = stage.Ambience != null ? stage.AmbienceVolume : entry != null ? entry.volume : 0f;
		if (controller.ambience.clip != clip)
		{
			controller.ambience.Stop();
			controller.ambience.clip = clip;
			if (clip != null) controller.ambience.Play();
		}
		controller.RefreshVolumes();
	}

	private void SetLegacyParallaxVisible(bool visible)
	{
		foreach (var parallax in FindObjectsByType<StageParallax>(FindObjectsSortMode.None))
			foreach (var renderer in parallax.GetComponentsInChildren<Renderer>(true))
			{
				if (!oldParallaxRenderers.ContainsKey(renderer)) oldParallaxRenderers.Add(renderer, renderer.enabled);
				renderer.enabled = visible && oldParallaxRenderers[renderer];
			}
	}

	public static void PlayIceBreak()
	{
		var controller = Ensure();
		if (controller.library != null && controller.library.iceBreak != null)
			controller.effects.PlayOneShot(controller.library.iceBreak, controller.library.iceBreakVolume);
	}

	public static void PlayCheckpoint()
	{
		var controller = Ensure();
		if (controller.library != null && controller.library.checkpoint != null)
			controller.effects.PlayOneShot(controller.library.checkpoint, controller.library.checkpointVolume);
	}

	public void RefreshVolumes()
	{
		if (bgm != null) bgm.SetBaseVolume(library != null ? library.bgmVolume : 0.5f);
		GameAudioSettings.Register(ambience, GameAudioChannel.Effects, ambienceVolume);
		GameAudioSettings.Register(effects, GameAudioChannel.Effects, 1f);
	}

	public static void RefreshActiveVolumes()
	{
		if (instance != null) instance.RefreshVolumes();
	}

	private void OnDestroy() { if (instance == this) instance = null; }
}
