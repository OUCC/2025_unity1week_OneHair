using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class GoldenHairPlacement : MonoBehaviour
{
    [SerializeField, HideInInspector] string id;
    SpriteRenderer view;
    public string Id => id;
    public Vector2 Center => transform.TransformPoint(GetComponent<SpriteRenderer>().sprite.bounds.center);
    Quaternion baseRotation;
    Vector3 basePosition;

    void Awake()
    {
        view = GetComponent<SpriteRenderer>();
        baseRotation = transform.rotation;
        basePosition = transform.position;
    }

    public void SetCollected(bool collected)
    {
        if (!view) view = GetComponent<SpriteRenderer>();
        view.enabled = !collected;
        enabled = !collected;
    }

    public Vector2 Animate()
    {
        float phase = Time.time * 3f + basePosition.x;
        transform.position = basePosition + Vector3.up * (.095f * Mathf.Sin(phase));
        transform.rotation = baseRotation * Quaternion.Euler(0, 0, 9 * Mathf.Sin(phase * .65f));
        return Center;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (string.IsNullOrEmpty(id)) id = Guid.NewGuid().ToString("N");
    }

    [ContextMenu("取得 ID を再生成")]
    public void RegenerateId() => id = Guid.NewGuid().ToString("N");

    public void SetLegacyId(string value) => id = value;
#endif
}
