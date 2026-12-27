using UnityEngine;
using UnityEngine.EventSystems;

public sealed class MobileControlPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
	[SerializeField] private MobilePlayerControls owner;
	[SerializeField] private int role;
	public void OnPointerDown(PointerEventData e)
	{
		if (owner == null) return;
		owner.PointerDown(role, e);
		if (TryGetComponent<ButtonSE>(out var sound)) sound.Play();
	}
	public void OnPointerUp(PointerEventData e) { if (owner != null) owner.PointerUp(role, e); }
	public void OnDrag(PointerEventData e) { if (owner != null) owner.PointerMove(role, e); }
}
