using UnityEngine;
using UnityEngine.Events;

// This belongs on the stage root only. No Player fields are assigned.
public sealed class WindTowerStage : MonoBehaviour
{
    [Tooltip("各階の到着足場に着地した際、既存の Heal を呼びます。")]
    public bool healOnLanding = true;
    [Min(0)] public float recovery = 100f;
    public UnityEvent onSummit = new UnityEvent();
    public bool Completed { get; private set; }

    public void Arrive(Player player, bool summit)
    {
        if (!player || player.isDead || !isActiveAndEnabled) return;
        if (summit)
        {
            if (Completed) return;
            Completed = true;
            Debug.Log("風巻きの塔  CLEAR", this);
            onSummit.Invoke();
        }
        else if (healOnLanding && player.currentHP < player.maxHP)
            player.Heal(recovery);
    }
}
