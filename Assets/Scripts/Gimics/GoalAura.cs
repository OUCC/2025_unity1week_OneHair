using UnityEngine;

public sealed class GoalAura : MonoBehaviour
{
    [SerializeField] Transform halo;
    [SerializeField] Transform floatingArt;
    [SerializeField] SpriteRenderer[] sparkles;
    Vector3 haloScale, artPosition;

    void Awake()
    {
        if (halo) haloScale = halo.localScale;
        if (floatingArt) artPosition = floatingArt.localPosition;
    }

    void Update()
    {
        float t = Time.time;
        if (halo)
        {
            halo.localRotation = Quaternion.Euler(0, 0, t * 22);
            halo.localScale = haloScale * (1 + .055f * Mathf.Sin(t * 2.3f));
        }
        if (floatingArt) floatingArt.localPosition = artPosition + Vector3.up * (.13f * Mathf.Sin(t * 2));
        if (sparkles == null) return;
        for (int i = 0; i < sparkles.Length; i++)
        {
            if (!sparkles[i]) continue;
            var c = sparkles[i].color;
            c.a = .25f + .75f * Mathf.Abs(Mathf.Sin(t * 2 + i * 1.7f));
            sparkles[i].color = c;
        }
    }
}
