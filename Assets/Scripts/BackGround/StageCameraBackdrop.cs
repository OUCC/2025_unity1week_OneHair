using System.Collections.Generic;
using UnityEngine;

/// <summary>カメラに合わせた背景を配置し、ステージ変更時にレイヤーを交差フェードする。</summary>
[DefaultExecutionOrder(200)]
public sealed class StageCameraBackdrop : MonoBehaviour
{
	private sealed class Layer
	{
		public SpriteRenderer renderer;
		public float center, height, widthFactor, startAlpha, alpha;
		public Color tint;
	}
	private readonly List<Layer> layers = new List<Layer>();
	private Camera targetCamera;
	private StageVisualLibrary.StageSet current;
	private float transition = 1f;
	private Sprite citySprite;
	private const float FadeSeconds = 1.5f;

	public void Show(StageVisualLibrary.StageSet set)
	{
		if (current == set) return;
		current = set;
		foreach (var layer in layers) layer.startAlpha = layer.alpha;
		transition = 0f;
		if (set?.layers != null)
		{
			foreach (var data in set.layers)
			{
				if (data == null || data.sprite == null) continue;
				// 都市では山の代わりにビルのシルエットを使う。
				if (set.stageId == "stage_3") continue;
				AddLayer(data.sprite, data.tint, data.centerY, data.height);
			}
			if (set.stageId == "stage_3")
			{
				if (citySprite == null)
				{
					var texture = Resources.Load<Texture2D>("StageWeather/CitySilhouette");
					if (texture != null) citySprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
				}
				if (citySprite != null) AddLayer(citySprite, Color.white, .38f, .76f);
			}
		}
		PositionLayers();
	}

	private void AddLayer(Sprite sprite, Color tint, float center, float height)
	{
		var child = new GameObject("Backdrop Layer");
		child.transform.SetParent(transform, false);
		var renderer = child.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		// Sky Canvas は -100。背景は空より前、地形より後ろに描画する。
		renderer.sortingOrder = -90 + layers.Count % 16;
		renderer.color = new Color(tint.r, tint.g, tint.b, 0f);
		// 山は左右の裾が画面外に続くよう拡大する。全面背景と都市には適用しない。
		float widthFactor = height >= 1f && center == .5f ? 1.02f : current != null && current.stageId == "stage_3" ? 1.02f : 1.65f;
		layers.Add(new Layer { renderer = renderer, tint = tint, center = center, height = height, widthFactor = widthFactor, alpha = 0f, startAlpha = -1f });
	}

	private void LateUpdate()
	{
		transition = Mathf.MoveTowards(transition, 1f, Time.unscaledDeltaTime / FadeSeconds);
		float t = Mathf.SmoothStep(0f, 1f, transition);
		for (int i = layers.Count - 1; i >= 0; i--)
		{
			var layer = layers[i];
			bool incoming = layer.startAlpha < 0f;
			layer.alpha = incoming ? t : Mathf.Lerp(layer.startAlpha, 0f, t);
			var color = layer.tint;
			color.a *= layer.alpha;
			layer.renderer.color = color;
			if (!incoming && transition >= 1f)
			{
				Destroy(layer.renderer.gameObject);
				layers.RemoveAt(i);
			}
		}
		PositionLayers();
	}

	private void PositionLayers()
	{
		if (targetCamera == null) targetCamera = Camera.main;
		if (targetCamera == null || !targetCamera.orthographic) return;
		float height = targetCamera.orthographicSize * 2f;
		float width = height * targetCamera.aspect;
		Vector3 pos = targetCamera.transform.position;
		foreach (var layer in layers)
		{
			var renderer = layer.renderer;
			var size = renderer.sprite.bounds.size;
			if (size.x <= 0f || size.y <= 0f) continue;
			renderer.transform.position = new Vector3(pos.x, pos.y + (layer.center - .5f) * height, pos.z + 10f);
			renderer.transform.localScale = new Vector3(width * layer.widthFactor / size.x, height * layer.height / size.y, 1f);
		}
	}

	private void OnDestroy() { if (citySprite != null) Destroy(citySprite); }
}
