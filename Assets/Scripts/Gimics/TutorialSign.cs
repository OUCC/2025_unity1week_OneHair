using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(CircleCollider2D))]
public class TutorialSign : MonoBehaviour
{
    [SerializeField, TextArea(2, 5)] private string tutorialMessage;
    [SerializeField, TextArea(2, 5)] private string androidMessage;
    [SerializeField] private Text interactionPrompt;
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private Text messageText;
    [Header("表示時間")]
    [SerializeField] private GhostReplayTrigger linkedGhost;
    [SerializeField, Min(0.1f)] private float defaultDisplaySeconds = 5f;
    [SerializeField, Min(0f)] private float afterPlaybackSeconds = 1f;

    private bool playerInRange;
    private float remaining;
    private bool initialized;

    private void Start()
    {
        if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
        {
            if (!string.IsNullOrWhiteSpace(androidMessage)) tutorialMessage = androidMessage;
            if (interactionPrompt != null) interactionPrompt.text = "髪ボタンで表示";
        }
        if (linkedGhost == null)
        {
            float nearest = float.MaxValue;
            foreach (var ghost in FindObjectsByType<GhostReplayTrigger>(FindObjectsSortMode.None))
            {
                float distance = (ghost.transform.position - transform.position).sqrMagnitude;
                if (distance < nearest) { nearest = distance; linkedGhost = ghost; }
            }
        }
        initialized = true;
        Subscribe();
    }

    private void OnEnable()
    {
        GameOverlayPriority.Changed += RefreshVisibility;
        if (initialized) Subscribe();
    }
    private void Subscribe() { if (linkedGhost != null) linkedGhost.PlaybackStarted += OnPlaybackStarted; }
    private void OnPlaybackStarted(float duration)
    {
        remaining = 0f;
        ShowMessage(duration + afterPlaybackSeconds);
    }

    private void ShowMessage(float duration)
    {
        if (messagePanel == null || messageText == null || string.IsNullOrWhiteSpace(tutorialMessage)) return;
        messageText.text = tutorialMessage;
        remaining = Mathf.Max(remaining, duration);
        GameOverlayPriority.SetTutorial(this, true);
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        if (messagePanel != null)
            messagePanel.SetActive(remaining > 0f && !GameOverlayPriority.IsPaused);
    }

    private void EndMessage()
    {
        remaining = 0f;
        if (messagePanel != null) messagePanel.SetActive(false);
        GameOverlayPriority.SetTutorial(this, false);
    }

    private void Update()
    {
        if (GameOverlayPriority.IsPaused) return;
        if (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            if (remaining <= 0f) EndMessage();
        }
        if (!playerInRange || (messagePanel != null && messagePanel.activeSelf) || string.IsNullOrWhiteSpace(tutorialMessage))
        {
            return;
        }

        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        if ((MobilePlayerControls.Active != null && MobilePlayerControls.Active.InteractionPressed) ||
            (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame)) ||
            (gamepad != null && (gamepad.buttonWest.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame)))
        {
            if (MobilePlayerControls.Active == null) ButtonSE.PlayTutorialClick();
            ShowMessage(defaultDisplaySeconds);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            MobilePlayerControls.Active?.SetInteractionNearby(this, true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            MobilePlayerControls.Active?.SetInteractionNearby(this, false);
        }
    }

    private void OnDisable()
    {
        GameOverlayPriority.Changed -= RefreshVisibility;
        if (linkedGhost != null) linkedGhost.PlaybackStarted -= OnPlaybackStarted;
        HideMessage();
    }

    private void HideMessage()
    {
        playerInRange = false;
        EndMessage();
        MobilePlayerControls.Active?.SetInteractionNearby(this, false);
    }
}
