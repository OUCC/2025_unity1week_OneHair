using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SkipHoldArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
	private CutSceneController controller;
	private int pointer = int.MinValue;

	public void Initialize(CutSceneController owner) => controller = owner;

	public void OnPointerDown(PointerEventData e)
	{
		if (pointer != int.MinValue) return;
		pointer = e.pointerId;
		if (controller != null) controller.SetTouchHeld(true);
	}

	public void OnPointerUp(PointerEventData e)
	{
		if (pointer != e.pointerId) return;
		Release();
	}

	private void OnDisable() => Release();

	private void Release()
	{
		pointer = int.MinValue;
		if (controller != null) controller.SetTouchHeld(false);
	}
}
