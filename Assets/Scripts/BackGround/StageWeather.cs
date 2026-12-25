using UnityEngine;

/// <summary>全ステージ共通の雲と、砂埃・降雪をカメラの表示範囲に描画する。</summary>
[DefaultExecutionOrder(210)]
public sealed class StageWeather : MonoBehaviour
{
	private sealed class Particle
	{
		public SpriteRenderer renderer;
		public float x, y, speed, size, phase;
	}
	private readonly System.Collections.Generic.List<Particle> clouds = new();
	private readonly System.Collections.Generic.List<Particle> dust = new();
	private readonly System.Collections.Generic.List<Particle> snow = new();
	private Camera cam;
	private float dustAmount, snowAmount, lowCloud, targetDust, targetSnow, targetLow;
	private Sprite dustSprite, snowSprite;

	public void Initialize(Sprite[] cloudSprites)
	{
		var random = new System.Random(314);
		if (cloudSprites != null && cloudSprites.Length > 0)
			for (int i = 0; i < 9; i++)
			{
				var sprite = cloudSprites[i % cloudSprites.Length];
				if (sprite == null) continue;
				clouds.Add(Create(sprite, "Cloud", -65, random, 1.5f + (float)random.NextDouble() * 2.5f));
			}
		dustSprite = LoadSprite("Dust");
		snowSprite = LoadSprite("Snow");
		if (dustSprite != null)
			for (int i = 0; i < 32; i++) dust.Add(Create(dustSprite, "Dust", -55, random, .4f + (float)random.NextDouble() * 1.5f));
		if (snowSprite != null)
			for (int i = 0; i < 70; i++) snow.Add(Create(snowSprite, "Snow", -50, random, .035f + (float)random.NextDouble() * .10f));
	}

	private Sprite LoadSprite(string name)
	{
		var texture = Resources.Load<Texture2D>("StageWeather/" + name);
		return texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
	}

	private Particle Create(Sprite sprite, string name, int order, System.Random random, float size)
	{
		var go = new GameObject(name);
		go.transform.SetParent(transform, false);
		var renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sortingOrder = order;
		return new Particle { renderer = renderer, x = (float)random.NextDouble(), y = (float)random.NextDouble(),
			speed = .6f + (float)random.NextDouble(), size = size, phase = (float)random.NextDouble() * 6.28f };
	}

	public void SetStage(int order)
	{
		targetDust = order == 2 ? 1f : 0f;
		targetSnow = order == 4 ? 1f : 0f;
		targetLow = order == 4 ? 1f : 0f;
	}

	private void LateUpdate()
	{
		if (cam == null) cam = Camera.main;
		if (cam == null || !cam.orthographic) return;
		float blend = 1f - Mathf.Exp(-2.5f * Time.unscaledDeltaTime);
		dustAmount = Mathf.Lerp(dustAmount, targetDust, blend);
		snowAmount = Mathf.Lerp(snowAmount, targetSnow, blend);
		lowCloud = Mathf.Lerp(lowCloud, targetLow, blend);
		float h = cam.orthographicSize * 2f, w = h * cam.aspect;
		Vector3 p = cam.transform.position;
		float time = Time.unscaledTime;
		foreach (var c in clouds)
		{
			float x = Mathf.Repeat(c.x + time * .009f * c.speed - p.x * .002f, 1.5f) - .25f;
			float y = Mathf.Lerp(.57f + c.y * .35f, .25f + c.y * .32f, lowCloud);
			Place(c, p, w, h, x, y, c.size, c.size * .35f, new Color(1, 1, 1, .62f));
		}
		foreach (var c in dust)
		{
			float x = Mathf.Repeat(c.x + time * .065f * c.speed - p.x * .003f, 1.3f) - .15f;
			float y = Mathf.Repeat(c.y + Mathf.Sin(time + c.phase) * .025f, 1f);
			Place(c, p, w, h, x, y, c.size, c.size * .18f, new Color(.94f, .71f, .34f, dustAmount * .55f));
		}
		foreach (var c in snow)
		{
			float x = Mathf.Repeat(c.x + time * .012f * c.speed + Mathf.Sin(time * .8f + c.phase) * .025f, 1.1f) - .05f;
			float y = 1.05f - Mathf.Repeat(c.y + time * .075f * c.speed, 1.1f);
			Place(c, p, w, h, x, y, c.size, c.size, new Color(.9f, .97f, 1f, snowAmount * .9f));
		}
	}

	private static void Place(Particle c, Vector3 p, float w, float h, float x, float y, float sx, float sy, Color color)
	{
		var r = c.renderer;
		r.enabled = color.a > .01f;
		if (!r.enabled) return;
		r.color = color;
		var size = r.sprite.bounds.size;
		r.transform.position = new Vector3(p.x + (x - .5f) * w, p.y + (y - .5f) * h, p.z + 9f);
		r.transform.localScale = new Vector3(sx / size.x, sy / size.y, 1f);
	}

	private void OnDestroy()
	{
		if (dustSprite != null) Destroy(dustSprite);
		if (snowSprite != null) Destroy(snowSprite);
	}
}
