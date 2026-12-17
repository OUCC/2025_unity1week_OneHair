using System.Collections.Generic;
using UnityEngine;

/// <summary>各ステージに配置する開始地点兼、侵入フラグ。</summary>
[RequireComponent(typeof(Collider2D))]
public sealed class StageStartPoint : MonoBehaviour
{
	[SerializeField] private string stageId = "stage_1";
	[SerializeField] private string locationTitle = "STAGE 1";
	[SerializeField] private string subtitle;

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
		if (!other.CompareTag("Player")) return;
		CheckpointData.SetActiveStage(StageId);
		if (!CheckpointData.Load(StageId, out Vector3 savedPosition, out _))
		{
			float time = GameManager.Instance != null ? GameManager.Instance.time : 0f;
			CheckpointData.SaveStageStart(StageId, StartPosition, time);
			savedPosition = StartPosition;
		}
		PlayerPrefs.Save();
		if (GameManager.Instance != null) GameManager.Instance.CheckPointPos = savedPosition;
		ShowTitleOnce();
	}

	public void TravelHere()
	{
		// 再訪時は場所名をもう一度表示できるよう、このステージだけ表示済み状態を解除。
		displayedStageTitles.Remove(StageId);
		CheckpointData.SetActiveStage(StageId);
		float time = GameManager.Instance != null ? GameManager.Instance.time : 0f;
		CheckpointData.SaveStageStart(StageId, StartPosition, time);
		var player = GameObject.FindGameObjectWithTag("Player");
		if (player != null)
		{
			var body = player.GetComponent<Rigidbody2D>();
			if (body != null) { body.position = StartPosition; body.linearVelocity = Vector2.zero; }
			player.transform.position = StartPosition;
		}
		if (GameManager.Instance != null) GameManager.Instance.CheckPointPos = StartPosition;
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
