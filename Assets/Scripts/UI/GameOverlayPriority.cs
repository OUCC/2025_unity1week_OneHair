using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>ポーズ・チュートリアル・場所名の表示優先順位を共有する。</summary>
public static class GameOverlayPriority
{
    private static readonly HashSet<MonoBehaviour> tutorials = new HashSet<MonoBehaviour>();
    public static bool IsPaused { get; private set; }
    public static bool HasTutorial => tutorials.Count > 0;
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        tutorials.Clear();
        IsPaused = false;
        Changed = null;
    }

    public static void SetPaused(bool paused)
    {
        if (IsPaused == paused) return;
        IsPaused = paused;
        Changed?.Invoke();
    }

    public static void SetTutorial(MonoBehaviour owner, bool visible)
    {
        if (owner == null) return;
        bool changed = visible ? tutorials.Add(owner) : tutorials.Remove(owner);
        if (changed) Changed?.Invoke();
    }
}
