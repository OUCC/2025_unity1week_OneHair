using UnityEngine;

/// <summary>毛魂ゲージの表示に合わせて高さ表示を移動する。</summary>
public sealed class HealthBarLayout : MonoBehaviour
{
	[SerializeField] private RectTransform heightPlate;
	[SerializeField] private RectTransform heightLabel;
	[SerializeField] private float hiddenOffset;

	private bool shifted;

	private void OnEnable()
	{
		if (shifted) Shift(-hiddenOffset);
		shifted = false;
	}
	private void OnDisable()
	{
		Shift(hiddenOffset);
		shifted = true;
	}

	private void Shift(float offset)
	{
		if (heightPlate != null) heightPlate.anchoredPosition += Vector2.up * offset;
		if (heightLabel != null) heightLabel.anchoredPosition += Vector2.up * offset;
	}
}
