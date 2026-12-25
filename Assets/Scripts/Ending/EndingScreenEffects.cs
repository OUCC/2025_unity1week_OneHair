using UnityEngine;
using UnityEngine.UI;

/// <summary>TimelineのAnimation Trackから黒帯とホワイトアウトを動かす。</summary>
public sealed class EndingScreenEffects : MonoBehaviour
{
	[SerializeField] private RectTransform topBar;
	[SerializeField] private RectTransform bottomBar;
	[SerializeField] private Image whiteoutImage;
	[SerializeField, Range(0f, 1f)] private float letterboxProgress;
	[SerializeField, Range(0f, 1f)] private float whiteoutAlpha;
	[SerializeField, Min(0f)] private float barHeight = 100f;

	private void Awake()
	{
		Apply();
		if (whiteoutImage != null)
		{
			var color = whiteoutImage.color;
			color.a = 0f;
			whiteoutImage.color = color;
		}
	}

	private void LateUpdate() => Apply();

	private void Apply()
	{
		float hiddenOffset = barHeight * (1f - letterboxProgress);
		if (topBar != null) topBar.anchoredPosition = new Vector2(topBar.anchoredPosition.x, hiddenOffset);
		if (bottomBar != null) bottomBar.anchoredPosition = new Vector2(bottomBar.anchoredPosition.x, -hiddenOffset);
		if (whiteoutImage != null)
		{
			var color = whiteoutImage.color;
			color.a = whiteoutAlpha;
			whiteoutImage.color = color;
		}
	}

	public float LetterboxProgress
	{
		get => letterboxProgress;
		set => letterboxProgress = Mathf.Clamp01(value);
	}

	public float WhiteoutAlpha
	{
		get => whiteoutAlpha;
		set => whiteoutAlpha = Mathf.Clamp01(value);
	}
}
