using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class SceneLoader : MonoBehaviour
{
	/// <summary>
	/// シーン名で移動
	/// </summary>
	public void LoadScene(string sceneName)
	{
		SceneManager.LoadScene(sceneName);
		CheckpointData.Clear(); // シーン移動時にチェックポイントデータをクリア
	}

	/// <summary>
	/// シーン番号で移動
	/// </summary>
	public void LoadScene(int sceneIndex)
	{
		SceneManager.LoadScene(sceneIndex);
		CheckpointData.Clear(); // シーン移動時にチェックポイントデータをクリア
	}

	/// <summary>
	/// 指定シーンへ暗転して移動
	/// </summary>
	public void LoadSceneWithFade(string sceneName)
	{
		SceneTransition.Load(sceneName);
	}

	/// <summary>
	/// つづきから用。Stage1に暗転して移動する。
	/// </summary>
	public void ContinueToStage1()
	{
		LoadSceneWithFade("Stage1");
	}

	/// <summary>
	/// 現在のシーンをリロード
	/// </summary>
	public void ReloadScene()
	{
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}
}

/// <summary>
/// 画面全体を暗転させ、シーン移動後にフェードインする。
/// </summary>
public sealed class SceneTransition : MonoBehaviour
{
	private static bool isTransitioning;
	private Image curtain;
	private float fadeDuration = 0.45f;

	public static void Load(string sceneName)
	{
		if (isTransitioning || string.IsNullOrWhiteSpace(sceneName)) return;
		isTransitioning = true;

		var root = new GameObject("SceneTransition");
		DontDestroyOnLoad(root);
		var transition = root.AddComponent<SceneTransition>();
		transition.CreateCurtain();
		transition.StartCoroutine(transition.FadeAndLoad(sceneName));
	}

	private void CreateCurtain()
	{
		var canvasObject = new GameObject("CurtainCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		canvasObject.transform.SetParent(transform, false);

		var canvas = canvasObject.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = short.MaxValue;

		var scaler = canvasObject.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);

		var imageObject = new GameObject("BlackCurtain", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		imageObject.transform.SetParent(canvasObject.transform, false);
		var rect = imageObject.GetComponent<RectTransform>();
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		curtain = imageObject.GetComponent<Image>();
		curtain.color = new Color(0f, 0f, 0f, 0f);
		curtain.raycastTarget = true;
	}

	private IEnumerator FadeAndLoad(string sceneName)
	{
		yield return Fade(0f, 1f);
		SceneManager.LoadScene(sceneName);
		yield return null;
		yield return Fade(1f, 0f);
		isTransitioning = false;
		Destroy(gameObject);
	}

	private IEnumerator Fade(float from, float to)
	{
		float elapsed = 0f;
		while (elapsed < fadeDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			var color = curtain.color;
			color.a = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
			curtain.color = color;
			yield return null;
		}
		var finalColor = curtain.color;
		finalColor.a = to;
		curtain.color = finalColor;
	}
}
