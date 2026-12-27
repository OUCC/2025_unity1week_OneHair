using UnityEngine;
using UnityEngine.EventSystems;

public sealed class MobileControlPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
	[SerializeField] private MobilePlayerControls owner;
	[SerializeField] private int role;
	public void OnPointerDown(PointerEventData e) { if (owner != null) owner.PointerDown(role, e); }
	public void OnPointerUp(PointerEventData e) { if (owner != null) owner.PointerUp(role, e); }
	public void OnDrag(PointerEventData e) { if (owner != null) owner.PointerMove(role, e); }
}
