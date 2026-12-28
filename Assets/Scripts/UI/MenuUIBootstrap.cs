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
	[SerializeField] private RectTransform titlePortrait;
	[SerializeField] private float difficultyPortraitX;
	[SerializeField] private Button continueButton;
	[SerializeField] private Button settingsButton;
	[SerializeField] private Button menuButton;
	[SerializeField] private GameObject pausePanel;
	[SerializeField] private GameObject pauseShade;
	[SerializeField] private Button resumeButton;
	[SerializeField] private Button pauseSettingsButton;
	[SerializeField] private Button travelButton;
	[SerializeField] private Button titleButton;
	[SerializeField] private Button pauseCloseButton;
	[SerializeField] private GameObject settingsPanel;
	[SerializeField] private Slider bgmSlider;
	[SerializeField] private Slider seSlider;
	[SerializeField] private Button settingsCloseButton;
	[SerializeField] private GameObject travelPanel;
	[SerializeField] private Button travelStageButton;
	[SerializeField] private Button travelCloseButton;
	[SerializeField] private GameObject confirmPanel;
	[SerializeField] private Button confirmTitleButton;
	[SerializeField] private Button confirmCloseButton;

	private SaveResetPanel saveResetPanel;
	private bool isPaused;
	private float titlePortraitX;
	private readonly List<GameObject> generatedTravelButtons = new List<GameObject>();

	private void Start()
	{
		if (titlePortrait != null) titlePortraitX = titlePortrait.anchoredPosition.x;
		Bind(continueButton, ContinueGame);
		Bind(settingsButton, OpenSettings);
		if (titleLabel != null && continueButton != null)
		{
			var exit = continueButton.transform.parent.Find("ExitButton");
			if (exit != null) Bind(exit.GetComponent<Button>(), QuitGame);
		}
		Bind(menuButton, TogglePause);
		Bind(resumeButton, () => SetPaused(false));
		if (pausePanel != null)
		{
			var checkpointButton = pausePanel.transform.Find("ReturnToCheckpoint");
			if (checkpointButton != null) Bind(checkpointButton.GetComponent<Button>(), ReturnToCheckpoint);
		}
		Bind(pauseSettingsButton, OpenSettings);
		Bind(travelButton, OpenTravelPanel);
		Bind(titleButton, () => ShowSubmenu(confirmPanel, true));
		Bind(pauseCloseButton, () => SetPaused(false));
		Bind(settingsCloseButton, SaveSettings);
		if (settingsPanel != null)
		{
			saveResetPanel = settingsPanel.GetComponent<SaveResetPanel>();
			if (saveResetPanel != null) saveResetPanel.Initialize(ResetSave);
		}
		Bind(travelCloseButton, CloseTravelPanel);
		Bind(confirmCloseButton, () => ShowSubmenu(confirmPanel, false));
		Bind(confirmTitleButton, () => Navigate("Title"));
		if (continueButton != null) continueButton.interactable = CheckpointData.Load(out _, out _);
		AudioSettingsPanel.Setup(bgmSlider, seSlider);
		if (bgmSlider != null)
		{
			bgmSlider.SetValueWithoutNotify(GameAudioSettings.Get(GameAudioSettings.Bgm));
			if (seSlider != null) seSlider.value = PlayerPrefs.GetFloat("SE_Volume", 0.5f);
		}
		GameAudioSettings.Refresh();
	}

	private void ReturnToCheckpoint()
	{
		if (!isPaused || GameManager.Instance == null) return;
		if (GameManager.Instance.TryReturnToCheckpoint()) SetPaused(false);
	}

	private void OpenTravelPanel()
	{
		if (travelPanel == null) return;
		ShowSubmenu(travelPanel, true);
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
			ButtonSE.BindIfNeeded(button);
			bool unlocked = CheckpointData.IsStageUnlocked(point.StageId);
			button.interactable = unlocked;
			var label = button.GetComponentInChildren<TextMeshProUGUI>();
			if (label != null) label.text = unlocked
				? point.LocationTitle : point.LocationTitle + "  （未到達）";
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
		ShowSubmenu(travelPanel, false);
	}

	private void ShowSubmenu(GameObject panel, bool visible)
	{
		if (panel == null) return;
		if (pausePanel != null && isPaused) pausePanel.SetActive(!visible);
		panel.SetActive(visible);
	}

	private void CompleteFastTravel()
	{
		if (travelPanel != null) travelPanel.SetActive(false);
		if (settingsPanel != null) settingsPanel.SetActive(false);
		if (confirmPanel != null) confirmPanel.SetActive(false);
		SetPaused(false);
	}

	private static void Bind(Button button, UnityEngine.Events.UnityAction action)
	{
		if (button != null) button.onClick.AddListener(action);
	}

	// Titleの各パネルは既存のButtonイベントからも開閉される。
	private void LateUpdate()
	{
		if (titleLabel == null || difficultyPanel == null || continueButton == null) return;
		if (titlePortrait != null)
		{
			var position = titlePortrait.anchoredPosition;
			float x = difficultyPanel.activeSelf ? difficultyPortraitX : titlePortraitX;
			if (position.x != x) titlePortrait.anchoredPosition = new Vector2(x, position.y);
		}

		bool showTitle = !difficultyPanel.activeSelf &&
			(settingsPanel == null || !settingsPanel.activeSelf);
		if (titleLabel.activeSelf != showTitle) titleLabel.SetActive(showTitle);

		var titleMenu = continueButton.transform.parent.gameObject;
		if (titleMenu.activeSelf != showTitle) titleMenu.SetActive(showTitle);
	}

	private void Update()
	{
		if (pausePanel != null && GameManager.Instance != null)
		{
			bool canPause = GameManager.Instance.CanOpenPauseMenu;
			if (menuButton != null && menuButton.gameObject.activeSelf != canPause)
				menuButton.gameObject.SetActive(canPause);
			if (!canPause)
			{
				if (isPaused)
				{
					if (settingsPanel != null) settingsPanel.SetActive(false);
					if (travelPanel != null) travelPanel.SetActive(false);
					if (confirmPanel != null) confirmPanel.SetActive(false);
					SetPaused(false);
				}
				return;
			}
		}
		bool keyboard = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
		bool gamepad = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
		if (!keyboard && !gamepad) return;
		if (saveResetPanel != null && saveResetPanel.IsConfirming) { saveResetPanel.Cancel(); return; }
		if (pausePanel == null) return;
		if (settingsPanel != null && settingsPanel.activeSelf) SaveSettings();
		else if (travelPanel != null && travelPanel.activeSelf) CloseTravelPanel();
		else if (confirmPanel.activeSelf) ShowSubmenu(confirmPanel, false);
		else TogglePause();
	}

	private void ContinueGame()
	{
		if (CheckpointData.Load(out _, out _))
		{
			SceneTransition.Load(SceneLoader.GameSceneName);
		}
	}

	private static void QuitGame()
	{
		Time.timeScale = 1f;
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}

	private void TogglePause()
	{
		if (GameManager.Instance != null && !GameManager.Instance.CanOpenPauseMenu) return;
		if (settingsPanel != null && settingsPanel.activeSelf) return;
		if (travelPanel != null && travelPanel.activeSelf) return;
		if (confirmPanel != null && confirmPanel.activeSelf) return;
		SetPaused(!isPaused);
	}

	public void PauseForMobileInterruption()
	{
		if (GameManager.Instance != null && !GameManager.Instance.CanOpenPauseMenu) return;
		if (pausePanel != null && !isPaused) SetPaused(true);
	}

	private void SetPaused(bool paused)
	{
		isPaused = paused;
		GameOverlayPriority.SetPaused(paused);
		if (pauseShade != null) pauseShade.SetActive(paused);
		if (pausePanel != null) pausePanel.SetActive(paused);
		Time.timeScale = paused ? 0f : 1f;
	}

	private void OnDisable()
	{
		if (!isPaused) return;
		isPaused = false;
		GameOverlayPriority.SetPaused(false);
		Time.timeScale = 1f;
	}

	private void OpenSettings()
	{
		if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(GameAudioSettings.Get(GameAudioSettings.Bgm));
		if (seSlider != null) seSlider.value = PlayerPrefs.GetFloat("SE_Volume", 0.5f);
		ShowSubmenu(settingsPanel, true);
	}

	private void ResetSave()
	{
		CheckpointData.Clear();
		RunSummary.ClearSavedData();
		FaceSaveData.ClearSavedData();
		PlayerPrefs.DeleteKey(CutSceneController.GameClearedKey);
		PlayerPrefs.DeleteKey(CutSceneController.OpeningSeenKey);
		PlayerPrefs.DeleteKey("Difficulty");
		PlayerPrefs.Save();
		if (continueButton != null) continueButton.interactable = false;
		ShowSubmenu(settingsPanel, false);
		if (pausePanel != null)
		{
			SetPaused(false);
			SceneTransition.Load("Title");
		}
	}

	private void SaveSettings()
	{
		if (bgmSlider != null) PlayerPrefs.SetFloat("BGM_Volume", bgmSlider.value);
		if (seSlider != null) PlayerPrefs.SetFloat("SE_Volume", seSlider.value);
		PlayerPrefs.Save();
		GameAudioSettings.Refresh();
		ShowSubmenu(settingsPanel, false);
	}

	private void Navigate(string scene)
	{
		Time.timeScale = 1f;
		SceneTransition.Load(scene);
	}

}
