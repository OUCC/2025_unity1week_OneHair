using System.Collections.Generic;
using UnityEngine;

/// <summary>各ステージに配置する開始地点兼、侵入フラグ。</summary>
[RequireComponent(typeof(Collider2D))]
public sealed class StageStartPoint : MonoBehaviour
{
	[SerializeField] private string stageId = "stage_1";
	[SerializeField] private string locationTitle = "STAGE 1";
	[SerializeField] private string subtitle;
	[SerializeField, Min(1)] private int stageOrder;
	[Header("Stage Environment")]
	[SerializeField] private GameObject backgroundSet;
	[SerializeField] private AudioClip ambience;
	[SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.5f;
	[SerializeField] private bool overrideSkyColors;
	[SerializeField] private Color skyTop = Color.blue;
	[SerializeField] private Color skyBottom = Color.cyan;

	private static readonly List<StageStartPoint> points = new List<StageStartPoint>();
	private static readonly HashSet<string> displayedStageTitles = new HashSet<string>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRuntimeState()
	{
		points.Clear();
		displayedStageTitles.Clear();
	}
	public string StageId => string.IsNullOrWhiteSpace(stageId) ? gameObject.name : stageId.Trim();
	public string LocationTitle => locationTitle;
	public Vector3 StartPosition => transform.position;
	public int Order => stageOrder > 0 ? stageOrder : OrderFromId(StageId);
	public GameObject BackgroundSet => backgroundSet;
	public AudioClip Ambience => ambience;
	public float AmbienceVolume => ambienceVolume;
	public bool OverrideSkyColors => overrideSkyColors;
	public Color SkyTop => skyTop;
	public Color SkyBottom => skyBottom;
	public const string StartPointId = "start";

	public static int OrderFromId(string id)
	{
		if (string.IsNullOrEmpty(id)) return 0;
		int i = id.Length;
		while (i > 0 && char.IsDigit(id[i - 1])) i--;
		return i < id.Length && int.TryParse(id.Substring(i), out int n) ? n : 0;
	}

	public static int GetOrder(string id)
	{
		foreach (var point in points) if (point != null && point.StageId == id) return point.Order;
		return OrderFromId(id);
	}

	public static StageStartPoint Find(string id)
	{
		foreach (var point in points) if (point != null && point.StageId == id) return point;
		return null;
	}

	private void OnEnable() { if (!points.Contains(this)) points.Add(this); }
	private void OnDisable() { points.Remove(this); }
	public static IReadOnlyList<StageStartPoint> All => points;

	private void Awake()
	{
		var trigger = GetComponent<Collider2D>();
		trigger.isTrigger = true;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (other.GetComponentInParent<Player>() == null) return;
		EnterStage(true);
		ShowTitleOnce();
	}

	private void EnterStage(bool naturalEntry)
	{
		CheckpointData.MarkStageVisited(StageId);
		var previous = Find(CheckpointData.ActiveStageId);
		if (naturalEntry && previous != null && Order == previous.Order + 1)
			CheckpointData.MarkStageCleared(previous.StageId);
		CheckpointData.SetActiveStage(StageId);
		float time = GameManager.Instance != null ? GameManager.Instance.time : 0f;
		bool hasSavedPoint = CheckpointData.Load(out _, out _);
		bool saveStart = !hasSavedPoint || (naturalEntry && Order > GetOrder(CheckpointData.SavedStageId));
		if (saveStart && CheckpointData.SavePoint(StageId, StartPointId, Order, 0, StartPosition, time))
		{
			BreakableDamageObject.ResetAll();
			if (GameManager.Instance != null) GameManager.Instance.CheckPointPos = StartPosition;
			if (naturalEntry && CheckpointNotice.Instance != null) CheckpointNotice.Instance.Show();
		}
		StageEnvironmentController.Apply(this);
	}

	public void TravelHere()
	{
		if (!CheckpointData.IsStageUnlocked(StageId)) return;
		var player = GameObject.FindGameObjectWithTag("Player");
		if (player == null) return;
		var playerController = player.GetComponent<Player>();
		if (playerController != null) playerController.PrepareForFastTravel();
		// 再訪時は場所名をもう一度表示できるよう、このステージだけ表示済み状態を解除。
		displayedStageTitles.Remove(StageId);
		EnterStage(false);
		var body = player.GetComponent<Rigidbody2D>();
		if (body != null) { body.position = StartPosition; body.linearVelocity = Vector2.zero; }
		player.transform.position = StartPosition;
		if (playerController != null) playerController.MarkArrival();
		var camera = Camera.main;
		if (camera != null && camera.TryGetComponent<CameraFollow>(out var follow))
			follow.SnapToTarget();
		ShowTitleOnce();
	}

	private void ShowTitleOnce()
	{
		if (displayedStageTitles.Add(StageId))
		{
			var titleUi = FindFirstObjectByType<StageLocationTitle>();
			if (titleUi != null) titleUi.Show(locationTitle, subtitle);
			else Debug.LogWarning("StageLocationTitle がシーンにありません。場所名UIのPrefabをシーンに配置してください。", this);
		}
	}
}
