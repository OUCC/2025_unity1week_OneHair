using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>ゲームオーバー時だけ、既存の終了画面を再挑戦パネルに切り替える。</summary>
public sealed class GameFinPresentation : MonoBehaviour
{
	[SerializeField] private GameObject legacyContent;
	[SerializeField] private GameObject retryPanel;
	[SerializeField] private Button retryButton;
	[SerializeField] private Button titleButton;

	private void Awake()
	{
		if (retryButton != null) retryButton.onClick.AddListener(Retry);
		if (titleButton != null) titleButton.onClick.AddListener(GoToTitle);
	}

	public void ShowGameOver()
	{
		if (legacyContent != null) legacyContent.SetActive(false);
		if (retryPanel != null) retryPanel.SetActive(true);
	}

	private void Retry()
	{
		Time.timeScale = 1f;
		SceneTransition.Load(SceneManager.GetActiveScene().name);
	}

	private void GoToTitle()
	{
		Time.timeScale = 1f;
		SceneTransition.Load("Title");
	}
}
