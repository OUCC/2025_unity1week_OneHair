using UnityEngine;

/// <summary>縦に並べた髪束RectTransformを継ぎ目なく循環させる。</summary>
public sealed class EndingLoopScroller : MonoBehaviour
{
	[SerializeField] private RectTransform[] segments;
	[SerializeField, Min(0.01f)] private float segmentHeight = 1000f;
	[SerializeField] private float scrollSpeed = 180f;
	[SerializeField] private bool scrollUp = true;

	private bool scrolling;

	public void BeginScroll() => scrolling = true;
	public void StopScroll() => scrolling = false;

	private void Update()
	{
		if (!scrolling || segments == null || segments.Length == 0) return;
		float delta = scrollSpeed * (scrollUp ? 1f : -1f) * Time.unscaledDeltaTime;
		float cycleHeight = segmentHeight * segments.Length;

		foreach (var segment in segments)
		{
			if (segment == null) continue;
			Vector2 position = segment.anchoredPosition;
			position.y += delta;
			if (scrollUp && position.y >= segmentHeight) position.y -= cycleHeight;
			else if (!scrollUp && position.y <= -segmentHeight) position.y += cycleHeight;
			segment.anchoredPosition = position;
		}
	}
}
