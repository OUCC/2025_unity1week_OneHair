using System.Collections.Generic;
using UnityEngine;

/// <summary>空と遠景に雲を重ね、ステージ切り替え時にフェードする。</summary>
[DefaultExecutionOrder(200)]
public sealed class StageCameraBackdrop : MonoBehaviour
{
	private sealed class Layer
	{
		public StageVisualLibrary.Layer data;
		public SpriteRenderer renderer;
		public SpriteRenderer repeat;
		public float offset;
		public float startAlpha;
		public bool outgoing;
	}

	private readonly List<Layer> layers = new();
	private Camera targetCamera;
	private StageVisualLibrary.StageSet current;
	private float transition;
	private const float FadeSeconds = 1.5f;

	public void Show(StageVisualLibrary.StageSet set)
	{
		if (current == set) return;
		current = set;
		transition = layers.Count == 0 ? 1f : 0f;
		foreach (var layer in layers)
		{
			layer.outgoing = true;
			layer.startAlpha = layer.renderer.color.a;
		}
		if (set?.layers == null) return;
		foreach (var data in set.layers)
		{
			if (data?.sprite == null) continue;
			var layer = new Layer { data = data, renderer = CreateRenderer(data) };
			if (data.scrollSpeed != 0f) layer.repeat = CreateRenderer(data);
			layers.Add(layer);
		}
	}

	private SpriteRenderer CreateRenderer(StageVisualLibrary.Layer data)
	{
		var child = new GameObject(data.sprite.name);
		child.transform.SetParent(transform, false);
		var renderer = child.AddComponent<SpriteRenderer>();
		renderer.sprite = data.sprite;
		renderer.enabled = false;
		return renderer;
	}

	private void LateUpdate()
	{
		if (targetCamera == null) targetCamera = Camera.main;
		if (targetCamera == null || !targetCamera.orthographic) return;

		transition = Mathf.MoveTowards(transition, 1f, Time.unscaledDeltaTime / FadeSeconds);
		float t = Mathf.SmoothStep(0f, 1f, transition);
		float height = targetCamera.orthographicSize * 2f;
		float width = height * targetCamera.aspect;
		Vector3 center = targetCamera.transform.position + Vector3.forward * 10f;
		for (int i = layers.Count - 1; i >= 0; i--)
		{
			var layer = layers[i];
			if (layer.outgoing && transition >= 1f)
			{
				Destroy(layer.renderer.gameObject);
				if (layer.repeat != null) Destroy(layer.repeat.gameObject);
				layers.RemoveAt(i);
				continue;
			}

			var data = layer.data;
			var color = data.tint;
			// 新しい空が前面を覆うまでは直前の背景を保ち、下の空が透けるのを防ぐ。
			if (layer.outgoing)
				color.a = current == null ? layer.startAlpha * (1f - t) : layer.startAlpha;
			else
				color.a *= t;
			var size = data.sprite.bounds.size;
			var scale = new Vector3(width / size.x, height * data.height / size.y, 1f);
			layer.offset = Mathf.Repeat(layer.offset + data.scrollSpeed * Time.deltaTime, 1f);
			var pos = center + new Vector3(layer.offset * width, (data.centerY - .5f) * height, 0f);
			// 空の Canvas (-100) と砂埃・雪 (-55 以降) の間に描画。
			Draw(layer.renderer, pos, scale, color, -90 + i);
			if (layer.repeat != null)
				Draw(layer.repeat, pos - Vector3.right * width, scale, color, -90 + i);
		}
	}

	private static void Draw(SpriteRenderer renderer, Vector3 position, Vector3 scale, Color color, int order)
	{
		renderer.transform.position = position;
		renderer.transform.localScale = scale;
		renderer.sortingOrder = order;
		renderer.color = color;
		renderer.enabled = true;
	}
}
