using UnityEngine;

/// <summary>タイトルの雲をステージ背景と同じ速度で横に流す。</summary>
public sealed class TitleClouds : MonoBehaviour
{
	[SerializeField] private RectTransform repeat;
	[SerializeField] private float scrollSpeed = .008f;
	private RectTransform strip;
	private float offset;

	private void Awake() => strip = (RectTransform)transform;

	private void Update()
	{
		offset = Mathf.Repeat(offset + Time.deltaTime * scrollSpeed, 1f);
		float width = strip.rect.width;
		strip.anchoredPosition = Vector2.right * (offset * width);
		repeat.anchoredPosition = Vector2.right * (offset * width);
	}
}
