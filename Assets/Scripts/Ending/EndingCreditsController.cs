using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>TimelineのSignalで開始するスタッフロールとエンディングUI。</summary>
public sealed class EndingCreditsController : MonoBehaviour
{
	[SerializeField] private RectTransform creditsContent;
	[SerializeField] private RectTransform viewport;
	[SerializeField] private float scrollSpeed = 65f;
	[SerializeField] private GameObject endLabel;
	[SerializeField] private Button returnToTitleButton;
	[SerializeField] private string titleSceneName = "Title";

	private bool scrolling;
	private bool completed;

	private void Awake()
	{
		if (endLabel != null) endLabel.SetActive(false);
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
		if (returnToTitleButton != null) returnToTitleButton.gameObject.SetActive(true);
	}

	private void CompleteCredits()
	{
		completed = true;
		scrolling = false;
		if (endLabel != null) endLabel.SetActive(true);
		if (returnToTitleButton != null) returnToTitleButton.gameObject.SetActive(true);
	}

	public void ReturnToTitle()
	{
		Time.timeScale = 1f;
		SceneManager.LoadScene(titleSceneName);
	}
}
