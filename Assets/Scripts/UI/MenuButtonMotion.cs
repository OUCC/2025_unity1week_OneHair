using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>選択と押下の手応えを、ポーズ中も表示する。</summary>
[RequireComponent(typeof(Button))]
public sealed class MenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
	IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
	private Button button;
	private Vector3 baseScale;
	private bool hovered, selected, pressed;
	private float submitUntil, velocity;
	private float scale = 1f;

	private void Awake()
	{
		button = GetComponent<Button>();
		baseScale = transform.localScale;
	}

	private void OnDisable()
	{
		hovered = selected = pressed = false;
		submitUntil = velocity = 0f;
		scale = 1f;
		transform.localScale = baseScale;
	}

	public void OnPointerEnter(PointerEventData e) => hovered = true;
	public void OnPointerExit(PointerEventData e) => hovered = false;
	public void OnPointerDown(PointerEventData e)
	{
		if (e.button == PointerEventData.InputButton.Left) pressed = true;
	}
	public void OnPointerUp(PointerEventData e)
	{
		if (e.button == PointerEventData.InputButton.Left) pressed = false;
	}
	public void OnSelect(BaseEventData e) => selected = !(e is PointerEventData);
	public void OnDeselect(BaseEventData e) => selected = false;
	public void OnSubmit(BaseEventData e) => submitUntil = Time.unscaledTime + 0.09f;

	private void Update()
	{
		bool down = pressed || Time.unscaledTime < submitUntil;
		float target = !button.IsInteractable() ? 1f : down ? 0.965f : hovered || selected ? 1.022f : 1f;
		if (scale == target) return;
		scale = Mathf.SmoothDamp(scale, target, ref velocity, down ? 0.035f : 0.065f,
			Mathf.Infinity, Time.unscaledDeltaTime);
		if (Mathf.Abs(scale - target) < 0.001f)
		{
			scale = target;
			velocity = 0f;
		}
		transform.localScale = baseScale * scale;
	}
}
