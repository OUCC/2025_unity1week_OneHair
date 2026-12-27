using UnityEngine;

/// <summary>回復したプレイヤーの位置で再生する短い粒子と光輪。</summary>
public sealed class HealBurst : MonoBehaviour
{
	private static Material sharedMaterial;
	private static Texture2D softDot;
	private LineRenderer ring;
	private float elapsed;
	private const float Duration = 0.85f;

	public static void Spawn(Vector3 position)
	{
		new GameObject("Heal Burst").AddComponent<HealBurst>().Initialize(position);
	}

	private static Material Material
	{
		get
		{
			if (sharedMaterial != null) return sharedMaterial;
			var shader = Shader.Find("Sprites/Default");
			if (shader == null) return null;
			softDot = new Texture2D(32, 32, TextureFormat.RGBA32, false);
			for (int y = 0; y < 32; y++)
			for (int x = 0; x < 32; x++)
			{
				float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
				softDot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 3f)));
			}
			softDot.Apply();
			sharedMaterial = new Material(shader) { mainTexture = softDot };
			return sharedMaterial;
		}
	}

	private void Initialize(Vector3 position)
	{
		transform.position = position + Vector3.back * 0.2f;
		var particles = gameObject.AddComponent<ParticleSystem>();
		particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		var main = particles.main;
		main.duration = 0.6f;
		main.loop = false;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
		main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 1f, 0.42f), new Color(1f, 0.86f, 0.35f));
		main.gravityModifier = -0.15f;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		var emission = particles.emission;
		emission.rateOverTime = 0;
		emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
		var shape = particles.shape;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.radius = 0.3f;
		var lifetime = particles.colorOverLifetime;
		lifetime.enabled = true;
		var gradient = new Gradient();
		gradient.SetKeys(
			new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
			new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
		lifetime.color = gradient;
		var renderer = particles.GetComponent<ParticleSystemRenderer>();
		renderer.sharedMaterial = Material;
		renderer.sortingOrder = 20;
		var ringObject = new GameObject("Light Ring");
		ringObject.transform.SetParent(transform, false);
		ring = ringObject.AddComponent<LineRenderer>();
		ring.useWorldSpace = false;
		ring.loop = true;
		ring.positionCount = 48;
		ring.widthMultiplier = 0.045f;
		ring.sharedMaterial = Material;
		ring.sortingOrder = 19;
		particles.Play();
	}

	private void Update()
	{
		elapsed += Time.deltaTime;
		float t = Mathf.Clamp01(elapsed / Duration);
		float radius = Mathf.Lerp(0.25f, 1.25f, 1f - (1f - t) * (1f - t));
		Color color = new Color(0.55f, 1f, 0.5f, 1f - t);
		ring.startColor = ring.endColor = color;
		for (int i = 0; i < 48; i++)
		{
			float angle = i * Mathf.PI * 2f / 48f;
			ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
		}
		if (t >= 1f) Destroy(gameObject);
	}
}
