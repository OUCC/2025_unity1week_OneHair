using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using unityroom.Api;
using System.Data.Common;
using System.Collections;

public class GameManager : MonoBehaviour
{
	public static GameManager Instance;
	public Vector2 CheckPointPos;

	public enum GameState
	{
		Playing,
		Clear,
		GameOver
	}

	[Header("Game State")]
	public GameState currentState = GameState.Playing;
	public float time;
	public int score;

	[Header("Height Score")]
	public float playerHeight;
	private int currentscore = 0;
	public float maxHeight;

	[Header("UI")]
	[SerializeField] private GameObject FinUI;
	[SerializeField] private GameObject clearUI;
	[SerializeField] private GameObject gameOverUI;
	[SerializeField] private TextMeshProUGUI timeText;
	[SerializeField] private TextMeshProUGUI scoreText;
	[SerializeField] private TextMeshProUGUI heightText;
	[SerializeField] private Player player;

	[SerializeField] private float heightOffset = 0f;
	private const float HeightOriginCorrection = 0.88f;

	private Transform playerTransform;
	private RouteProgressGauge route;
	public float RouteProgress => route ? route.Progress : 0f;

	public void RefreshRoute()
	{
		if (route) route.Refresh(currentState == GameState.Clear);
	}

	private Coroutine readySound;

	private void Awake()
	{
		// DontDestroyOnLoadで保持
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}
		Instance = this;

	}

	private void Start()
	{
		if (heightText != null) heightText.gameObject.SetActive(false);
		if (scoreText != null) scoreText.gameObject.SetActive(false);
		InitializeCheckpoint();
		route = FindFirstObjectByType<RouteProgressGauge>(FindObjectsInactive.Include);
		RefreshRoute();
		QueuePlayerReadySound();
	}

	private void InitializeCheckpoint()
	{
		// チェックポイントデータがあれば復元
		if (CheckpointData.Load(out Vector3 savedPos, out float savedTime) && player != null)
		{
			RunSummary.ResumeLegacyTime(savedTime);
			CheckpointData.RebindSavedPointAtPosition(savedPos);
			var stage = StageStartPoint.Find(CheckpointData.SavedStageId);
			CheckpointData.SetActiveStage(CheckpointData.SavedStageId);
			CheckpointData.MarkStageVisited(CheckpointData.SavedStageId);
			if (CheckpointData.SavedPointId == StageStartPoint.StartPointId && stage != null)
				savedPos = stage.StartPosition;
			else
			{
				foreach (var point in FindObjectsByType<CheckPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
					if (point.StageId == CheckpointData.SavedStageId && point.PointId == CheckpointData.SavedPointId)
					{ savedPos = point.transform.position; break; }
			}
			var body = player.GetComponent<Rigidbody2D>();
			if (body != null) { body.position = savedPos; body.linearVelocity = Vector2.zero; }
			player.transform.position = savedPos;
			player.MarkArrival();
			CheckPointPos = savedPos;
			time = savedTime;
			StageEnvironmentController.Apply(stage);
		}
		else if (player != null)
		{
			CheckPointPos = player.transform.position;
			var stage = StageStartPoint.Find("stage_1");
			if (stage != null)
			{
				CheckpointData.MarkStageVisited(stage.StageId);
				CheckpointData.SetActiveStage(stage.StageId);
				CheckpointData.SavePoint(stage.StageId, StageStartPoint.StartPointId, stage.Order, 0, stage.StartPosition, time);
				StageEnvironmentController.Apply(stage);
			}
		}
	}

	// 復元とスポーンが完了し、操作を再開できるフレームで鳴らす。
	public void QueuePlayerReadySound()
	{
		if (readySound != null) StopCoroutine(readySound);
		readySound = StartCoroutine(PlayWhenPlayerReady());
	}

	private IEnumerator PlayWhenPlayerReady()
	{
		yield return null;
		while (player != null && currentState == GameState.Playing)
		{
			var body = player.GetComponent<Rigidbody2D>();
			if (player.isActiveAndEnabled && !player.isDead && Time.timeScale > 0f &&
				(body == null || body.simulated))
			{
				ButtonSE.PlayGameStart();
				break;
			}
			yield return null;
		}
		readySound = null;
	}

	private void Update()
	{
		if (currentState != GameState.Playing) return;

		time += Time.deltaTime;

		if (playerTransform == null)
			FindPlayer();

		if (playerTransform != null)
		{
			float worldHeight = playerTransform.position.y + heightOffset;
			float currentHeight = worldHeight + HeightOriginCorrection;
			playerHeight = currentHeight;
			score = Mathf.RoundToInt(RouteProgress * 100f);
			if (score > currentscore)
			{
				currentscore = score;
			}
			if (worldHeight < -5.0f)
			{
				if (player != null) player.Die();
				else GameOver();
			}


		}

		if (timeText != null)
			timeText.text = "時間：" + time.ToString("F2") + " 秒";


	}

	void FindPlayer()
	{
		GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
		if (playerObj != null)
			playerTransform = playerObj.transform;
	}

	public void ClearGame()
	{
		if (currentState != GameState.Playing) return;
		currentState = GameState.Clear;
		RefreshRoute();
		RunSummary.Finish();
		if (FinUI != null) FinUI.SetActive(true);
		if (clearUI != null) clearUI.SetActive(true);
		score = 100;
		CheckpointData.MarkStageCleared(CheckpointData.ActiveStageId);
		UnityroomApiClient.Instance.SendScore(1, score, ScoreboardWriteMode.HighScoreDesc);
	}

	public void GameOver()
	{
		if (currentState != GameState.Playing) return;
		if (player != null)
		{
			player.Die();
			return;
		}
		CompleteGameOver();
	}

	public void CompleteGameOver()
	{
		if (currentState != GameState.Playing) return;
		currentState = GameState.GameOver;
		if (FinUI != null) FinUI.SetActive(true);
		if (gameOverUI != null) gameOverUI.SetActive(true);
		if (FinUI != null && FinUI.TryGetComponent<GameFinPresentation>(out var presentation))
			presentation.ShowGameOver();
		//UnityroomApiClient.Instance.SendScore(1, score, ScoreboardWriteMode.HighScoreDesc);
	}

	public bool TryReturnToCheckpoint()
	{
		if (!IsPlaying() || player == null) return false;
		player.Respawn();
		return true;
	}

	public void ClearGameData()
	{
		CheckpointData.Clear();
	}

	public bool IsPlaying()
	{
		return currentState == GameState.Playing;
	}

	public bool CanOpenPauseMenu => currentState == GameState.Playing &&
		(player == null || !player.isDead);
}
