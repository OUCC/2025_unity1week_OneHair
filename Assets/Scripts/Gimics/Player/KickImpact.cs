using UnityEngine;

/// <summary>キックの反動方向へ広がる衝撃波と放射状の線。</summary>
public sealed class KickImpact : MonoBehaviour
{
	private static Material sharedMaterial;
	private LineRenderer ring;
	private LineRenderer[] streaks;
	private Vector2 direction;
	private float strength;
	private float elapsed;
	private const float Duration = 0.22f;

	public static void Spawn(Vector2 point, Vector2 direction, float strength)
	{
		if (strength <= 0f) return;
		var obj = new GameObject("Kick Impact");
		obj.transform.position = point;
		obj.AddComponent<KickImpact>().Initialize(direction, strength);
	}

	private void Initialize(Vector2 dir, float power)
	{
		direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.up;
		strength = power;
		if (sharedMaterial == null)
		{
			var shader = Shader.Find("Sprites/Default");
			if (shader == null) { Destroy(gameObject); return; }
			sharedMaterial = new Material(shader);
		}
		ring = MakeLine("Shock Ring", 32, true);
		streaks = new LineRenderer[8];
		for (int i = 0; i < streaks.Length; i++)
			streaks[i] = MakeLine("Impact Streak", 3, false);
		Render(0f);
	}

	private LineRenderer MakeLine(string label, int count, bool loop)
	{
		var child = new GameObject(label);
		child.transform.SetParent(transform, false);
		var line = child.AddComponent<LineRenderer>();
		line.useWorldSpace = false;
		line.sharedMaterial = sharedMaterial;
		line.positionCount = count;
		line.loop = loop;
		line.sortingOrder = 21;
		return line;
	}

	private void Update()
	{
		if (ring == null) return;
		elapsed += Time.deltaTime;
		float t = Mathf.Clamp01(elapsed / Duration);
		Render(t);
		if (t >= 1f) Destroy(gameObject);
	}

	private void Render(float t)
	{
		float spread = 1f - (1f - t) * (1f - t);
		Vector2 side = new Vector2(-direction.y, direction.x);
		Color color = new Color(1f, Mathf.Lerp(0.98f, 0.68f, t), 0.48f, 1f - t);
		float radius = (0.12f + spread * 0.65f) * strength;
		Vector2 center = direction * (spread * 0.28f * strength);
		ring.startColor = ring.endColor = color;
		ring.widthMultiplier = Mathf.Max(0.005f, 0.065f * strength * (1f - t));
		for (int i = 0; i < 32; i++)
		{
			float a = i * Mathf.PI * 2f / 32f;
			Vector2 p = center + side * (Mathf.Cos(a) * radius) +
				direction * (Mathf.Sin(a) * radius * 0.32f);
			ring.SetPosition(i, p);
		}
		for (int i = 0; i < streaks.Length; i++)
		{
			float angle = (i / (float)(streaks.Length - 1) - 0.5f) * 2.4f;
			Vector2 ray = direction * Mathf.Cos(angle) + side * Mathf.Sin(angle);
			Vector2 head = ray * ((0.15f + spread * (0.75f + (i % 3) * 0.12f)) * strength);
			Vector2 tail = head - ray * ((0.17f * (1f - t) + 0.025f) * strength);
			var line = streaks[i];
			line.startColor = color;
			line.endColor = new Color(color.r, color.g, color.b, 0f);
			line.widthMultiplier = Mathf.Max(0.005f, 0.045f * strength * (1f - t));
			line.SetPosition(0, head);
			line.SetPosition(1, Vector2.Lerp(head, tail, 0.45f));
			line.SetPosition(2, tail);
		}
	}
}
