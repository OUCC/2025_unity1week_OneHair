using System;
using UnityEngine;

public sealed class CheckPoint : MonoBehaviour
{
	[SerializeField] private string stageId;
	[SerializeField] private string checkpointId;
	[SerializeField, Min(1)] private int checkpointOrder = 1;
	[SerializeField] private AudioSource cheackpointSource;
	[SerializeField] private GameObject CheackEffect;

	public string StageId => string.IsNullOrWhiteSpace(stageId) ? CheckpointData.ActiveStageId : stageId.Trim();
	public string PointId => string.IsNullOrWhiteSpace(checkpointId) ? gameObject.name : checkpointId.Trim();
	public int Order => checkpointOrder;

	private void Awake()
	{
		if (cheackpointSource != null)
			GameAudioSettings.Register(cheackpointSource, GameAudioChannel.Effects);
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		var player = other.GetComponentInParent<Player>();
		if (player == null || player.isDead) return;
		var gm = GameManager.Instance;
		if (gm == null) return;
		if (!CheckpointData.SavePoint(StageId, PointId, StageStartPoint.GetOrder(StageId), checkpointOrder, transform.position, gm.time)) return;
		BreakableDamageObject.ResetAll();
		gm.CheckPointPos = transform.position;
		if (cheackpointSource != null && cheackpointSource.clip != null) cheackpointSource.Play();
		else StageEnvironmentController.PlayCheckpoint();
		if (CheckpointNotice.Instance != null) CheckpointNotice.Instance.Show();
		else if (CheackEffect != null)
		{
			CheackEffect.SetActive(true);
			CancelInvoke(nameof(HideLegacyEffect));
			Invoke(nameof(HideLegacyEffect), 2f);
		}
	}

	private void HideLegacyEffect()
	{
		if (CheackEffect != null) CheackEffect.SetActive(false);
	}
}

/// <summary>最奥の復帰地点とステージのクリア状態を独立して保存する。</summary>
public static class CheckpointData
{
	private const string Has = "Progress.HasCheckpoint";
	private const string Stage = "Progress.CheckpointStage";
	private const string Point = "Progress.CheckpointId";
	private const string StageOrder = "Progress.StageOrder";
	private const string PointOrder = "Progress.PointOrder";
	private const string PositionX = "Progress.X";
	private const string PositionY = "Progress.Y";
	private const string PositionZ = "Progress.Z";
	private const string TimeKey = "Progress.Time";
	private const string ClearedIds = "Progress.ClearedStages";
	private const string VisitedIds = "Progress.VisitedStages";
	private static string activeStage;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRuntime() => activeStage = null;

	public static string ActiveStageId => activeStage ?? PlayerPrefs.GetString(Stage, "stage_1");
	public static void SetActiveStage(string id) { if (!string.IsNullOrWhiteSpace(id)) activeStage = id.Trim(); }
	public static string SavedStageId => PlayerPrefs.GetString(Stage, "stage_1");
	public static string SavedPointId => PlayerPrefs.GetString(Point, "");

	public static bool SavePoint(string stageId, string pointId, int stageOrder, int pointOrder, Vector3 position, float time)
	{
		MigrateLegacy();
		if (string.IsNullOrWhiteSpace(stageId) || string.IsNullOrWhiteSpace(pointId)) return false;
		if (PlayerPrefs.GetInt(Has, 0) != 0 && SavedStageId == stageId)
		{
			int oldPoint = PlayerPrefs.GetInt(PointOrder);
			if (pointOrder <= oldPoint) return false;
		}
		// 保存先を前のステージへ戻す場合も、旧セーブから推定したクリア状態を保持する。
		if (PlayerPrefs.GetInt(Has, 0) != 0 && stageOrder < PlayerPrefs.GetInt(StageOrder))
		{
			foreach (var stage in StageStartPoint.All)
				if (stage != null && IsStageCleared(stage.StageId)) MarkStageCleared(stage.StageId);
		}
		PlayerPrefs.SetInt(Has, 1);
		PlayerPrefs.SetString(Stage, stageId);
		PlayerPrefs.SetString(Point, pointId);
		PlayerPrefs.SetInt(StageOrder, stageOrder);
		PlayerPrefs.SetInt(PointOrder, pointOrder);
		PlayerPrefs.SetFloat(PositionX, position.x);
		PlayerPrefs.SetFloat(PositionY, position.y);
		PlayerPrefs.SetFloat(PositionZ, position.z);
		PlayerPrefs.SetFloat(TimeKey, time);
		PlayerPrefs.Save();
		if (GameManager.Instance) GameManager.Instance.RefreshRoute();
		return true;
	}

	public static bool Load(out Vector3 position, out float time)
	{
		MigrateLegacy();
		position = new Vector3(PlayerPrefs.GetFloat(PositionX), PlayerPrefs.GetFloat(PositionY), PlayerPrefs.GetFloat(PositionZ));
		time = PlayerPrefs.GetFloat(TimeKey);
		return PlayerPrefs.GetInt(Has, 0) != 0;
	}

	// ID設定前のセーブを、同じ位置にある現在のチェックポイントへ結び直す。
	public static void RebindSavedPointAtPosition(Vector3 position)
	{
		if (!string.IsNullOrEmpty(SavedPointId))
		{
			foreach (var point in UnityEngine.Object.FindObjectsByType<CheckPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
				if (point.StageId == SavedStageId && point.PointId == SavedPointId) return;
			if (SavedPointId == StageStartPoint.StartPointId) return;
		}
		foreach (var point in UnityEngine.Object.FindObjectsByType<CheckPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			if (Vector3.Distance(point.transform.position, position) > 0.1f) continue;
			PlayerPrefs.SetString(Stage, point.StageId);
			PlayerPrefs.SetString(Point, point.PointId);
			PlayerPrefs.SetInt(StageOrder, StageStartPoint.GetOrder(point.StageId));
			PlayerPrefs.SetInt(PointOrder, point.Order);
			PlayerPrefs.Save();
			return;
		}
	}

	public static bool IsStageCleared(string id)
	{
		if (string.IsNullOrEmpty(id)) return false;
		if (PlayerPrefs.GetInt("Progress.Clear." + id, 0) != 0) return true;
		// 旧セーブにはクリアフラグが無い。後続ステージへの到達から前のステージを復元する。
		int order = StageStartPoint.GetOrder(id);
		return PlayerPrefs.GetInt(Has, 0) != 0 && order > 0 && order < PlayerPrefs.GetInt(StageOrder);
	}

	public static bool IsStageUnlocked(string id)
	{
		return !string.IsNullOrEmpty(id) && (StageStartPoint.GetOrder(id) == 1 ||
			PlayerPrefs.GetInt("Progress.Visited." + id, 0) != 0 ||
			(PlayerPrefs.GetInt(Has, 0) != 0 && SavedStageId == id) || IsStageCleared(id));
	}

	public static void MarkStageVisited(string id)
	{
		if (string.IsNullOrWhiteSpace(id) || PlayerPrefs.GetInt("Progress.Visited." + id, 0) != 0) return;
		PlayerPrefs.SetInt("Progress.Visited." + id, 1);
		PlayerPrefs.SetString(VisitedIds, PlayerPrefs.GetString(VisitedIds, "") + id + "|");
		PlayerPrefs.Save();
	}

	public static void MarkStageCleared(string id)
	{
		if (string.IsNullOrWhiteSpace(id) || PlayerPrefs.GetInt("Progress.Clear." + id, 0) != 0) return;
		PlayerPrefs.SetInt("Progress.Clear." + id, 1);
		PlayerPrefs.SetString(ClearedIds, PlayerPrefs.GetString(ClearedIds, "") + id + "|");
		PlayerPrefs.Save();
	}

	private static void MigrateLegacy()
	{
		if (PlayerPrefs.GetInt(Has, 0) != 0 || !PlayerPrefs.HasKey("ActiveStageId")) return;
		string stage = PlayerPrefs.GetString("ActiveStageId");
		bool oldGlobal = stage == "default" && PlayerPrefs.GetInt("HasCheckpoint", 0) != 0;
		string suffix = oldGlobal ? "" : "_" + stage;
		if (PlayerPrefs.GetInt("HasCheckpoint" + suffix, 0) == 0) return;
		PlayerPrefs.SetInt(Has, 1);
		PlayerPrefs.SetString(Stage, stage);
		PlayerPrefs.SetString(Point, "");
		PlayerPrefs.SetInt(StageOrder, StageStartPoint.OrderFromId(stage));
		PlayerPrefs.SetInt(PointOrder, 0);
		PlayerPrefs.SetFloat(PositionX, PlayerPrefs.GetFloat("CheckpointX" + suffix));
		PlayerPrefs.SetFloat(PositionY, PlayerPrefs.GetFloat("CheckpointY" + suffix));
		PlayerPrefs.SetFloat(PositionZ, PlayerPrefs.GetFloat("CheckpointZ" + suffix));
		PlayerPrefs.SetFloat(TimeKey, PlayerPrefs.GetFloat("CheckpointTime" + suffix));
		PlayerPrefs.Save();
	}

	/// <summary>新しいゲームを明示的に開始するときに呼ぶ。</summary>
	public static void Clear()
	{
		Player.ResetDeathHistory();
		foreach (var id in PlayerPrefs.GetString("CheckpointStageIds", "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
			foreach (var key in new[] { "CheckpointX", "CheckpointY", "CheckpointZ", "CheckpointTime", "HasCheckpoint" })
				PlayerPrefs.DeleteKey(key + "_" + id);
		foreach (var key in new[] { "ActiveStageId", "CheckpointStageIds", "CheckpointX", "CheckpointY", "CheckpointZ", "CheckpointTime", "HasCheckpoint" })
			PlayerPrefs.DeleteKey(key);
		foreach (var id in PlayerPrefs.GetString(ClearedIds, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
			PlayerPrefs.DeleteKey("Progress.Clear." + id);
		foreach (var id in PlayerPrefs.GetString(VisitedIds, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
			PlayerPrefs.DeleteKey("Progress.Visited." + id);
		foreach (var key in new[] { Has, Stage, Point, StageOrder, PointOrder, PositionX, PositionY, PositionZ, TimeKey, ClearedIds, VisitedIds })
			PlayerPrefs.DeleteKey(key);
		activeStage = null;
		PlayerPrefs.Save();
	}
}
