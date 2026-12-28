using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RouteProgressGauge : MonoBehaviour
{
    [System.Serializable]
    struct Stop
    {
        public string pointId;
        public Image marker;
    }

    [SerializeField] Image fill;
    [SerializeField] RectTransform checkpointMark;
    [SerializeField] TextMeshProUGUI valueLabel;
    [SerializeField] RectTransform[] stageMarkers;
    [SerializeField] RectTransform goalMarker;
    [SerializeField] Stop[] stops;
    [SerializeField] Color pending = new Color32(157, 148, 121, 255);
    [SerializeField] Color reached = new Color32(255, 240, 203, 255);

    public float Progress { get; private set; }

    public void Refresh(bool cleared = false)
    {
        float bottom = stageMarkers[0].anchorMin.y;
        float top = goalMarker.anchorMin.y;
        int stage = Mathf.Clamp(StageStartPoint.GetOrder(CheckpointData.SavedStageId), 1, stageMarkers.Length);
        float y = stageMarkers[stage - 1].anchorMin.y;
        string id = CheckpointData.SavedPointId;
        foreach (var stop in stops)
            if (stop.pointId == id && stop.marker)
                y = stop.marker.rectTransform.anchorMin.y;
        if (cleared) y = top;
        Progress = Mathf.InverseLerp(bottom, top, y);
        var rect = fill.rectTransform;
        rect.anchorMax = new Vector2(rect.anchorMax.x, y);
        checkpointMark.anchorMin = checkpointMark.anchorMax = new Vector2(rect.anchorMin.x, y);
        foreach (var stop in stops)
            if (stop.marker) stop.marker.color = stop.marker.rectTransform.anchorMin.y <= y ? reached : pending;
        valueLabel.text = $"{Mathf.RoundToInt(Progress * 100)}%";
    }
}
