using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class EndingShortcut : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var root = new GameObject("EndingShortcut");
        DontDestroyOnLoad(root);
        root.AddComponent<EndingShortcut>();
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.pKey.wasPressedThisFrame) return;
        if (SceneManager.GetActiveScene().name == "EndingMovie") return;
        Time.timeScale = 1f;
        SceneTransition.Load("EndingMovie");
    }
}
