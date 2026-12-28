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

	private bool isSkippable;
	private float currentHoldTime;
	private bool isCompleted;
	private bool skipExecuted;
	private bool touchHeld;
	private EndingMovieSequence endingSequence;

	private void Start()
	{
		endingSequence = GetComponent<EndingMovieSequence>();
		ApplyCustomFaceNarration();
		isSkippable = endingSequence != null || PlayerPrefs.GetInt(GameClearedKey, 0) == 1;
		if (SkipUI != null) SkipUI.SetActive(isSkippable);
		if (gaugeImage != null) gaugeImage.fillAmount = 0f;
		if (Application.platform == RuntimePlatform.Android && SkipUI != null)
		{
			if (EventSystem.current == null)
				new GameObject("Movie Touch EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
			var hitArea = SkipUI.AddComponent<Image>();
			hitArea.color = Color.clear;
			hitArea.raycastTarget = true;
			SkipUI.AddComponent<SkipHoldArea>().Initialize(this);
			foreach (var label in SkipUI.GetComponentsInChildren<TMP_Text>(true))
				if (label.text.Contains("スキップ")) label.text = "長押しでスキップ";
			foreach (var label in SkipUI.GetComponentsInChildren<Text>(true))
				if (label.text.Contains("スキップ")) label.text = "長押しでスキップ";
		}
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
			currentHoldTime = Mathf.Max(0f, currentHoldTime - Time.unscaledDeltaTime * holdDuration * decaySpeed);
			UpdateGaugeUI();
		}
	}

	public void SetTouchHeld(bool held) => touchHeld = held;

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
