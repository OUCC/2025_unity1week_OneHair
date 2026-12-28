using UnityEngine;

public sealed class ApprovedLock : MonoBehaviour
{
    public Rigidbody2D[] buttons, firstDoors, finalDoors;
    public SpriteRenderer[] lamps;
    public Vector2[] buttonAnchors;
    public bool[] rotating;
    [Min(.1f)] public float seconds=10;
    public int firstCount=2;
    public Transform meter;
    [Tooltip("通常ゲート専用。二重ゲートは別エリアの開放状態に依存しません。")]
    public ApprovedLock prerequisite;
    [Tooltip("毛の接続先と判定結果を Console に出力します。")]
    public bool logHits;
    public bool FirstOpened {get; private set;}
    public bool Completed {get; private set;}
    int mask;
    double end;
    Vector3 meterSize;
    bool meterActive;
    readonly System.Collections.Generic.List<(Transform door, Vector3 position, Vector3 scale, bool active)> closedDoors = new();
    GateStatusDisplay display;
    bool DoubleGate => finalDoors!=null && finalDoors.Length>0;

    void Awake()
    {
        display=GetComponent<GateStatusDisplay>();
        if(meter)
        {
            meterSize=meter.localScale;
            meterActive=meter.gameObject.activeSelf;
        }
        RememberDoors(firstDoors);
        RememberDoors(finalDoors);
        if(buttons==null || buttons.Length==0 || buttons.Length>30 ||
           lamps==null || lamps.Length!=buttons.Length || firstCount<1 || firstCount>buttons.Length)
        {
            Debug.LogError("ApprovedLock: Buttons / Lamps / First Count の設定を確認してください。",this);
            enabled=false;
            return;
        }
        for(int i=0;i<buttons.Length;i++)
        {
            if(!buttons[i] || !lamps[i])
            {
                Debug.LogError($"ApprovedLock: {name} のボタン {i+1} またはランプが未設定です。",this);
                continue;
            }
            // Render the small button in front of the rotating gear.
            if(IsRotating(i))
            {
                var art=buttons[i].transform.Find("Art");
                var gear=art ? art.GetComponent<SpriteRenderer>() : null;
                if(gear && lamps[i]!=gear && lamps[i].sortingLayerID==gear.sortingLayerID)
                    lamps[i].sortingOrder=Mathf.Max(lamps[i].sortingOrder,gear.sortingOrder+1);
            }
        }
        Refresh();
    }

    void RememberDoors(Rigidbody2D[] doors)
    {
        if(doors==null) return;
        foreach(var body in doors)
        {
            if(!body) continue;
            var door=body.transform;
            closedDoors.Add((door,door.localPosition,door.localScale,door.gameObject.activeSelf));
        }
    }

    public static void ResetAll()
    {
        foreach(var puzzle in FindObjectsByType<ApprovedLock>(FindObjectsSortMode.None))
            if(puzzle.isActiveAndEnabled) puzzle.ResetPuzzle();
    }

    void ResetPuzzle()
    {
        if(display) display.ResetDisplay(buttons.Length,seconds);
        mask=0;
        end=0;
        FirstOpened=false;
        Completed=false;
        foreach(var state in closedDoors)
        {
            if(!state.door) continue;
            state.door.localPosition=state.position;
            state.door.localScale=state.scale;
            state.door.gameObject.SetActive(state.active);
        }
        if(meter)
        {
            meter.localScale=meterSize;
            meter.gameObject.SetActive(meterActive);
        }
        Refresh();
    }

    bool IsRotating(int i) => rotating!=null && i<rotating.Length && rotating[i];

    bool OnButton(int i,Vector2 anchor)
    {
        if(!IsRotating(i)) return true;
        // Both colliders belong to the gear. Compare in body-local coordinates.
        var tip=buttons[i].GetComponent<CircleCollider2D>();
        if(tip && tip.enabled)
            return Vector2.Distance(anchor,tip.offset)<=tip.radius+.025f;
        return buttonAnchors!=null && i<buttonAnchors.Length &&
               Vector2.Distance(anchor,buttonAnchors[i])<=.345f;
    }

    void Refresh()
    {
        for(int i=0;i<lamps.Length;i++)
        {
            if(!lamps[i]) continue;
            bool pressed=(mask&(1<<i))!=0;
            lamps[i].color=Color.white;
            var indicator=lamps[i].GetComponent<SwitchPulse>();
            if(indicator) indicator.SetPressed(pressed);
        }
    }

    void Expire()
    {
        if(mask==0 || Completed || Time.timeAsDouble<end) return;
        mask=0;
        Refresh();
        if(meter) meter.localScale=meterSize;
        // FirstOpened is deliberately latched for the reverse-order retry.
        if(logHits) Debug.Log($"{name} タイムアウト。第1扉開放済み={FirstOpened}",this);
    }

    void Update()
    {
        Expire();
        if(display) display.Show(buttons.Length-CountPressed(), mask==0 ? seconds : Mathf.Max(0,(float)(end-Time.timeAsDouble)), mask==0 ? 1 : Mathf.Clamp01((float)(end-Time.timeAsDouble)/Mathf.Max(.1f,seconds)), mask!=0 && !Completed, Completed);
        if(!Completed && mask!=0 && meter)
            meter.localScale=Vector3.Scale(meterSize,new Vector3(
                Mathf.Clamp01((float)(end-Time.timeAsDouble)/Mathf.Max(.1f,seconds)),1,1));
    }

    int CountPressed() { int count=0; for(int i=0;i<buttons.Length;i++) if((mask&(1<<i))!=0) count++; return count; }

    public void Hit(Rigidbody2D body,Vector2 anchor)
    {
        if(!isActiveAndEnabled || Completed || !body) return;
        // Ignore the old auto-generated entryLock reference on existing double gates.
        if(!DoubleGate && prerequisite && !prerequisite.Completed) return;
        Expire();
        for(int i=0;i<buttons.Length;i++)
        {
            if(buttons[i]!=body || !OnButton(i,anchor)) continue;
            if((mask&(1<<i))!=0) return;
            if(mask==0) end=Time.timeAsDouble+Mathf.Max(.1f,seconds);
            mask|=1<<i;
            if(display) display.Click();
            Refresh();
            if(logHits) Debug.Log($"{name} ボタン{i+1} ON 残り{end-Time.timeAsDouble:F1}秒",this);
            int needed=(1<<firstCount)-1;
            if(!FirstOpened && (mask&needed)==needed)
            {
                FirstOpened=true;
                Open(firstDoors);
            }
            if(mask==((1<<buttons.Length)-1))
            {
                Completed=true;
                Open(finalDoors);
                if(meter) meter.gameObject.SetActive(false);
            }
            return;
        }
        if(logHits) Debug.Log($"{name} ボタン外への接続 {body.name} {anchor}",this);
    }

    void Open(Rigidbody2D[] doors)
    {
        if(doors==null || doors.Length==0) return;
        if(display) { display.OpenSound(); display.OpenDoors(doors); return; }
        if(doors==null) return;
        foreach(var d in doors) if(d) d.gameObject.SetActive(false);
    }
}
