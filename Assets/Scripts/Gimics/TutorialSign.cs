using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(CircleCollider2D))]
public class TutorialSign : MonoBehaviour
{
    [SerializeField, TextArea(2, 5)] private string tutorialMessage;
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private Text messageText;

    private bool playerInRange;

    private void Update()
    {
        if (!playerInRange || messagePanel.activeSelf || string.IsNullOrWhiteSpace(tutorialMessage))
        {
            return;
        }

        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        if ((keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame)) ||
            (gamepad != null && (gamepad.buttonWest.wasPressedThisFrame || gamepad.buttonNorth.wasPressedThisFrame)))
        {
            messageText.text = tutorialMessage;
            messagePanel.SetActive(true);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            HideMessage();
        }
    }

    private void OnDisable()
    {
        HideMessage();
    }

    private void HideMessage()
    {
        playerInRange = false;
        if (messagePanel != null)
        {
            messagePanel.SetActive(false);
        }
    }
}
