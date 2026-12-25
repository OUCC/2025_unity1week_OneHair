using UnityEngine;

public sealed class WindTowerLanding : MonoBehaviour
{
    public bool summit;
    public SpriteRenderer flag;
    void OnCollisionEnter2D(Collision2D collision)
    {
        var body = collision.rigidbody;
        if (!body || !body.TryGetComponent<Player>(out var player) || player.isDead) return;
        var stage = GetComponentInParent<WindTowerStage>();
        if (!stage) return;
        for (int i=0; i<collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > -0.55f) continue;
            if (summit && flag) flag.color = new Color(.45f,1,.74f);
            stage.Arrive(player,summit);
            return;
        }
    }
}
