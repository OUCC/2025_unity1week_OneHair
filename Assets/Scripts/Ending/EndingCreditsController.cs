using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>TimelineのSignalで開始するスタッフロールとエンディングUI。</summary>
public sealed class EndingCreditsController : MonoBehaviour
{
	[SerializeField] private RectTransform creditsContent;
	[SerializeField] private RectTransform viewport;
	[SerializeField] private float scrollSpeed = 65f;
	[SerializeField] private GameObject endLabel;
	[SerializeField] private Button returnToTitleButton;
	[SerializeField] private string titleSceneName = "Title";
	[SerializeField] private TextMeshProUGUI resultText;

	private bool scrolling;
	private bool completed;

	private void Awake()
	{
		if (endLabel != null) endLabel.SetActive(false);
		if (resultText != null) resultText.gameObject.SetActive(false);
		if (returnToTitleButton != null)
		{
			returnToTitleButton.gameObject.SetActive(false);
			returnToTitleButton.onClick.AddListener(ReturnToTitle);
		}
	}

	/// <summary>Signal Receiverから呼び出す。</summary>
	public void StartCredits()
	{
		if (creditsContent == null || viewport == null)
		{
			Debug.LogError("スタッフロールのContentとViewportを設定してください。", this);
			return;
		}
		completed = false;
		creditsContent.anchoredPosition = new Vector2(creditsContent.anchoredPosition.x, -creditsContent.rect.height);
		if (endLabel != null) endLabel.SetActive(false);
		if (resultText != null) resultText.gameObject.SetActive(false);
		if (returnToTitleButton != null) returnToTitleButton.gameObject.SetActive(false);
		scrolling = true;
	}

	private void Update()
	{
		if (!scrolling || completed) return;
		creditsContent.anchoredPosition += Vector2.up * (scrollSpeed * Time.unscaledDeltaTime);

		var contentCorners = new Vector3[4];
		var viewportCorners = new Vector3[4];
		creditsContent.GetWorldCorners(contentCorners);
		viewport.GetWorldCorners(viewportCorners);
		if (contentCorners[0].y > viewportCorners[1].y) CompleteCredits();
	}

	public void SkipToEnd()
	{
		scrolling = false;
		completed = true;
		if (viewport != null) viewport.gameObject.SetActive(false);
		if (endLabel != null) endLabel.SetActive(true);
		ShowResults();
		if (returnToTitleButton != null) returnToTitleButton.gameObject.SetActive(true);
	}

	private void CompleteCredits()
	{
		completed = true;
		scrolling = false;
		if (endLabel != null) endLabel.SetActive(true);
		ShowResults();
		if (returnToTitleButton != null) returnToTitleButton.gameObject.SetActive(true);
	}

	private void ShowResults()
	{
		if (endLabel == null) return;
		if (resultText == null)
		{
			var template = endLabel.GetComponentInChildren<TextMeshProUGUI>(true);
			if (template == null || endLabel.transform.parent == null) return;
			var go = new GameObject("Run Results", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
			go.transform.SetParent(endLabel.transform.parent, false);
			var rect = go.GetComponent<RectTransform>();
			rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
			rect.anchoredPosition = new Vector2(0f, -100f);
			rect.sizeDelta = new Vector2(850f, 180f);
			resultText = go.GetComponent<TextMeshProUGUI>();
			var creditsFont = creditsContent != null ? creditsContent.GetComponentInChildren<TextMeshProUGUI>(true) : null;
			resultText.font = creditsFont != null ? creditsFont.font : template.font;
			resultText.fontSize = 36f;
			resultText.alignment = TextAlignmentOptions.Center;
			resultText.color = Color.white;
			resultText.raycastTarget = false;
			if (returnToTitleButton != null)
			{
				var buttonRect = returnToTitleButton.transform as RectTransform;
				if (buttonRect != null) buttonRect.anchoredPosition = new Vector2(0f, -300f);
			}
		}
		resultText.text = $"到達高度  {RunSummary.MaxMeters:F1} m\n総プレイ時間  {RunSummary.FormatTime(RunSummary.TotalSeconds)}\n難易度  {RunSummary.DifficultyName}";
		resultText.gameObject.SetActive(true);
	}

	public void ReturnToTitle()
	{
		Time.timeScale = 1f;
		SceneManager.LoadScene(titleSceneName);
	}
}
