using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public sealed class SaveResetPanel : MonoBehaviour
{
    [SerializeField] private Button resetButton;
    [SerializeField] private GameObject confirmation;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;
    private UnityAction reset;
    private bool bound;

    public bool IsConfirming => confirmation != null && confirmation.activeSelf;

    public void Initialize(UnityAction onReset)
    {
        reset = onReset;
        if (bound) return;
        bound = true;
        if (resetButton != null) resetButton.onClick.AddListener(Open);
        if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        Cancel();
    }

    private void Open()
    {
        if (confirmation != null) confirmation.SetActive(true);
    }

    private void Confirm()
    {
        Cancel();
        reset?.Invoke();
    }

    public void Cancel()
    {
        if (confirmation != null) confirmation.SetActive(false);
    }
}
