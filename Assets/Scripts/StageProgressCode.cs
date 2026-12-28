using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>数字列の入力で全ステージを到達・クリア済みにする。</summary>
public sealed class StageProgressCode : MonoBehaviour
{
	private const string Code = "1234567890";
	private Keyboard keyboard;
	private int matched;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Install()
	{
		var host = new GameObject("StageProgressCode");
		DontDestroyOnLoad(host);
		host.AddComponent<StageProgressCode>();
	}

	private void Update()
	{
		if (keyboard == Keyboard.current) return;
		if (keyboard != null) keyboard.onTextInput -= OnTextInput;
		keyboard = Keyboard.current;
		matched = 0;
		if (keyboard != null) keyboard.onTextInput += OnTextInput;
	}

	private void OnTextInput(char character)
	{
		if (character != Code[matched])
		{
			matched = character == Code[0] ? 1 : 0;
			return;
		}
		if (++matched < Code.Length) return;
		matched = 0;
		// タイトルなど、ステージがロードされていない場面でも記録できるようにする。
		for (int stage = 1; stage <= 4; stage++)
			UnlockStage("stage_" + stage);
		foreach (var stage in StageStartPoint.All)
			if (stage != null) UnlockStage(stage.StageId);
		Debug.Log("全ステージを到達・クリア済みにしました。");
	}

	private static void UnlockStage(string stageId)
	{
		CheckpointData.MarkStageVisited(stageId);
		CheckpointData.MarkStageCleared(stageId);
	}

	private void OnDestroy()
	{
		if (keyboard != null) keyboard.onTextInput -= OnTextInput;
	}
}
