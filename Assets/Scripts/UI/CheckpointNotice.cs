using System.Collections;
using UnityEngine;

/// <summary>保存が成功したときだけ表示する画面上の通知。</summary>
[RequireComponent(typeof(CanvasGroup))]
public sealed class CheckpointNotice : MonoBehaviour
{
	public static CheckpointNotice Instance { get; private set; }
	private CanvasGroup group;
	private Coroutine animationRoutine;
	public bool IsShowing => animationRoutine != null;

	private void OnEnable()
	{
		Instance = this;
		group = GetComponent<CanvasGroup>();
		group.alpha = 0f;
	}

	private void OnDisable()
	{
		if (Instance == this) Instance = null;
		if (animationRoutine != null) StopCoroutine(animationRoutine);
		animationRoutine = null;
		if (group != null) group.alpha = 0f;
	}

	public void Show()
	{
		if (animationRoutine != null) StopCoroutine(animationRoutine);
		animationRoutine = StartCoroutine(Play());
	}

	private IEnumerator Play()
	{
		float elapsed = 0f;
		while (elapsed < 0.25f)
		{
			elapsed += Time.unscaledDeltaTime;
			group.alpha = Mathf.Clamp01(elapsed / 0.25f);
			yield return null;
		}
		group.alpha = 1f;
		yield return new WaitForSecondsRealtime(1.8f);
		elapsed = 0f;
		while (elapsed < 0.5f)
		{
			elapsed += Time.unscaledDeltaTime;
			group.alpha = 1f - Mathf.Clamp01(elapsed / 0.5f);
			yield return null;
		}
		group.alpha = 0f;
		animationRoutine = null;
	}
}
