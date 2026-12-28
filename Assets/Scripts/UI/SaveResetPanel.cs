using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections.Generic;

public sealed class SaveResetPanel : MonoBehaviour
{
    [SerializeField] private Button resetButton;
    [SerializeField] private GameObject confirmation;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;
    private UnityAction reset;
    private bool bound;
    private readonly List<GameObject> hiddenSettings = new List<GameObject>();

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
        if (confirmation == null || confirmation.activeSelf) return;
        hiddenSettings.Clear();
        foreach (Transform child in transform)
        {
            if (child.gameObject == confirmation) continue;
            if (child.name == "Frame")
            {
                var header = child.Find("AudioHeader");
                if (header != null) HideSetting(header.gameObject);
                continue;
            }
            HideSetting(child.gameObject);
        }
        confirmation.SetActive(true);
    }

    private void HideSetting(GameObject item)
    {
        if (!item.activeSelf) return;
        hiddenSettings.Add(item);
        item.SetActive(false);
    }

    private void Confirm()
    {
        Cancel();
        reset?.Invoke();
    }

    public void Cancel()
    {
        if (confirmation != null) confirmation.SetActive(false);
        foreach (var item in hiddenSettings) if (item != null) item.SetActive(true);
        hiddenSettings.Clear();
    }
}
