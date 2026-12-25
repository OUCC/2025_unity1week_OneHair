using System.Collections.Generic;
using UnityEngine;

/// <summary>カメラの表示範囲に合わせて背景レイヤーを配置する。</summary>
[DefaultExecutionOrder(200)]
public sealed class StageCameraBackdrop : MonoBehaviour
{
	private Camera targetCamera;
	private readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
	private StageVisualLibrary.StageSet current;

	public void Show(StageVisualLibrary.StageSet set)
	{
		if (current == set) return;
		current = set;
		foreach (var layer in layers) if (layer != null) Destroy(layer.gameObject);
		layers.Clear();
		if (set?.layers == null) return;
		foreach (var data in set.layers)
		{
			if (data == null || data.sprite == null) { layers.Add(null); continue; }
			var child = new GameObject("Backdrop " + layers.Count);
			child.transform.SetParent(transform, false);
			var renderer = child.AddComponent<SpriteRenderer>();
			renderer.sprite = data.sprite;
			renderer.color = data.tint;
			renderer.sortingOrder = -200 + layers.Count;
			layers.Add(renderer);
		}
		PositionLayers();
	}

	private void LateUpdate() => PositionLayers();

	private void PositionLayers()
	{
		if (current?.layers == null) return;
		if (targetCamera == null) targetCamera = Camera.main;
		if (targetCamera == null || !targetCamera.orthographic) return;
		float height = targetCamera.orthographicSize * 2f;
		float width = height * targetCamera.aspect;
		Vector3 cameraPos = targetCamera.transform.position;
		for (int i = 0; i < layers.Count; i++)
		{
			var renderer = layers[i];
			if (renderer == null) continue;
			var data = current.layers[i];
			var size = renderer.sprite.bounds.size;
			if (size.x <= 0f || size.y <= 0f) continue;
			renderer.transform.position = new Vector3(cameraPos.x, cameraPos.y + (data.centerY - 0.5f) * height, cameraPos.z + 10f);
			renderer.transform.localScale = new Vector3(width * 1.02f / size.x, height * data.height / size.y, 1f);
		}
	}
}
