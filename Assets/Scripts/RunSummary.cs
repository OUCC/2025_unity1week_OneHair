using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>ニューゲームからのプレイ記録を保持する。</summary>
public sealed class RunSummary : MonoBehaviour
{
	private const string HairKey = "Run.GoldHair";
	private readonly HashSet<string> collected = new HashSet<string>();
	public static string HairResult => $"{Ensure().collected.Count} / {GoldenHairChallenge.Total}";

	public static bool HasHair(string id) => Ensure().collected.Contains(id);

	public static bool CollectHair(string id)
	{
		var run = Ensure();
		if (!run.running || !run.collected.Add(id)) return false;
		PlayerPrefs.SetString(HairKey, string.Join(",", run.collected));
		run.Save();
		return true;
	}

	private const string LostHairsKey = "Run.LostHairs";
	private const string GrapplesKey = "Run.Grapples";
	private const string TimeKey = "Run.TotalSeconds";
	private const string HeightKey = "Run.MaxMeters";
	private const string DifficultyKey = "Run.Difficulty";
	private static RunSummary instance;
	private int lostHairs;
	private int grapples;
	private float seconds;
	private float meters;
	private int difficulty = 2;
	private float saveTimer;
	private bool running;
	private bool hasRun;

	public static int LostHairs => Ensure().lostHairs;
	public static int Grapples => Ensure().grapples;
	public static float TotalSeconds => instance != null ? instance.seconds : PlayerPrefs.GetFloat(TimeKey);
	public static float MaxMeters => instance != null ? instance.meters : PlayerPrefs.GetFloat(HeightKey);
	public static int Difficulty => instance != null ? instance.difficulty : PlayerPrefs.GetInt(DifficultyKey, 2);

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Initialize() => Ensure();

	private static RunSummary Ensure()
	{
		if (instance != null) return instance;
		var root = new GameObject("Run Summary");
		DontDestroyOnLoad(root);
		instance = root.AddComponent<RunSummary>();
		return instance;
	}

	private void Awake()
	{
		hasRun = PlayerPrefs.HasKey(TimeKey);
		foreach (string id in PlayerPrefs.GetString(HairKey).Split(','))
			if (id.Length > 0) collected.Add(id);
		lostHairs = PlayerPrefs.GetInt(LostHairsKey);
		grapples = PlayerPrefs.GetInt(GrapplesKey);
		seconds = PlayerPrefs.GetFloat(TimeKey);
		meters = PlayerPrefs.GetFloat(HeightKey);
		difficulty = PlayerPrefs.GetInt(DifficultyKey, PlayerPrefs.GetInt("Difficulty", 2));
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	public static void BeginNewGame()
	{
		var run = Ensure();
		run.collected.Clear();
		run.lostHairs = run.grapples = 0;
		PlayerPrefs.DeleteKey(HairKey);
		run.seconds = 0f;
		run.hasRun = true;
		run.meters = 0f;
		run.difficulty = PlayerPrefs.GetInt("Difficulty", 2);
		run.saveTimer = 0f;
		run.running = true;
		run.Save();
	}

	public static void ClearSavedData()
	{
		if (instance != null)
		{
			instance.collected.Clear();
			instance.lostHairs = instance.grapples = 0;
			instance.running = false;
			instance.hasRun = false;
			instance.seconds = instance.meters = instance.saveTimer = 0f;
			instance.difficulty = 2;
		}
		PlayerPrefs.DeleteKey(HairKey);
		PlayerPrefs.DeleteKey(LostHairsKey);
		PlayerPrefs.DeleteKey(GrapplesKey);
		PlayerPrefs.DeleteKey(TimeKey);
		PlayerPrefs.DeleteKey(HeightKey);
		PlayerPrefs.DeleteKey(DifficultyKey);
	}

	public static void SetDifficulty(int value)
	{
		var run = Ensure();
		run.difficulty = Mathf.Clamp(value, 1, 3);
		if (run.hasRun) run.Save();
	}

	public static void ResumeLegacyTime(float savedTime)
	{
		if (PlayerPrefs.HasKey(TimeKey)) return;
		var run = Ensure();
		run.hasRun = true;
		run.seconds = Mathf.Max(0f, savedTime);
		run.Save();
	}

	public static void SaveProgress() => Ensure().Save();

	public static void RecordHairLoss()
	{
		if (instance == null || !instance.running) return;
		instance.lostHairs++;
		instance.Save();
	}

	public static void RecordGrapple()
	{
		if (instance != null && instance.running) instance.grapples++;
	}

	public static void RecordHeight(float height)
	{
		if (instance != null && instance.running)
			instance.meters = Mathf.Max(instance.meters, height);
	}

	public static void Finish()
	{
		var run = Ensure();
		run.running = false;
		run.Save();
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (scene.name == "GameScene" || scene.name == "OpeningMovie")
		{
			hasRun = true;
			running = true;
			if (!PlayerPrefs.HasKey(DifficultyKey))
				difficulty = PlayerPrefs.GetInt("Difficulty", 2);
		}
		else if (scene.name == "Title" || scene.name == "EndingMovie")
		{
			running = false;
			Save();
		}
	}

	private void Update()
	{
		if (!running || Time.timeScale <= 0f) return;
		if (GameManager.Instance != null && !GameManager.Instance.IsPlaying()) return;
		seconds += Time.unscaledDeltaTime;
		saveTimer += Time.unscaledDeltaTime;
		if (saveTimer >= 5f) { saveTimer = 0f; Save(); }
	}

	private void Save()
	{
		if (!hasRun) return;
		PlayerPrefs.SetInt(LostHairsKey, lostHairs);
		PlayerPrefs.SetInt(GrapplesKey, grapples);
		PlayerPrefs.SetFloat(TimeKey, seconds);
		PlayerPrefs.SetFloat(HeightKey, meters);
		PlayerPrefs.SetInt(DifficultyKey, difficulty);
		PlayerPrefs.Save();
	}

	private void OnApplicationPause(bool paused) { if (paused) Save(); }
	private void OnApplicationQuit() => Save();
	private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

	public static string FormatTime(float value)
	{
		int total = Mathf.Max(0, Mathf.FloorToInt(value));
		return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
	}

	public static string DifficultyName => Difficulty == 1 ? "簡単" : Difficulty == 3 ? "難しい" : "普通";
}
