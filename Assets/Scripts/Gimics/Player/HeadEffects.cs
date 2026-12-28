using System.Collections.Generic;
using UnityEngine;

// 頭のローカル座標で描き、回転中も額やこめかみから離れないようにする。
internal sealed class HeadEffects
{
	readonly Mesh mesh = new Mesh { name = "Head accents" };
	readonly MeshRenderer renderer;
	readonly List<Vector3> points = new List<Vector3>(512);
	readonly List<Color32> colors = new List<Color32>(512);
	readonly List<int> indices = new List<int>(1024);

	public HeadEffects(Transform head, LineRenderer hair)
	{
		var child = new GameObject("Head accents");
		child.transform.SetParent(head, false);
		mesh.MarkDynamic();
		child.AddComponent<MeshFilter>().sharedMesh = mesh;
		renderer = child.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = hair.sharedMaterial;
		renderer.sortingLayerID = hair.sortingLayerID;
		renderer.sortingOrder = hair.sortingOrder + 2;
		Hide();
	}

	public void Hide()
	{
		if (renderer != null) renderer.enabled = false;
	}
	public void Dispose() => Object.Destroy(mesh);

	public void Draw(float remaining, float sweat, float clock, float goal, Color hair)
	{
		points.Clear();
		colors.Clear();
		indices.Clear();
		if (remaining > 0f)
			Grow(Mathf.Clamp01(Mathf.Min((0.55f - remaining) / 0.09f, remaining / 0.08f)), hair);
		else if (clock > 4.14f)
		{
			float t = (clock - 4.14f) / 0.36f;
			float x = Mathf.Lerp(-0.24f, 0.24f, t);
			Star(new Vector2(x, 0.445f - x * x), Mathf.Sin(t * Mathf.PI) * 0.155f);
		}
		if (sweat >= 0f)
		{
			for (int i = 0; i < 4; i++)
			{
				float age = sweat - i * 0.085f;
				if (age < 0f) continue;
				float t = Mathf.Repeat(age, 0.66f) / 0.43f;
				if (t >= 1f) continue;
				float side = i % 2 == 0 ? -1f : 1f;
				Vector2 center = new Vector2(side * (0.34f + 0.39f * t), 0.17f + (i < 2 ? 0.65f : 0.32f) * t - 0.55f * t * t);
				Vector2 axis = new Vector2(side, 0.85f - t).normalized * (0.06f * (1f - t * t));
				Oval(center, axis, 0.56f, new Color(0.11f, 0.54f, 0.83f));
				Oval(center + axis * 0.13f, axis * 0.72f, 0.54f, new Color(0.74f, 0.96f, 1f));
			}
		}
		if (goal > 0f)
		{
			for (int i = 0; i < 3; i++)
			{
				float t = Mathf.Repeat(Time.time * 1.4f + i / 3f, 1f);
				Star(new Vector2((i - 1) * 0.16f, 0.49f + t * 0.48f), 0.105f * goal * Mathf.Sin(t * Mathf.PI));
			}
		}
		renderer.enabled = points.Count > 0;
		if (!renderer.enabled) return;
		mesh.Clear();
		mesh.SetVertices(points);
		mesh.SetColors(colors);
		mesh.SetTriangles(indices, 0);
	}

	void Grow(float scale, Color hair)
	{
		// 重ねた毛束で丸いシルエットを作り、額と目を空けておく。
		Color dark = Color.Lerp(hair, Color.black, 0.55f);
		for (int i = -8; i <= 8; i++)
		{
			float angle = i * 0.165f;
			Vector2 normal = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
			Vector2 root = new Vector2(0.34f * normal.x, 0.11f + 0.32f * normal.y);
			float length = scale * (0.13f + normal.y * 0.07f + Mathf.Cos(i * 4f) * 0.018f);
			Vector2 tuft = (normal + Vector2.right * 0.24f) * length;
			Oval(root + tuft * 0.46f, tuft, 0.67f, dark);
			Oval(root + tuft * 0.79f, tuft * 0.56f, 0.84f, hair);
			Oval(root + tuft * 1.10f, tuft * 0.15f, 0.52f, Color.Lerp(hair, Color.white, 0.24f));
		}
	}

	void Star(Vector2 center, float size)
	{
		Oval(center, Vector2.right * size, 1f, new Color(1f, 0.82f, 0.25f, 0.28f));
		int start = points.Count;
		Vertex(center, Color.white);
		for (int i = 0; i < 8; i++)
		{
			float a = i * Mathf.PI / 4f;
			Vertex(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (size * (i % 2 == 0 ? 1f : 0.24f)), Color.white);
		}
		Fan(start);
	}

	void Oval(Vector2 center, Vector2 axis, float aspect, Color color)
	{
		int start = points.Count;
		Vertex(center, color);
		Vector2 across = Vector2.Perpendicular(axis) * aspect;
		for (int i = 0; i < 8; i++)
		{
			float a = i * Mathf.PI / 4f;
			Vertex(center + axis * Mathf.Cos(a) + across * Mathf.Sin(a), color);
		}
		Fan(start);
	}

	void Vertex(Vector2 point, Color color)
	{
		points.Add(point);
		colors.Add(color);
	}

	void Fan(int start)
	{
		for (int i = 0; i < 8; i++)
		{
			indices.Add(start);
			indices.Add(start + 1 + (i + 1) % 8);
			indices.Add(start + 1 + i);
		}
	}
}
