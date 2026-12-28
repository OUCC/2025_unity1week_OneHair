using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Playables;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

/// <summary>ゴールクリア済みの場合だけカットシーンのホールドスキップを許可する。</summary>
public sealed class CutSceneController : MonoBehaviour
{
	public const string GameClearedKey = "GameCleared";
	public const string OpeningSeenKey = "OpeningSeen";

	[Header("設定")]
	[SerializeField, Min(0.1f)] private float holdDuration = 2f;
	[SerializeField, Min(0f)] private float decaySpeed = 2f;
	[SerializeField] private string skipSceneName = "Title";
	[SerializeField] private bool skipToSpaceEnd;
	[SerializeField] private PlayableDirector endingDirector;
	[SerializeField] private EndingHairGrowthController endingHairController;
	[SerializeField] private EndingCreditsController endingCreditsController;

	[Header("UI参照")]
	[SerializeField] private Image gaugeImage;
	[SerializeField] private GameObject SkipUI;
	[SerializeField] private TMP_FontAsset skipFont;

	private static bool openingInProgress;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void InstallOpeningHistory()
	{
		openingInProgress = false;
		SceneManager.sceneLoaded -= RecordOpeningCompletion;
		SceneManager.sceneLoaded += RecordOpeningCompletion;
	}

	private static void RecordOpeningCompletion(Scene scene, LoadSceneMode mode)
	{
		if (mode != LoadSceneMode.Single) return;
		if (openingInProgress && scene.name == "GameScene")
		{
			PlayerPrefs.SetInt(OpeningSeenKey, 1);
			PlayerPrefs.Save();
		}
		openingInProgress = false;
	}

	private bool isSkippable;
	private float currentHoldTime;
	private bool isCompleted;
	private bool skipExecuted;
	private bool touchHeld;
	private float lastSkipPress = float.NegativeInfinity;
	private RectTransform skipRect;
	private int screenWidth, screenHeight;
	private EndingMovieSequence endingSequence;

	private void Start()
	{
		endingSequence = GetComponent<EndingMovieSequence>();
		ApplyCustomFaceNarration();
		bool isOpening = SceneManager.GetActiveScene().name == "OpeningMovie";
		isSkippable = endingSequence != null || (isOpening
			? PlayerPrefs.GetInt(OpeningSeenKey, 0) == 1
			: PlayerPrefs.GetInt(GameClearedKey, 0) == 1);
		if (isOpening) openingInProgress = true;
		if (SkipUI != null) SkipUI.SetActive(isSkippable);
		if (gaugeImage != null) gaugeImage.fillAmount = 0f;
		if (SkipUI == null) return;
		bool touch = Application.platform == RuntimePlatform.Android ||
		             Application.platform == RuntimePlatform.IPhonePlayer;
		skipRect = SkipUI.GetComponent<RectTransform>();
		if (skipRect == null) return;
		var oldLabel = SkipUI.GetComponentInChildren<TMP_Text>(true);
		var font = skipFont != null ? skipFont : oldLabel != null ? oldLabel.font : null;
		gaugeImage = CutsceneSkipStyle.Build(skipRect, font, touch);
		PositionSkipUI(touch);
		{
			var events = EventSystem.current;
			if (events == null)
				events = new GameObject("Movie Touch EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
			var input = events.GetComponent<InputSystemUIInputModule>();
			if (input == null) input = events.gameObject.AddComponent<InputSystemUIInputModule>();
			if (input.actionsAsset == null) input.AssignDefaultActions();
			var legacy = events.GetComponent<StandaloneInputModule>();
			if (legacy != null) legacy.enabled = false;
			var canvas = skipRect.GetComponentInParent<Canvas>();
			if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
				canvas.gameObject.AddComponent<GraphicRaycaster>();
			var area = SkipUI.GetComponent<SkipHoldArea>();
			if (area == null) area = SkipUI.AddComponent<SkipHoldArea>();
			area.Initialize(this);
		}
	}

	private void PositionSkipUI(bool touch)
	{
		if (skipRect == null) return;
		var canvas = skipRect.GetComponentInParent<Canvas>();
		float scale = canvas != null ? Mathf.Max(.01f, canvas.scaleFactor) : 1f;
		Rect safe = touch ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
		skipRect.anchoredPosition = new Vector2(32 + safe.xMin / scale, 24 + safe.yMin / scale);
		screenWidth = Screen.width;
		screenHeight = Screen.height;
	}

	// 任意画像を使う場合は、主人公を二人称で語る。
	private void ApplyCustomFaceNarration()
	{
		var scene = SceneManager.GetActiveScene();
		if (scene.name != "OpeningMovie" || FaceSaveData.Mode != FaceMode.CustomFace) return;

		foreach (var root in scene.GetRootGameObjects())
		{
			foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
			{
				label.text = label.text.Replace("その男の頭には", "あなたの頭には")
					.Replace("男は", "あなたは");
			}
			foreach (var label in root.GetComponentsInChildren<Text>(true))
			{
				label.text = label.text.Replace("その男の頭には", "あなたの頭には")
					.Replace("男は", "あなたは");
			}
		}
	}

	private void Update()
	{
		if (skipRect != null && (screenWidth != Screen.width || screenHeight != Screen.height))
			PositionSkipUI(Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer);
		if (!isSkippable || skipExecuted) return;

		if (touchHeld || (Keyboard.current != null && Keyboard.current.sKey.isPressed))
		{
			if (isCompleted) return;
			currentHoldTime += Time.unscaledDeltaTime;
			if (currentHoldTime >= holdDuration)
			{
				currentHoldTime = holdDuration;
				isCompleted = true;
				UpdateGaugeUI();
				SkipCutScene();
			}
			else UpdateGaugeUI();
		}
		else
		{
			isCompleted = false;
			if (Time.unscaledTime - lastSkipPress > 0.6f)
				currentHoldTime = Mathf.Max(0f, currentHoldTime - Time.unscaledDeltaTime * holdDuration * decaySpeed);
			UpdateGaugeUI();
		}
	}

	public void SetTouchHeld(bool held) => touchHeld = held;

	public void AddSkipPress()
	{
		if (!isSkippable || skipExecuted || isCompleted) return;
		lastSkipPress = Time.unscaledTime;
		currentHoldTime = Mathf.Min(holdDuration, currentHoldTime + holdDuration * .125f);
		UpdateGaugeUI();
		if (currentHoldTime >= holdDuration)
		{
			isCompleted = true;
			SkipCutScene();
		}
	}

	private void UpdateGaugeUI()
	{
		if (gaugeImage != null) gaugeImage.fillAmount = Mathf.Clamp01(currentHoldTime / holdDuration);
	}

	private void SkipCutScene()
	{
		if (endingSequence != null)
		{
			DismissSkipUI();
			Time.timeScale = 1f;
			endingSequence.SkipToEnd();
			return;
		}

		if (skipToSpaceEnd)
		{
			if (endingDirector == null || endingHairController == null || endingCreditsController == null)
			{
				Debug.LogError("EndingMovieのスキップ先を設定してください。", this);
				return;
			}

			endingDirector.time = endingDirector.duration > 0.01d ? endingDirector.duration - 0.01d : 0d;
			endingDirector.Evaluate();
			endingDirector.Pause();
			HideSkipUI();
			Time.timeScale = 1f;
			endingHairController.SkipToSpaceEnd();
			endingCreditsController.SkipToEnd();
			return;
		}

		HideSkipUI();
		Time.timeScale = 1f;
		SceneManager.LoadScene(skipSceneName == "Stage1" ? "GameScene" : skipSceneName);
	}

	public void DismissSkipUI() => HideSkipUI();

	private void HideSkipUI()
	{
		skipExecuted = true;
		touchHeld = false;
		if (SkipUI != null) SkipUI.SetActive(false);
		if (gaugeImage != null) gaugeImage.fillAmount = 0f;
	}
}
