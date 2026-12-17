using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>シーンに配置した場所名UIを表示する。</summary>
public sealed class StageLocationTitle : MonoBehaviour
{
	[SerializeField] private CanvasGroup canvasGroup;
	[SerializeField] private TextMeshProUGUI titleText;
	[SerializeField] private TextMeshProUGUI subtitleText;
	[SerializeField] private float fadeInDuration = 0.35f;
	[SerializeField] private float visibleDuration = 2.1f;
	[SerializeField] private float fadeOutDuration = 0.7f;

	private Coroutine animation;

	private void Awake()
	{
		if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
		if (titleText == null || subtitleText == null)
		{
			var texts = GetComponentsInChildren<TextMeshProUGUI>(true);
			if (texts.Length > 0 && titleText == null) titleText = texts[0];
			if (texts.Length > 1 && subtitleText == null) subtitleText = texts[1];
		}
		if (canvasGroup != null) canvasGroup.alpha = 0f;
	}

	public void Show(string title, string subtitle)
	{
		if (canvasGroup == null || titleText == null || subtitleText == null)
		{
			Debug.LogWarning("StageLocationTitle の CanvasGroup とテキストを設定してください。", this);
			return;
		}

		titleText.text = title;
		subtitleText.text = subtitle;
		if (animation != null) StopCoroutine(animation);
		animation = StartCoroutine(Play());
	}

	private IEnumerator Play()
	{
		float elapsed = 0f;
		while (elapsed < fadeInDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			canvasGroup.alpha = fadeInDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / fadeInDuration);
			yield return null;
		}
		canvasGroup.alpha = 1f;
		if (visibleDuration > 0f) yield return new WaitForSecondsRealtime(visibleDuration);
		elapsed = 0f;
		while (elapsed < fadeOutDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			canvasGroup.alpha = fadeOutDuration <= 0f ? 0f : 1f - Mathf.Clamp01(elapsed / fadeOutDuration);
			yield return null;
		}
		canvasGroup.alpha = 0f;
		animation = null;
	}
}
