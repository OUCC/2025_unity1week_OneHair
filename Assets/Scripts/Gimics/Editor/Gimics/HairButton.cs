using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class HairButton : MonoBehaviour
{
    [SerializeField] SpriteRenderer lamp;
    [SerializeField] Color litColor = Color.green;
    Color idleColor;
    TimedGateController owner;

    void Awake()
    {
        GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        if (!lamp) lamp = GetComponentInChildren<SpriteRenderer>();
        if (lamp) idleColor = lamp.color;
    }

    public void Bind(TimedGateController controller) => owner = controller;

    // 前版の Player からの通知も受ける。判定は LateUpdate で一元化。
    public void Press()
    {
        if (owner) owner.ObserveHair();
    }

    void OnCollisionEnter2D(Collision2D hit)
    {
        if (owner && hit.rigidbody && hit.rigidbody.TryGetComponent<Player>(out var player))
            owner.OnBodyContact(this, player);
    }

    public void SetLit(bool lit)
    {
        if (lamp) lamp.color = lit ? litColor : idleColor;
    }
}
