using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>Android・iOS の GameScene にのみ表示するマルチタッチ操作。</summary>
public sealed class MobilePlayerControls : MonoBehaviour
{
	public static MobilePlayerControls Active { get; private set; }
	public Vector2 Aim { get; private set; }
	public bool HairHeld { get; private set; }
	private bool jump, hairPress;
	[SerializeField] private RectTransform safeRoot, knob;
	[SerializeField] private CanvasGroup group;
	private Rect lastSafeArea;
	private int lastWidth, lastHeight;
	private const int NoPointer = int.MinValue;
	private int stickPointer = NoPointer, hairPointer = NoPointer;
	[SerializeField] private RectTransform stickRect;
	private readonly HashSet<MonoBehaviour> nearbyInteractions = new HashSet<MonoBehaviour>();
	private int interactionFrame = -1;
	private bool pendingHairHold;
	private float hairDownTime;
	[SerializeField, Min(0.05f)] private float interactionHoldSeconds = 0.2f;
	public bool InteractionPressed => Time.frameCount == interactionFrame;
	private bool mobile;

	private static bool IsTouchPlatform() => Application.platform == RuntimePlatform.Android ||
		Application.platform == RuntimePlatform.IPhonePlayer;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void ConfigureTouchPlatforms()
	{
		if (!IsTouchPlatform()) return;
		Screen.autorotateToPortrait = false;
		Screen.autorotateToPortraitUpsideDown = false;
		Screen.autorotateToLandscapeLeft = true;
		Screen.autorotateToLandscapeRight = true;
		Screen.orientation = ScreenOrientation.AutoRotation;
		Application.targetFrameRate = 60;
	}

	private void Awake()
	{
		mobile = IsTouchPlatform();
		if (!mobile)
		{
			group.alpha = 0f;
			group.blocksRaycasts = false;
			group.interactable = false;
			return;
		}
		Active = this;
		UpdateSafeArea();
	}

	private void Update()
	{
		if (!mobile) return;
		if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafeArea) UpdateSafeArea();
		bool enabledNow = Time.timeScale > 0f && (GameManager.Instance == null || GameManager.Instance.IsPlaying());
		group.alpha = enabledNow ? 1f : 0f;
		group.blocksRaycasts = enabledNow;
		if (!enabledNow) ClearPointers();
		nearbyInteractions.RemoveWhere(item => item == null);
		if (enabledNow && pendingHairHold && hairPointer != NoPointer &&
		    Time.unscaledTime - hairDownTime >= interactionHoldSeconds)
		{
			pendingHairHold = false;
			HairHeld = true;
			hairPress = true;
		}
	}

	private void UpdateSafeArea()
	{
		lastWidth = Screen.width;
		lastHeight = Screen.height;
		lastSafeArea = Screen.safeArea;
		if (lastWidth <= 0 || lastHeight <= 0) return;
		safeRoot.anchorMin = new Vector2(lastSafeArea.xMin / lastWidth, lastSafeArea.yMin / lastHeight);
		safeRoot.anchorMax = new Vector2(lastSafeArea.xMax / lastWidth, lastSafeArea.yMax / lastHeight);
		safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
	}

	internal void PointerDown(int role, PointerEventData e)
	{
		if (group == null || !group.blocksRaycasts) return;
		if (role == 0 && stickPointer == NoPointer) { stickPointer = e.pointerId; MoveStick(e); }
		if (role == 1 && hairPointer == NoPointer)
		{
			hairPointer = e.pointerId;
			if (nearbyInteractions.Count > 0)
			{
				// 看板・ゴーストの近くではタップを操作に使い、長押しで髪も伸ばせる。
				interactionFrame = Time.frameCount + 1;
				pendingHairHold = true;
				hairDownTime = Time.unscaledTime;
			}
			else { HairHeld = true; hairPress = true; }
		}
		if (role == 2) jump = true;
	}

	internal void PointerMove(int role, PointerEventData e)
	{
		if (role == 0 && stickPointer == e.pointerId) MoveStick(e);
	}

	internal void PointerUp(int role, PointerEventData e)
	{
		if (role == 0 && stickPointer == e.pointerId) { stickPointer = NoPointer; knob.anchoredPosition = Vector2.zero; }
		if (role == 1 && hairPointer == e.pointerId) { hairPointer = NoPointer; HairHeld = false; pendingHairHold = false; }
	}

	private void MoveStick(PointerEventData e)
	{
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(stickRect, e.position, e.pressEventCamera, out var local)) return;
		Vector2 v = Vector2.ClampMagnitude(local / (stickRect.rect.width * .5f), 1f);
		knob.anchoredPosition = v * (stickRect.rect.width * .32f);
		if (v.sqrMagnitude >= .15f * .15f) Aim = v.normalized;
	}

	public bool ConsumeJump() { bool value = jump; jump = false; return value; }
	public bool ConsumeHairPress() { bool value = hairPress; hairPress = false; return value; }
	public void SetInteractionNearby(MonoBehaviour target, bool nearby)
	{
		if (target == null) return;
		if (nearby) nearbyInteractions.Add(target);
		else nearbyInteractions.Remove(target);
	}
	public void SetInitialAim(Vector2 direction)
	{
		if (Aim.sqrMagnitude < .01f) Aim = direction.normalized;
	}

	private void ClearPointers()
	{
		stickPointer = hairPointer = NoPointer;
		HairHeld = hairPress = jump = false;
		pendingHairHold = false;
		if (knob != null) knob.anchoredPosition = Vector2.zero;
	}

	private void OnApplicationFocus(bool focus) { if (!focus) ClearPointers(); }
	private void OnApplicationPause(bool paused)
	{
		if (!paused) return;
		ClearPointers();
		var menu = FindFirstObjectByType<MenuUIBootstrap>();
		if (menu != null) menu.PauseForMobileInterruption();
	}

	private void OnDestroy()
	{
		if (Active == this) Active = null;
	}
}
