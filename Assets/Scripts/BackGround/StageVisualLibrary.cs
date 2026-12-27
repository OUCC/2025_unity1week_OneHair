using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Stage Visual Library")]
public sealed class StageVisualLibrary : ScriptableObject
{
	[Serializable]
	public sealed class Layer
	{
		public Sprite sprite;
		public Color tint = Color.white;
		[Range(0f, 1f)] public float centerY = 0.35f;
		[Min(0.01f)] public float height = 0.6f;
		[Tooltip("1秒あたりに移動する背景幅の割合。0で固定。")]
		public float scrollSpeed;
	}

	[Serializable]
	public sealed class StageSet
	{
		public string stageId;
		public Layer[] layers;
	}

	public StageSet[] stages;

	public StageSet Find(string stageId)
	{
		if (stages != null)
			foreach (var stage in stages)
				if (stage != null && stage.stageId == stageId) return stage;
		return null;
	}
}
