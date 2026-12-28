using UnityEngine;

/// <summary>髪の接触点に短い光輪と火花を表示する。</summary>
public sealed class HairContactPulse : MonoBehaviour
{
	private static Material material;
	private LineRenderer ring;
	private LineRenderer[] sparks;
	private Vector2 normal;
	private float elapsed;
	private bool blocked;
	private const float Duration = 0.14f;

	public static void Spawn(Vector2 point, Vector2 direction, bool blocked = false)
	{
		var obj = new GameObject("Hair Contact Pulse");
		obj.transform.position = point;
		var pulse = obj.AddComponent<HairContactPulse>();
		pulse.blocked = blocked;
		pulse.Initialize(direction);
	}

	private void Initialize(Vector2 direction)
	{
		normal = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
		if (material == null)
		{
			var shader = Shader.Find("Sprites/Default");
			if (shader == null) { Destroy(gameObject); return; }
			material = new Material(shader);
		}
		ring = MakeLine("Ring", 24, true);
		sparks = new LineRenderer[4];
		for (int i = 0; i < sparks.Length; i++)
			sparks[i] = MakeLine("Spark", 2, false);
	}

	private LineRenderer MakeLine(string label, int count, bool loop)
	{
		var child = new GameObject(label);
		child.transform.SetParent(transform, false);
		var line = child.AddComponent<LineRenderer>();
		line.useWorldSpace = false;
		line.sharedMaterial = material;
		line.positionCount = count;
		line.loop = loop;
		line.widthMultiplier = 0.035f;
		line.sortingOrder = 20;
		return line;
	}

	private void Update()
	{
		if (ring == null) return;
		elapsed += Time.deltaTime;
		float t = Mathf.Clamp01(elapsed / Duration);
		float radius = Mathf.Lerp(0.06f, blocked ? 0.18f : 0.32f, 1f - (1f - t) * (1f - t));
		Color color = blocked ? new Color(0.65f, 0.8f, 0.9f, 1f - t) : new Color(1f, 0.86f, 0.53f, 1f - t);
		ring.startColor = ring.endColor = color;
		for (int i = 0; i < 24; i++)
		{
			float a = i * Mathf.PI * 2f / 24f;
			ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
		}
		float angle = Mathf.Atan2(normal.y, normal.x);
		for (int i = 0; i < sparks.Length; i++)
		{
			float a = angle + (i - 1.5f) * 0.75f;
			Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
			sparks[i].startColor = sparks[i].endColor = color;
			sparks[i].SetPosition(0, dir * radius);
			sparks[i].SetPosition(1, dir * (radius + 0.12f * (1f - t)));
		}
		if (t >= 1f) Destroy(gameObject);
	}
}
