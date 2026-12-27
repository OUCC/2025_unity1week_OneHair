using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public sealed class SaveResetPanel : MonoBehaviour
{
    private GameObject confirmation;
    private UnityAction reset;
    private Font font;
    public bool IsConfirming => confirmation != null && confirmation.activeSelf;

    public void Initialize(UnityAction onReset)
    {
        reset = onReset;
        font = Resources.Load<Font>("FaceSelectionFont");
        var button = MakeButton(transform, "セーブデータをリセット", new Vector2(0, -122),
            new Vector2(280, 38), new Color(.37f, .20f, .16f));
        button.onClick.AddListener(Open);
    }

    private RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private Text Label(Transform parent, string text, Vector2 pos, Vector2 size, int fontSize)
    {
        var rect = Rect(parent, "Label", pos, size);
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = fontSize;
        label.color = new Color(1f, .91f, .73f);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    private Button MakeButton(Transform parent, string text, Vector2 pos, Vector2 size, Color color)
    {
        var rect = Rect(parent, text, pos, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Label(rect, text, Vector2.zero, size, 18);
        return button;
    }

    private void Open()
    {
        if (confirmation == null)
        {
            var rect = Rect(transform, "ResetConfirmation", Vector2.zero, Vector2.zero);
            confirmation = rect.gameObject;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.gameObject.AddComponent<Image>().color = new Color(.07f, .11f, .09f, .98f);
            Label(rect, "セーブデータをリセットしますか？", new Vector2(0, 95), new Vector2(620, 55), 25);
            Label(rect, "進行状況・クリア記録・顔画像が削除されます。", new Vector2(0, 35), new Vector2(630, 50), 18);
            MakeButton(rect, "キャンセル", new Vector2(-145, -75), new Vector2(250, 55),
                new Color(.18f, .28f, .22f)).onClick.AddListener(Cancel);
            MakeButton(rect, "リセットする", new Vector2(145, -75), new Vector2(250, 55),
                new Color(.48f, .21f, .16f)).onClick.AddListener(() => { Cancel(); reset?.Invoke(); });
        }
        confirmation.SetActive(true);
        confirmation.transform.SetAsLastSibling();
    }

    public void Cancel()
    {
        if (confirmation != null) confirmation.SetActive(false);
    }
}
