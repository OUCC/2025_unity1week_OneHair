using UnityEngine;
using UnityEngine.UI;

public sealed class HairSoulFlame : MonoBehaviour
{
    [SerializeField] Slider slider;
    [SerializeField] RectTransform flame;
    [SerializeField] Image liquid;
    [SerializeField] Image flameImage;
    [SerializeField] Sprite[] flameFrames;
    [SerializeField, Min(0f)] float damageBurnSeconds = 2f;
    [SerializeField, Min(1f)] float framesPerSecond = 10f;
    [SerializeField, Min(.01f)] float drainSpeed = .65f;
    float shown, previousTarget, burnUntil;

    void OnEnable()
    {
        if (slider) shown = previousTarget = slider.normalizedValue;
        burnUntil = 0f;
    }

    void Update()
    {
        if (!slider) return;
        float target = slider.normalizedValue;
        float now = Time.unscaledTime;
        if (target < previousTarget) burnUntil = now + damageBurnSeconds;
        previousTarget = target;
        shown = target > shown ? target : Mathf.MoveTowards(shown, target, drainSpeed * Time.unscaledDeltaTime);
        if (liquid) liquid.fillAmount = shown;
        if (!flame) return;
        bool burning = now < burnUntil;
        flame.gameObject.SetActive(burning);
        if (!burning) return;
        var anchor = new Vector2(.5f, shown);
        flame.anchorMin = flame.anchorMax = anchor;
        if (flameImage && flameFrames != null && flameFrames.Length > 0)
            flameImage.sprite = flameFrames[Mathf.FloorToInt(now * framesPerSecond) % flameFrames.Length];
    }
}
