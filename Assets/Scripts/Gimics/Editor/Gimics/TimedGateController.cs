using System.Collections.Generic;
using UnityEngine;

public class TimedGateController : MonoBehaviour
{
    public enum ActivationMode { HairOnly, BodyOnly, HairOrBody }
    [SerializeField] ActivationMode activation = ActivationMode.HairOnly;
    [SerializeField, Min(0.01f)] float timeLimit = 5f;
    [SerializeField] Gate gate;
    [SerializeField] Player player;

    readonly HashSet<HairButton> buttons = new HashSet<HairButton>();
    readonly HashSet<HairButton> pressed = new HashSet<HairButton>();
    DistanceJoint2D lastJoint;
    double deadline;
    bool ready, solved;

    void Start()
    {
        if (!gate) gate = GetComponentInChildren<Gate>();
        foreach (var b in GetComponentsInChildren<HairButton>())
        {
            if (!b.isActiveAndEnabled || b.GetComponentInParent<TimedGateController>() != this)
                continue;
            buttons.Add(b);
            b.Bind(this);
        }
        ready = gate && buttons.Count > 0;
        if (!ready) Debug.LogError("子に Gate と有効な HairButton を1個以上配置してください。", this);
    }

    void LateUpdate()
    {
        if (!ready || solved) return;
        CheckTimeout();
        ObserveHair();
    }

    public void ObserveHair()
    {
        if (!ready || solved || !isActiveAndEnabled || activation == ActivationMode.BodyOnly) return;
        // Player が Update で作ったジョイントを読み取る。Player への追加・書き込みは行わない。
        if (!player) player = Object.FindFirstObjectByType<Player>();
        if (!player || player.isDead) return;
        var joint = player.GetComponent<DistanceJoint2D>();
        if (!joint || !joint.enabled || joint == lastJoint) return;
        lastJoint = joint;
        var target = joint.connectedBody;
        if (target && target.TryGetComponent<HairButton>(out var button))
            Register(button);
    }

    public void OnBodyContact(HairButton button, Player source)
    {
        if (activation == ActivationMode.HairOnly || !source || source.isDead) return;
        if (player && source != player) return;
        Register(button);
    }

    void CheckTimeout()
    {
        if (pressed.Count == 0 || Time.timeAsDouble < deadline) return;
        foreach (var b in pressed) if (b) b.SetLit(false);
        pressed.Clear();
    }

    void Register(HairButton button)
    {
        if (!ready || solved || !isActiveAndEnabled || !buttons.Contains(button)
            || !button.isActiveAndEnabled) return;
        CheckTimeout();
        if (!pressed.Add(button)) return;
        if (pressed.Count == 1) deadline = Time.timeAsDouble + timeLimit;
        button.SetLit(true);
        if (pressed.Count == buttons.Count)
        {
            solved = true;
            gate.Open();
        }
    }
}
