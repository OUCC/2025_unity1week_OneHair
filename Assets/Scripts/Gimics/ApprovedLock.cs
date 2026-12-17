using UnityEngine;

public sealed class ApprovedLock : MonoBehaviour
{
    public Rigidbody2D[] buttons, firstDoors, finalDoors;
    public SpriteRenderer[] lamps;
    public Vector2[] buttonAnchors;
    public bool[] rotating;
    public float seconds=10;
    public int firstCount=2;
    public Transform meter;
    public ApprovedLock prerequisite;
    public bool FirstOpened {get; private set;}
    public bool Completed {get; private set;}
    int mask; float end; Vector3 meterSize;
    void Awake(){ if(meter) meterSize=meter.localScale; Refresh(); }
    void Refresh(){ for(int i=0;i<lamps.Length;i++) lamps[i].color=(mask&(1<<i))!=0?Color.green:new Color(1,.35f,.35f); }
    void Update(){
        if(Completed || mask==0) return;
        if(Time.time>=end){mask=0; Refresh(); if(meter) meter.localScale=meterSize;}
        else if(meter) meter.localScale=Vector3.Scale(meterSize,new Vector3(Mathf.Clamp01((end-Time.time)/seconds),1,1));
    }
    public void Hit(Rigidbody2D body,Vector2 anchor){
        if(Completed || (prerequisite && !prerequisite.Completed)) return;
        if(mask!=0 && Time.time>=end){mask=0; Refresh();}
        for(int i=0;i<buttons.Length;i++){
            if(buttons[i]!=body || (rotating[i] && Vector2.Distance(anchor,buttonAnchors[i])>.43f)) continue;
            if(mask==0) end=Time.time+seconds;
            mask|=1<<i; Refresh();
            if(!FirstOpened && (mask&((1<<firstCount)-1))==((1<<firstCount)-1)) {FirstOpened=true; Open(firstDoors);}
            if(mask==((1<<buttons.Length)-1)){Completed=true; Open(finalDoors); if(meter) meter.gameObject.SetActive(false);}
            return;
        }
    }
    static void Open(Rigidbody2D[] doors){foreach(var d in doors) if(d) d.gameObject.SetActive(false);}
}
