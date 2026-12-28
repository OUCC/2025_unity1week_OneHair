using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(BeltMotorSound))]
public class ConveyorBelt : MonoBehaviour
{
    [SerializeField] float speed = 3f;
    [SerializeField, Min(0)] float acceleration = 20f;
    [SerializeField] bool running = true;
    [SerializeField] LayerMask carriedLayers = ~0;

    public bool IsRunning => running;
    void Awake()
    {
        if (!GetComponent<BeltMotorSound>()) gameObject.AddComponent<BeltMotorSound>();
    }

    public void StartBelt() => running = true;
    public void StopBelt() => running = false;
    void OnCollisionEnter2D(Collision2D hit) => Carry(hit);
    void OnCollisionStay2D(Collision2D hit) => Carry(hit);

    void Carry(Collision2D hit)
    {
        var body = hit.rigidbody;
        if (!running || !body || body.bodyType != RigidbodyType2D.Dynamic ||
            (carriedLayers.value & (1 << body.gameObject.layer)) == 0) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying()) return;
        if (body.TryGetComponent<Player>(out var player) && player.isDead) return;

        Vector2 up = transform.up;
        Vector2 tangent = transform.right;
        for (int i = 0; i < hit.contactCount; i++)
        {
            // 床側で受け取る接触法線は上面で下向き。
            if (Vector2.Dot(hit.GetContact(i).normal, up) > -0.65f) continue;
            Vector2 v = body.linearVelocity;
            if (Vector2.Dot(v, up) > 0.1f) return;
            float current = Vector2.Dot(v, tangent);
            float next = Mathf.MoveTowards(current, speed, acceleration * Time.fixedDeltaTime);
            body.linearVelocity = v + tangent * (next - current);
            return;
        }
    }
}
