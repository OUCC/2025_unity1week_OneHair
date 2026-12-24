using UnityEngine;

public class CheckPoint : MonoBehaviour
{
	[SerializeField] private GameManager GM;
	[SerializeField] private AudioSource cheackpointSource;
	[SerializeField] private GameObject CheackEffect;

	void Start()
	{
		GM = GameManager.Instance;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (GM == null) return;

		if (other.CompareTag("Player"))
		{
			CheckpointData.Save(CheckpointData.ActiveStageId, transform.position, GM.time, out bool isNewCheckpoint);

			if (isNewCheckpoint)
			{
				GM.CheckPointPos = transform.position;
				cheackpointSource.Play();
				CheackEffect.SetActive(true);
			}
		}
	}
}

public static class CheckpointData
{
	private const string ACTIVE_STAGE = "ActiveStageId";
	private const string STAGE_IDS = "CheckpointStageIds";
	private const string CHECKPOINT_X = "CheckpointX";
	private const string CHECKPOINT_Y = "CheckpointY";
	private const string CHECKPOINT_Z = "CheckpointZ";
	private const string CHECKPOINT_TIME = "CheckpointTime";
	private const string HAS_CHECKPOINT = "HasCheckpoint";

	public static void Save(Vector3 position, float time, out bool isNewCheckpoint)
	{
		Save("default", position, time, out isNewCheckpoint);
	}

	public static void Save(string stageId, Vector3 position, float time, out bool isNewCheckpoint)
	{
		isNewCheckpoint = false;
		stageId = NormalizeStageId(stageId);
		RegisterStage(stageId);

		// 既存のチェックポイントをロード
		bool hasExisting = Load(stageId, out Vector3 existingPos, out float existingTime);

		// 既存チェックポイントがあり、新しい位置が低い場合は更新しない
		if (hasExisting && position.y < existingPos.y)
		{
			isNewCheckpoint = false;
			return;
		}

		// 新しいチェックポイントを保存
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_X), position.x);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_Y), position.y);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_Z), position.z);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_TIME), time);
		PlayerPrefs.SetInt(Key(stageId, HAS_CHECKPOINT), 1);
		PlayerPrefs.SetString(ACTIVE_STAGE, stageId);
		PlayerPrefs.Save();

		isNewCheckpoint = true;
	}

	public static void SaveStageStart(string stageId, Vector3 position, float time)
	{
		stageId = NormalizeStageId(stageId);
		RegisterStage(stageId);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_X), position.x);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_Y), position.y);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_Z), position.z);
		PlayerPrefs.SetFloat(Key(stageId, CHECKPOINT_TIME), time);
		PlayerPrefs.SetInt(Key(stageId, HAS_CHECKPOINT), 1);
		PlayerPrefs.SetString(ACTIVE_STAGE, stageId);
		PlayerPrefs.Save();
	}

	public static bool Load(out Vector3 position, out float time)
	{
		return Load(PlayerPrefs.GetString(ACTIVE_STAGE, "default"), out position, out time);
	}

	public static bool Load(string stageId, out Vector3 position, out float time)
	{
		stageId = NormalizeStageId(stageId);
		// 既存セーブとの互換性: ステージID導入前のセーブを初回だけ読み取る。
		if (stageId == "default" && PlayerPrefs.GetInt(HAS_CHECKPOINT, 0) != 0)
		{
			position = new Vector3(PlayerPrefs.GetFloat(CHECKPOINT_X), PlayerPrefs.GetFloat(CHECKPOINT_Y), PlayerPrefs.GetFloat(CHECKPOINT_Z));
			time = PlayerPrefs.GetFloat(CHECKPOINT_TIME);
			return true;
		}
		if (PlayerPrefs.GetInt(Key(stageId, HAS_CHECKPOINT), 0) == 0)
		{
			position = Vector3.zero;
			time = 0f;
			return false;
		}

		position = new Vector3(
			PlayerPrefs.GetFloat(Key(stageId, CHECKPOINT_X), 0f),
			PlayerPrefs.GetFloat(Key(stageId, CHECKPOINT_Y), 0f),
			PlayerPrefs.GetFloat(Key(stageId, CHECKPOINT_Z), 0f)
		);
		time = PlayerPrefs.GetFloat(Key(stageId, CHECKPOINT_TIME), 0f);
		return true;
	}

	public static string ActiveStageId => PlayerPrefs.GetString(ACTIVE_STAGE, "default");
	public static void SetActiveStage(string stageId) => PlayerPrefs.SetString(ACTIVE_STAGE, NormalizeStageId(stageId));

	private static string NormalizeStageId(string stageId) => string.IsNullOrWhiteSpace(stageId) ? "default" : stageId.Trim();
	private static string Key(string stageId, string key) => $"{key}_{stageId}";
	private static void RegisterStage(string stageId)
	{
		var ids = new System.Collections.Generic.HashSet<string>(PlayerPrefs.GetString(STAGE_IDS, "").Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));
		if (ids.Add(stageId)) PlayerPrefs.SetString(STAGE_IDS, string.Join("|", ids));
	}

	public static void Clear()
	{
		PlayerPrefs.DeleteKey(CHECKPOINT_X); // 旧形式のデータも消す
		PlayerPrefs.DeleteKey(CHECKPOINT_Y);
		PlayerPrefs.DeleteKey(CHECKPOINT_Z);
		PlayerPrefs.DeleteKey(CHECKPOINT_TIME);
		PlayerPrefs.DeleteKey(HAS_CHECKPOINT);
		// 全ステージ分を PlayerPrefs から削除
		foreach (string stageId in PlayerPrefs.GetString(STAGE_IDS, "").Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries))
		{
			PlayerPrefs.DeleteKey(Key(stageId, CHECKPOINT_X));
			PlayerPrefs.DeleteKey(Key(stageId, CHECKPOINT_Y));
			PlayerPrefs.DeleteKey(Key(stageId, CHECKPOINT_Z));
			PlayerPrefs.DeleteKey(Key(stageId, CHECKPOINT_TIME));
			PlayerPrefs.DeleteKey(Key(stageId, HAS_CHECKPOINT));
		}
		PlayerPrefs.DeleteKey(ACTIVE_STAGE);
		PlayerPrefs.DeleteKey(STAGE_IDS);
		PlayerPrefs.Save();
	}
}
