using UnityEngine;
using UnityEngine.InputSystem;

// Reads the existing player's grappling joint. No component is installed on Player.
[DefaultExecutionOrder(300)]
public sealed class ApprovedRoute : MonoBehaviour
{
    public Player player;
    DistanceJoint2D pin;
    ApprovedMotion ride;
    Rigidbody2D rider;
    int arrivalVersion = -1;

    void FixedUpdate()
    {
        if (pin && pin.enabled && ride && ride.isActiveAndEnabled && pin.connectedBody)
            ride.Advance(pin);
    }

    void LateUpdate()
    {
        if (!player) player=Object.FindFirstObjectByType<Player>();
        if (!player || player.isDead || (GameManager.Instance!=null && !GameManager.Instance.IsPlaying()))
        { pin=null; ride=null; return; }

        // 移動ボタンを離した瞬間に、移動前の歯車の速度を加算しない。
        if (arrivalVersion != player.ArrivalVersion)
        {
            arrivalVersion = player.ArrivalVersion;
            pin = null;
            ride = null;
            rider = null;
        }
        var kb=Keyboard.current;
        var mouse=Mouse.current;
        bool release=(kb!=null && kb.fKey.wasReleasedThisFrame) ||
                     (mouse!=null && mouse.leftButton.wasReleasedThisFrame);
        bool skip=kb!=null && kb.spaceKey.wasPressedThisFrame;
        if (release && !skip && !(kb!=null && kb.fKey.isPressed) &&
            !(mouse!=null && mouse.leftButton.isPressed) && ride && ride.kind==ApprovedMotion.Kind.Gear)
        {
            // Player.ResetGrapple schedules Destroy. Its joint may still exist this frame.
            if (rider && rider.simulated)
            {
                var wheel=ride.GetComponent<Rigidbody2D>();
                Vector2 radial=(Vector2)ride.transform.TransformPoint(lastAnchor)-wheel.position;
                Vector2 tangent=new Vector2(-radial.y,radial.x)*(ride.speed*Mathf.Deg2Rad);
                Vector2 dir=tangent.normalized;
                // Keep swing velocity and only supply missing tangential speed.
                float missing=tangent.magnitude-Vector2.Dot(rider.linearVelocity,dir);
                if (missing>0) rider.linearVelocity+=dir*missing;
            }
            ride=null; pin=null; return;
        }

        var current=player.GetComponent<DistanceJoint2D>();
        if (!current || !current.enabled || !current.connectedBody)
        { pin=null; ride=null; return; }
        if (current!=pin)
        {
            pin=current;
            ride=null;
            var target=current.connectedBody;
            if (!target.transform.IsChildOf(transform)) return;
            var gate=target.GetComponentInParent<ApprovedLock>();
            if (gate) gate.Hit(target,current.connectedAnchor);
            ride=target.GetComponent<ApprovedMotion>();
            rider=player.GetComponent<Rigidbody2D>();
        }
        if (!pin.connectedBody.transform.IsChildOf(transform)) return;
        lastAnchor=pin.connectedAnchor;
        if (player.hairRenderer && player.hairRenderer.positionCount==2)
        {
            Vector3 tip=pin.connectedBody.transform.TransformPoint(lastAnchor);
            player.hairRenderer.SetPosition(1,player.hairRenderer.useWorldSpace ? tip :
                player.hairRenderer.transform.InverseTransformPoint(tip));
        }
    }
    Vector2 lastAnchor;
}
