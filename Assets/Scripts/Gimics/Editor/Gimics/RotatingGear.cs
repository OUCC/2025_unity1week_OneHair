using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class RotatingGear : MonoBehaviour
{
    [SerializeField, Min(0)] float rotationSpeed = 60f;
    [SerializeField] bool clockwise = true;
    [SerializeField] bool isRotating = true;
    Rigidbody2D body;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
    }

    void FixedUpdate()
    {
        if (isRotating)
            body.MoveRotation(body.rotation + (clockwise ? -1 : 1) * rotationSpeed * Time.fixedDeltaTime);
    }

    public void StartRotation() => isRotating = true;
    public void StopRotation() => isRotating = false;
}
