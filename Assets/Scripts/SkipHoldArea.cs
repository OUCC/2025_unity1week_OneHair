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
		if (controller != null)
		{
			controller.SetTouchHeld(true);
			controller.AddSkipPress();
		}
	}

	public void OnPointerUp(PointerEventData e)
	{
		if (pointer != e.pointerId) return;
		Release();
	}

	private void OnDisable() => Release();

	private void OnApplicationFocus(bool focused)
	{
		if (!focused) Release();
	}

	private void OnApplicationPause(bool paused)
	{
		if (paused) Release();
	}

	private void Release()
	{
		pointer = int.MinValue;
		if (controller != null) controller.SetTouchHeld(false);
	}
}
