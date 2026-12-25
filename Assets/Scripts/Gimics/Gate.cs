using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Gate : MonoBehaviour
{
    [SerializeField] Vector2 openOffset = new Vector2(0, 3);
    [SerializeField, Min(0.01f)] float speed = 3;
    Rigidbody2D body;
    Vector2 target;
    bool opening;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        target = body.position + openOffset;
    }

    public void Open() => opening = true;

    void FixedUpdate()
    {
        if (!opening || body.position == target) return;
        body.MovePosition(Vector2.MoveTowards(body.position, target, speed * Time.fixedDeltaTime));
    }
}
