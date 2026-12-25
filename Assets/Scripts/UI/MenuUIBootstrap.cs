using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>シーンに配置したメニューの操作を管理する。</summary>
public sealed class MenuUIBootstrap : MonoBehaviour
{
	[Header("Title")]
	[SerializeField] private GameObject titleLabel;
	[SerializeField] private GameObject difficultyPanel;
	[SerializeField] private Button continueButton;
	[SerializeField] private Button settingsButton;
	[SerializeField] private Button menuButton;
	[SerializeField] private GameObject pausePanel;
	[SerializeField] private Button resumeButton;
	[SerializeField] private Button pauseSettingsButton;
	[SerializeField] private Button travelButton;
	[SerializeField] private Button titleButton;
	[SerializeField] private Button pauseCloseButton;
	[SerializeField] private GameObject settingsPanel;
	[SerializeField] private Slider bgmSlider;
	[SerializeField] private Slider seSlider;
	[SerializeField] private Dropdown screenMode;
	[SerializeField] private Button settingsCloseButton;
	[SerializeField] private GameObject travelPanel;
	[SerializeField] private Button travelStageButton;
	[SerializeField] private Button travelCloseButton;
	[SerializeField] private GameObject confirmPanel;
	[SerializeField] private Button confirmTitleButton;
	[SerializeField] private Button confirmCloseButton;

	private bool isPaused;
	private readonly Dictionary<AudioSource, float> sourceDefaults = new Dictionary<AudioSource, float>();
	private readonly List<GameObject> generatedTravelButtons = new List<GameObject>();

	private void Start()
	{
		if (PlayerPrefs.HasKey("ScreenMode")) Screen.fullScreen = PlayerPrefs.GetInt("ScreenMode") == 0;
		Bind(continueButton, ContinueGame);
		Bind(settingsButton, OpenSettings);
		Bind(menuButton, TogglePause);
		Bind(resumeButton, () => SetPaused(false));
		if (pausePanel != null)
		{
			var checkpointButton = pausePanel.transform.Find("ReturnToCheckpoint");
			if (checkpointButton != null) Bind(checkpointButton.GetComponent<Button>(), ReturnToCheckpoint);
		}
		Bind(pauseSettingsButton, OpenSettings);
		Bind(travelButton, OpenTravelPanel);
		Bind(titleButton, () => confirmPanel.SetActive(true));
		Bind(pauseCloseButton, () => SetPaused(false));
		Bind(settingsCloseButton, SaveSettings);
		Bind(travelCloseButton, CloseTravelPanel);
		Bind(confirmCloseButton, () => confirmPanel.SetActive(false));
		Bind(confirmTitleButton, () => Navigate("Title"));
		if (continueButton != null) continueButton.interactable = CheckpointData.Load(out _, out _);
		if (bgmSlider != null)
		{
			bgmSlider.value = PlayerPrefs.GetFloat("BGM_Volume", 0.5f);
			seSlider.value = PlayerPrefs.GetFloat("SE_Volume", 0.5f);
			screenMode.value = Screen.fullScreen ? 0 : 1;
		}
		ApplyAudioVolumes(PlayerPrefs.GetFloat("BGM_Volume", 0.5f), PlayerPrefs.GetFloat("SE_Volume", 0.5f));
	}

	private void ReturnToCheckpoint()
	{
		if (!isPaused || GameManager.Instance == null) return;
		if (GameManager.Instance.TryReturnToCheckpoint()) SetPaused(false);
	}

	private void OpenTravelPanel()
	{
		if (travelPanel == null) return;
		if (pausePanel != null) pausePanel.SetActive(false);
		travelPanel.SetActive(true);
		if (travelStageButton == null || StageStartPoint.All.Count == 0)
		{
			if (StageStartPoint.All.Count == 0 && travelStageButton != null)
			{
				travelStageButton.onClick.RemoveAllListeners();
				travelStageButton.interactable = false;
			}
			return;
		}
		foreach (var item in generatedTravelButtons) if (item != null) Destroy(item);
		generatedTravelButtons.Clear();
		var stages = new List<StageStartPoint>(StageStartPoint.All);
		stages.Sort((a, b) => a.Order.CompareTo(b.Order));
		for (int i = 0; i < stages.Count; i++)
		{
			var point = stages[i];
			Button button;
			if (i == 0) button = travelStageButton;
			else
			{
				button = Instantiate(travelStageButton, travelStageButton.transform.parent);
				generatedTravelButtons.Add(button.gameObject);
				var rect = button.GetComponent<RectTransform>();
				if (rect != null) rect.anchoredPosition += Vector2.down * (i * (rect.rect.height + 12f));
			}
			button.onClick.RemoveAllListeners();
			bool unlocked = CheckpointData.IsStageUnlocked(point.StageId);
			button.interactable = unlocked;
			var label = button.GetComponentInChildren<TextMeshProUGUI>();
			if (label != null) label.text = unlocked
				? point.LocationTitle : point.LocationTitle + "  （未クリア）";
			StageStartPoint target = point;
			button.onClick.AddListener(() =>
			{
				if (!CheckpointData.IsStageUnlocked(target.StageId)) return;
				target.TravelHere();
				CompleteFastTravel();
			});
		}
	}

	private void CloseTravelPanel()
	{
		if (travelPanel != null) travelPanel.SetActive(false);
		if (pausePanel != null && isPaused) pausePanel.SetActive(true);
	}

	private void CompleteFastTravel()
	{
		if (travelPanel != null) travelPanel.SetActive(false);
		if (settingsPanel != null) settingsPanel.SetActive(false);
		if (confirmPanel != null) confirmPanel.SetActive(false);
		isPaused = false;
		if (pausePanel != null) pausePanel.SetActive(false);
		Time.timeScale = 1f;
	}

	private static void Bind(Button button, UnityEngine.Events.UnityAction action)
	{
		if (button != null) button.onClick.AddListener(action);
	}

	// Titleの各パネルは既存のButtonイベントからも開閉される。
	private void LateUpdate()
	{
		if (titleLabel == null || difficultyPanel == null || continueButton == null) return;

		bool showTitle = !difficultyPanel.activeSelf &&
			(settingsPanel == null || !settingsPanel.activeSelf);
		if (titleLabel.activeSelf != showTitle) titleLabel.SetActive(showTitle);

		var titleMenu = continueButton.transform.parent.gameObject;
		if (titleMenu.activeSelf != showTitle) titleMenu.SetActive(showTitle);
	}

	private void Update()
	{
		if (pausePanel == null) return;
		bool keyboard = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
		bool gamepad = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
		if (!keyboard && !gamepad) return;
		if (settingsPanel.activeSelf) SaveSettings();
		else if (travelPanel != null && travelPanel.activeSelf) CloseTravelPanel();
		else if (confirmPanel.activeSelf) confirmPanel.SetActive(false);
		else TogglePause();
	}

	private void ContinueGame()
	{
		if (CheckpointData.Load(out _, out _)) SceneTransition.Load(SceneLoader.GameSceneName);
	}

	private void TogglePause()
	{
		if (settingsPanel != null && settingsPanel.activeSelf) return;
		if (travelPanel != null && travelPanel.activeSelf) return;
		if (confirmPanel != null && confirmPanel.activeSelf) return;
		SetPaused(!isPaused);
	}

	private void SetPaused(bool paused)
	{
		isPaused = paused;
		if (pausePanel != null) pausePanel.SetActive(paused);
		Time.timeScale = paused ? 0f : 1f;
	}

	private void OpenSettings()
	{
		bgmSlider.value = PlayerPrefs.GetFloat("BGM_Volume", 0.5f);
		seSlider.value = PlayerPrefs.GetFloat("SE_Volume", 0.5f);
		screenMode.value = Screen.fullScreen ? 0 : 1;
		settingsPanel.SetActive(true);
	}

	private void SaveSettings()
	{
		PlayerPrefs.SetFloat("BGM_Volume", bgmSlider.value);
		PlayerPrefs.SetFloat("SE_Volume", seSlider.value);
		PlayerPrefs.SetInt("ScreenMode", screenMode.value);
		Screen.fullScreen = screenMode.value == 0;
		PlayerPrefs.Save();
		ApplyAudioVolumes(bgmSlider.value, seSlider.value);
		settingsPanel.SetActive(false);
	}

	private void Navigate(string scene)
	{
		Time.timeScale = 1f;
		SceneTransition.Load(scene);
	}

	private void ApplyAudioVolumes(float bgm, float se)
	{
		foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
		{
			if (source.GetComponentInParent<StageEnvironmentController>() != null) continue;
			if (!sourceDefaults.ContainsKey(source)) sourceDefaults[source] = source.volume;
			string sourceName = source.gameObject.name.ToLowerInvariant();
			bool isBgm = sourceName.Contains("bgm") || sourceName.Contains("music");
			source.volume = sourceDefaults[source] * (isBgm ? bgm : se);
		}
		StageEnvironmentController.RefreshActiveVolumes();
	}
}
