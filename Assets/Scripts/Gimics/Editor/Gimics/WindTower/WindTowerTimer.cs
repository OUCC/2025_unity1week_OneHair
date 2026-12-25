using UnityEngine;

// The original button changes its lamp to green when pressed.
[DefaultExecutionOrder(100)]
public sealed class WindTowerTimer : MonoBehaviour
{
    public SpriteRenderer first, second, fill;
    [Min(.01f)] public float seconds = 10;
    Color offA, offB;
    Vector3 size, start;
    double began;
    bool running;
    void Start()
    {
        if (!first || !second || !fill) { enabled=false; return; }
        offA=first.color; offB=second.color;
        size=fill.transform.localScale;
        start=fill.transform.localPosition;
    }
    void LateUpdate()
    {
        if (!first || !second || !fill) { enabled=false; return; }
        bool a=first.color!=offA, b=second.color!=offB;
        if (a && b)
        {
            Show(1,new Color(.35f,1f,.66f));
            enabled=false;
            return;
        }
        if (!a && !b)
        {
            if (running) Show(1,new Color(1f,.73f,.33f));
            running=false;
            return;
        }
        if (!running) { running=true; began=Time.timeAsDouble; }
        float remaining=Mathf.Clamp01(1f-(float)(Time.timeAsDouble-began)/seconds);
        Show(remaining,remaining<.3f ? new Color(1,.3f,.22f) : new Color(1,.73f,.33f));
    }
    void Show(float amount,Color color)
    {
        fill.color=color;
        fill.transform.localScale=new Vector3(size.x*amount,size.y,1);
        fill.transform.localPosition=start+Vector3.left*((1-amount)*1.6f);
    }
}
