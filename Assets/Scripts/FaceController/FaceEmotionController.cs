using UnityEngine;
using UnityEngine.InputSystem;

public enum FaceEmotion
{
	Normal,
	Angry,      // 怒り (H)
	Surprised,  // 驚き (J)
	Crying,     // 泣き (K)
	PaleFear,   // 恐怖で青ざめる (L)
	HairDepleted
}

public class FaceEmotionController : MonoBehaviour
{
	[Header("Face Renderer & Transform")]
	[SerializeField] private SpriteRenderer faceRenderer;
	[SerializeField] private SpriteRenderer baseHeadRenderer; // のっぺらぼうベース（白・グレー陰影のみ）
	[SerializeField] private Transform faceTransform;           // Shake・Squash&Stretch対象

	[Header("Overlays (位置固定・透過度フェードのみ)")]
	[SerializeField] private GameObject angryOverlay;
	[SerializeField] private GameObject surprisedOverlay;
	[SerializeField] private GameObject cryingOverlay;
	[SerializeField] private GameObject paleFearOverlay;

	[Header("Overlay Target Alpha (終端の透過度)")]
	[SerializeField, Range(0f, 1f)] private float angryMaxAlpha = 0.7f;
	[SerializeField, Range(0f, 1f)] private float surprisedMaxAlpha = 0.7f;
	[SerializeField, Range(0f, 1f)] private float cryingMaxAlpha = 0.7f;
	[SerializeField, Range(0f, 1f)] private float paleFearMaxAlpha = 0.7f;

	[Header("UV Landmarks (0.0 ~ 1.0)")]
	[SerializeField] private Vector2 leftEyeUV = new Vector2(0.35f, 0.60f);
	[SerializeField] private Vector2 rightEyeUV = new Vector2(0.65f, 0.60f);
	[SerializeField] private Vector2 mouthUV = new Vector2(0.50f, 0.30f);

	[Header("Skin Sampling UV (肌色抽出ポイント)")]
	[SerializeField] private Vector2 leftCheekUV = new Vector2(0.35f, 0.45f);
	[SerializeField] private Vector2 rightCheekUV = new Vector2(0.65f, 0.45f);
	[SerializeField] private Vector2 foreheadUV = new Vector2(0.50f, 0.68f);

	[Header("Transition & Debug")]
	[SerializeField] private float lerpSpeed = 8f;
	[SerializeField] private bool enableDebugKeys = true;

	private static readonly int MainTexID = Shader.PropertyToID("_MainTex");
	private static readonly int LeftEyeID = Shader.PropertyToID("_LeftEyePos");
	private static readonly int RightEyeID = Shader.PropertyToID("_RightEyePos");
	private static readonly int MouthID = Shader.PropertyToID("_MouthPos");
	private static readonly int AngerID = Shader.PropertyToID("_Anger");
	private static readonly int SurpriseID = Shader.PropertyToID("_Surprise");
	private static readonly int SadnessID = Shader.PropertyToID("_Sadness");
	private static readonly int TintColorID = Shader.PropertyToID("_EmotionTint");
	private static readonly int TargetSkinColorID = Shader.PropertyToID("_TargetSkinColor");

	private Material faceMat;
	private Vector3 baseScale;
	private Vector3 baseLocalPos;
	private Vector3 targetScale;
	private Vector3 originalFaceScale;
	private Vector2 originalFaceSize = Vector2.one;
	private Sprite runtimePhotoSprite;

	private float targetAnger, currentAnger;
	private float targetSurprise, currentSurprise;
	private float targetSadness, currentSadness;

	private Color baseSkinColor = Color.white;
	private Color targetTint = Color.white;
	private Color currentTint = Color.white;

	private float targetAngryAlpha, currentAngryAlpha;
	private float targetSurprisedAlpha, currentSurprisedAlpha;
	private float targetCryingAlpha, currentCryingAlpha;
	private float targetPaleFearAlpha, currentPaleFearAlpha;

	private SpriteRenderer[] angrySprites;
	private SpriteRenderer[] surprisedSprites;
	private SpriteRenderer[] cryingSprites;
	private SpriteRenderer[] paleFearSprites;

	private float shakeIntensity;

	private bool initialized;

	private void Awake() => Initialize();

	private void Initialize()
	{
		if (initialized) return;
		initialized = true;
		if (faceTransform == null) faceTransform = transform;
		originalFaceScale = faceTransform.localScale;
		if (faceRenderer != null && faceRenderer.sprite != null)
		{
			// Sprite bounds are in local units and already account for import PPU.
			Vector3 size = faceRenderer.sprite.bounds.size;
			if (size.x > 0f && size.y > 0f) originalFaceSize = new Vector2(size.x, size.y);
		}
		baseScale = originalFaceScale;
		targetScale = baseScale;
		baseLocalPos = faceTransform.localPosition;

		if (faceRenderer != null)
		{
			faceMat = faceRenderer.material;
			if (faceRenderer.sprite != null && faceRenderer.sprite.texture != null)
			{
				Texture2D tex = faceRenderer.sprite.texture;
				faceMat.SetTexture(MainTexID, tex);
				SyncBaseHeadColor(tex);
			}
			ApplyLandmarks();
		}

		angrySprites = CacheSprites(angryOverlay);
		surprisedSprites = CacheSprites(surprisedOverlay);
		cryingSprites = CacheSprites(cryingOverlay);
		paleFearSprites = CacheSprites(paleFearOverlay);

		ApplyOverlayAlpha(angryOverlay, angrySprites, 0f);
		ApplyOverlayAlpha(surprisedOverlay, surprisedSprites, 0f);
		ApplyOverlayAlpha(cryingOverlay, cryingSprites, 0f);
		ApplyOverlayAlpha(paleFearOverlay, paleFearSprites, 0f);
	}

	private void OnDestroy()
	{
		if (runtimePhotoSprite != null) Destroy(runtimePhotoSprite);
		if (faceMat != null) Destroy(faceMat);
	}

	private void Update()
	{
		if (enableDebugKeys && Keyboard.current != null)
		{
			var kb = Keyboard.current;
			if (kb.hKey.wasPressedThisFrame) SetEmotion(FaceEmotion.Angry);
			if (kb.jKey.wasPressedThisFrame) SetEmotion(FaceEmotion.Surprised);
			if (kb.kKey.wasPressedThisFrame) SetEmotion(FaceEmotion.Crying);
			if (kb.lKey.wasPressedThisFrame) SetEmotion(FaceEmotion.PaleFear);
			if (kb.gKey.wasPressedThisFrame) SetEmotion(FaceEmotion.Normal);
		}

		ApplyEmotion(Time.deltaTime * lerpSpeed);
	}

	public void SnapToEmotion(FaceEmotion emotion)
	{
		SetEmotion(emotion);
		ApplyEmotion(1f);
	}

	private void ApplyEmotion(float dt)
	{

		currentAnger = Mathf.Lerp(currentAnger, targetAnger, dt);
		currentSurprise = Mathf.Lerp(currentSurprise, targetSurprise, dt);
		currentSadness = Mathf.Lerp(currentSadness, targetSadness, dt);
		currentTint = Color.Lerp(currentTint, targetTint, dt);

		if (faceMat != null)
		{
			faceMat.SetFloat(AngerID, currentAnger);
			faceMat.SetFloat(SurpriseID, currentSurprise);
			faceMat.SetFloat(SadnessID, currentSadness);
			faceMat.SetColor(TintColorID, currentTint);
		}

		// BaseHead（のっぺらぼう）の色も感情Tintと同期
		if (baseHeadRenderer != null)
		{
			baseHeadRenderer.color = baseSkinColor * currentTint;
		}

		currentAngryAlpha = Mathf.Lerp(currentAngryAlpha, targetAngryAlpha, dt);
		currentSurprisedAlpha = Mathf.Lerp(currentSurprisedAlpha, targetSurprisedAlpha, dt);
		currentCryingAlpha = Mathf.Lerp(currentCryingAlpha, targetCryingAlpha, dt);
		currentPaleFearAlpha = Mathf.Lerp(currentPaleFearAlpha, targetPaleFearAlpha, dt);

		ApplyOverlayAlpha(angryOverlay, angrySprites, currentAngryAlpha);
		ApplyOverlayAlpha(surprisedOverlay, surprisedSprites, currentSurprisedAlpha);
		ApplyOverlayAlpha(cryingOverlay, cryingSprites, currentCryingAlpha);
		ApplyOverlayAlpha(paleFearOverlay, paleFearSprites, currentPaleFearAlpha);

		faceTransform.localScale = Vector3.Lerp(faceTransform.localScale, targetScale, dt);

		if (shakeIntensity > 0f)
		{
			Vector2 offset = Random.insideUnitCircle * shakeIntensity;
			faceTransform.localPosition = baseLocalPos + new Vector3(offset.x, offset.y, 0f);
		}
		else
		{
			faceTransform.localPosition = Vector3.Lerp(faceTransform.localPosition, baseLocalPos, dt);
		}
	}

	public void SetPhoto(Texture2D photo)
	{
		SetPhoto(photo, leftEyeUV, rightEyeUV, mouthUV);
	}

	public void SetPhoto(Texture2D photo, Vector2 leftEye, Vector2 rightEye, Vector2 mouth)
	{
		Initialize();
		leftEyeUV = leftEye;
		rightEyeUV = rightEye;
		mouthUV = mouth;

		if (faceRenderer != null && photo != null)
		{
			int size = Mathf.Min(photo.width, photo.height);
			int x = (photo.width - size) / 2;
			int y = (photo.height - size) / 2;
			var rect = new Rect(x, y, size, size);

			// Match the imported face's local dimensions regardless of photo resolution.
			// The saved crop is square, while the original face can be rectangular.
			float pixelsPerUnit = size / originalFaceSize.x;
			if (runtimePhotoSprite != null) Destroy(runtimePhotoSprite);
			runtimePhotoSprite = Sprite.Create(photo, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit);
			faceRenderer.sprite = runtimePhotoSprite;
			baseScale = originalFaceScale;
			baseScale.y *= originalFaceSize.y / originalFaceSize.x;
			faceTransform.localScale = baseScale;
			// 写真の表示範囲を頭の実際の描画サイズに合わせる。
			if (baseHeadRenderer != null && baseHeadRenderer.sprite != null && faceTransform.parent != null)
			{
				Bounds headBounds = baseHeadRenderer.bounds;
				Bounds faceBounds = faceRenderer.bounds;
				if (faceBounds.size.x > 0.0001f && faceBounds.size.y > 0.0001f)
				{
					baseScale.x *= headBounds.size.x / faceBounds.size.x;
					baseScale.y *= headBounds.size.y / faceBounds.size.y;
					faceTransform.localScale = baseScale;
					Vector3 shift = headBounds.center - faceRenderer.bounds.center;
					shift.z = 0f;
					faceTransform.position += shift;
					baseLocalPos = faceTransform.localPosition;
				}
			}
			targetScale = baseScale;

			faceMat = faceRenderer.material;
			faceMat.SetTexture(MainTexID, photo);
			faceMat.SetColor(TintColorID, Color.white);
			AlignHeadMask(pixelsPerUnit, size);

			SyncBaseHeadColor(photo);
		}
		ApplyLandmarks();
	}

	// Map the photo quad into the head sprite's UV space so the photo stays
	// inside the existing head silhouette, even when sprite PPU or scale changes.
	private void AlignHeadMask(float photoPpu, int photoSize)
	{
		if (faceMat == null || !faceMat.HasProperty("_MaskUVScaleOffset") ||
			baseHeadRenderer == null || baseHeadRenderer.sprite == null) return;
		Sprite head = baseHeadRenderer.sprite;
		Vector2[] uv = head.uv;
		if (uv == null || uv.Length == 0 || head.rect.width <= 0 || head.rect.height <= 0) return;
		Vector2 uvMin = uv[0], uvMax = uv[0];
		foreach (Vector2 point in uv)
		{
			uvMin = Vector2.Min(uvMin, point);
			uvMax = Vector2.Max(uvMax, point);
		}
		float half = photoSize / photoPpu * .5f;
		Vector3 a = baseHeadRenderer.transform.InverseTransformPoint(
			faceTransform.TransformPoint(new Vector3(-half, -half, 0)));
		Vector3 b = baseHeadRenderer.transform.InverseTransformPoint(
			faceTransform.TransformPoint(new Vector3(half, half, 0)));
		Vector2 min = new Vector2((a.x * head.pixelsPerUnit + head.pivot.x) / head.rect.width,
			(a.y * head.pixelsPerUnit + head.pivot.y) / head.rect.height);
		Vector2 max = new Vector2((b.x * head.pixelsPerUnit + head.pivot.x) / head.rect.width,
			(b.y * head.pixelsPerUnit + head.pivot.y) / head.rect.height);
		Vector2 span = uvMax - uvMin;
		Vector2 offset = uvMin + Vector2.Scale(min, span);
		Vector2 scale = Vector2.Scale(max - min, span);
		faceMat.SetTexture("_MaskTex", head.texture);
		faceMat.SetVector("_MaskUVScaleOffset", new Vector4(scale.x, scale.y, offset.x, offset.y));
		faceMat.SetFloat("_HeadMaskInset", .008f);
	}

	private void SyncBaseHeadColor(Texture2D photo)
	{
		if (photo == null || !photo.isReadable) return;

		Color c1 = photo.GetPixelBilinear(leftCheekUV.x, leftCheekUV.y);
		Color c2 = photo.GetPixelBilinear(rightCheekUV.x, rightCheekUV.y);
		Color c3 = photo.GetPixelBilinear(foreheadUV.x, foreheadUV.y);
		Color avgSkin = (c1 + c2 + c3) / 3f;
		avgSkin.a = 1f;

		baseSkinColor = avgSkin;

		if (baseHeadRenderer != null)
		{
			baseHeadRenderer.color = baseSkinColor * currentTint;
		}

		if (faceMat != null)
		{
			faceMat.SetColor(TargetSkinColorID, baseSkinColor);
		}
	}

	private void ApplyLandmarks()
	{
		if (faceMat == null) return;
		faceMat.SetVector(LeftEyeID, leftEyeUV);
		faceMat.SetVector(RightEyeID, rightEyeUV);
		faceMat.SetVector(MouthID, mouthUV);
	}

	public void SetEmotion(FaceEmotion emotion)
	{
		Initialize();
		targetAnger = 0f;
		targetSurprise = 0f;
		targetSadness = 0f;
		targetTint = Color.white;
		shakeIntensity = 0f;
		targetScale = baseScale;

		targetAngryAlpha = 0f;
		targetSurprisedAlpha = 0f;
		targetCryingAlpha = 0f;
		targetPaleFearAlpha = 0f;

		switch (emotion)
		{
			case FaceEmotion.Normal:
				break;

			case FaceEmotion.Angry:
				targetAnger = 1f;
				targetTint = new Color(1f, 0.65f, 0.65f, 1f);
				shakeIntensity = 0.03f;
				targetScale = new Vector3(baseScale.x * 1.05f, baseScale.y * 0.95f, baseScale.z);
				targetAngryAlpha = angryMaxAlpha;
				break;

			case FaceEmotion.Surprised:
				targetSurprise = 1f;
				targetScale = new Vector3(baseScale.x * 0.90f, baseScale.y * 1.15f, baseScale.z);
				targetSurprisedAlpha = surprisedMaxAlpha;
				break;

			case FaceEmotion.Crying:
				targetSadness = 1f;
				targetTint = new Color(0.85f, 0.92f, 1f, 1f);
				targetScale = new Vector3(baseScale.x * 1.05f, baseScale.y * 0.90f, baseScale.z);
				targetCryingAlpha = cryingMaxAlpha;
				break;

			case FaceEmotion.HairDepleted:
				targetSurprise = 1f;
				targetSadness = 0.65f;
				targetTint = new Color(0.68f, 0.79f, 1f, 1f);
				targetPaleFearAlpha = paleFearMaxAlpha;
				targetSurprisedAlpha = surprisedMaxAlpha * 0.6f;
				break;

			case FaceEmotion.PaleFear:
				targetSadness = 0.7f;
				targetSurprise = 0.4f;
				targetTint = new Color(0.55f, 0.72f, 1f, 1f);
				shakeIntensity = 0.05f;
				targetPaleFearAlpha = paleFearMaxAlpha;
				break;
		}
	}

	private SpriteRenderer[] CacheSprites(GameObject root)
	{
		return root != null ? root.GetComponentsInChildren<SpriteRenderer>(true) : null;
	}

	private void ApplyOverlayAlpha(GameObject root, SpriteRenderer[] sprites, float alpha)
	{
		if (root == null) return;
		bool visible = alpha > 0.01f;
		if (root.activeSelf != visible) root.SetActive(visible);
		if (!visible || sprites == null) return;

		for (int i = 0; i < sprites.Length; i++)
		{
			if (sprites[i] == null) continue;
			Color c = sprites[i].color;
			c.a = alpha;
			sprites[i].color = c;
		}
	}
}
