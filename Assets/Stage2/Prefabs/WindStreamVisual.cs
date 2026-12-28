using UnityEngine;

/// <summary>風域の中を流れる、先細りの風の筋を描画する。</summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class WindStreamVisual : MonoBehaviour
{
	[SerializeField, Range(4, 40)] private int streakCount = 16;
	[SerializeField, Min(0.1f)] private float flowSpeed = 18f;
	[SerializeField, Range(0f, 1f)] private float opacity = 0.48f;
	private const int Segments = 16;
	private sealed class Streak
	{
		public LineRenderer line;
		public float phase, height, length, bend, speed;
	}
	private Streak[] streaks;
	private BoxCollider2D area;
	private Material materialInstance;

	private void Start()
	{
		area = GetComponent<BoxCollider2D>();
		var oldParticles = GetComponent<ParticleSystem>();
		if (oldParticles != null) oldParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		var oldRenderer = GetComponent<ParticleSystemRenderer>();
		if (oldRenderer != null) oldRenderer.enabled = false;
		var shader = Shader.Find("Sprites/Default");
		if (shader == null) return;
		materialInstance = new Material(shader);
		var random = new System.Random(7341);
		float Next() => (float)random.NextDouble();
		streaks = new Streak[streakCount];
		for (int i = 0; i < streakCount; i++)
		{
			var child = new GameObject("Wind streak");
			child.transform.SetParent(transform, false);
			var line = child.AddComponent<LineRenderer>();
			line.useWorldSpace = false;
			line.sharedMaterial = materialInstance;
			line.positionCount = Segments + 1;
			line.sortingOrder = -1;
			line.numCapVertices = 2;
			line.widthCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.35f, 1), new Keyframe(1, 0));
			line.widthMultiplier = Mathf.Lerp(0.035f, 0.16f, Next());
			streaks[i] = new Streak {
				line = line, phase = Next(), height = Next(),
				length = Mathf.Lerp(3f, 12f, Next()), bend = Mathf.Lerp(0.3f, 1.7f, Next()),
				speed = Mathf.Lerp(0.7f, 1.35f, Next())
			};
		}
	}

	private void Update()
	{
		if (streaks == null) return;
		Vector2 size = area.size;
		Vector2 center = area.offset;
		foreach (var streak in streaks)
		{
			// 端で透明にしてから反対側へ戻す。
			float progress = Mathf.Repeat(streak.phase + Time.time * flowSpeed * streak.speed / Mathf.Max(1f, size.x), 1f);
			float fade = Mathf.Sin(progress * Mathf.PI);
			float x = center.x - size.x * 0.5f + progress * size.x;
			float y = center.y + (streak.height - 0.5f) * size.y;
			float wave = Time.time * 1.8f + streak.phase * 12f;
			for (int j = 0; j <= Segments; j++)
			{
				float t = j / (float)Segments;
				float curve = Mathf.Sin(t * Mathf.PI) * Mathf.Sin(wave + t * 2f) * streak.bend;
				streak.line.SetPosition(j, new Vector3(x - (1f - t) * streak.length, y + curve, -0.1f));
			}
			Color color = new Color(0.83f, 0.95f, 1f, opacity * fade);
			streak.line.startColor = color;
			streak.line.endColor = color;
		}
	}

	private void OnDestroy()
	{
		if (materialInstance != null) Destroy(materialInstance);
	}
}
