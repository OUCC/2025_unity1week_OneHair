using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class ApprovedMotion : MonoBehaviour
{
    public enum Kind { Gear, Belt }
    public Kind kind;
    [Tooltip("歯車は度/秒（正で反時計回り）。ベルトはローカルX方向の距離/秒。")]
    public float speed;
    public float beltLength;
    public Transform[] markings;
    Rigidbody2D body;
    void Awake()
    {
        body=GetComponent<Rigidbody2D>();
        if (kind == Kind.Belt && !GetComponent<BeltMotorSound>())
            gameObject.AddComponent<BeltMotorSound>();
    }

    void FixedUpdate()
    {
        if (kind==Kind.Gear)
            body.MoveRotation(body.rotation+speed*Time.fixedDeltaTime);
    }

    void Update()
    {
        if (kind!=Kind.Belt || markings==null || markings.Length==0) return;
        float span=Mathf.Max(.1f,beltLength-.54f);
        for(int i=0;i<markings.Length;i++)
        {
            float x=Mathf.Repeat(Time.time*speed+i*span/markings.Length,span)-span*.5f;
            markings[i].localPosition=new Vector3(x,0,0);
            markings[i].localRotation=Quaternion.Euler(0,0,speed<0 ? 180 : 0);
        }
    }

    public void Advance(DistanceJoint2D pin)
    {
        if (kind!=Kind.Belt) return;
        Vector2 a=pin.connectedAnchor;
        a.x=Mathf.Clamp(a.x+speed*Time.fixedDeltaTime,-beltLength*.5f,beltLength*.5f);
        pin.connectedAnchor=a;
    }

    void OnCollisionEnter2D(Collision2D hit) => Carry(hit);
    void OnCollisionStay2D(Collision2D hit) => Carry(hit);
    void Carry(Collision2D hit)
    {
        var rider=hit.rigidbody;
        if (kind!=Kind.Belt || !rider || rider.bodyType!=RigidbodyType2D.Dynamic) return;
        if (GameManager.Instance!=null && !GameManager.Instance.IsPlaying()) return;
        if (rider.TryGetComponent<Player>(out var player) && player.isDead) return;
        Vector2 along=transform.right;
        for(int i=0;i<hit.contactCount;i++)
        {
            Vector2 outward=-hit.GetContact(i).normal;
            if (Mathf.Abs(Vector2.Dot(along,outward))>.35f) continue;
            Vector2 v=rider.linearVelocity;
            if (Vector2.Dot(v,outward)>.05f) return;
            float old=Vector2.Dot(v,along);
            float next=Mathf.MoveTowards(old,speed,30f*Time.fixedDeltaTime);
            rider.linearVelocity=v+along*(next-old);
            return;
        }
    }
}
