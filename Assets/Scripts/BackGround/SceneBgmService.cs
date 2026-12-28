using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>シーン間で同じ BGM プレイヤーを共有する。</summary>
public static class SceneBgmService
{
	private static StageBgmPlayer player;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Install()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	// 起動時の最初のシーンも確実に処理する。
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void StartInitialScene()
	{
		OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
	}

	public static StageBgmPlayer GetPlayer()
	{
		if (player != null) return player;
		var library = Resources.Load<StageAudioLibrary>("StageAudioLibrary");
		var root = new GameObject("Persistent BGM");
		Object.DontDestroyOnLoad(root);
		player = root.AddComponent<StageBgmPlayer>();
		player.Initialize(library != null ? library.bgmVolume : 0.5f);
		if (library != null) player.SwitchTo(library.globalBgm, 0f, true);
		return player;
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (mode != LoadSceneMode.Single) return;
		if (scene.name == "Title" || scene.name == "OpeningMovie")
		{
			var library = Resources.Load<StageAudioLibrary>("StageAudioLibrary");
			if (library != null) GetPlayer().SwitchTo(library.globalBgm, 0f, true);
		}
		else if (scene.name != "GameScene" && player != null)
		{
			player.SwitchTo(null, 0f, true);
		}
	}

	public static void RefreshVolume(float volume)
	{
		if (player != null) player.SetBaseVolume(volume);
	}
}
