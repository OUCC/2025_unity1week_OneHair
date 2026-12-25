using UnityEngine;
using ScreenPocket;

public class BackGround : MonoBehaviour
{
	[Header("Sky Settings")]
	public Color SkyTopColor;
	public Color SkyBottomColor;
	public RawImage4Color skyImage;

	[Header("Camera")]
	public Camera mainCamera;

	private GameManager gameManager;
	private Color originalTop;
	private Color originalBottom;

	private void Awake()
	{
		originalTop = SkyTopColor;
		originalBottom = SkyBottomColor;
	}

	public void ApplyStageColors(StageStartPoint stage)
	{
		if (stage == null) return;
		if (stage.OverrideSkyColors)
		{
			SkyTopColor = stage.SkyTop;
			SkyBottomColor = stage.SkyBottom;
			return;
		}
		switch (stage.Order)
		{
			case 2: SkyTopColor = new Color(0.22f, 0.43f, 0.68f); SkyBottomColor = new Color(0.95f, 0.75f, 0.48f); break;
			case 3: SkyTopColor = new Color(0.13f, 0.13f, 0.30f); SkyBottomColor = new Color(0.67f, 0.42f, 0.49f); break;
			case 4: SkyTopColor = new Color(0.12f, 0.25f, 0.48f); SkyBottomColor = new Color(0.62f, 0.87f, 0.98f); break;
			default: SkyTopColor = originalTop; SkyBottomColor = originalBottom; break;
		}
	}

	void Start()
	{
		var gmTransform = transform.Find("GameManager");
		if (gmTransform != null) gameManager = gmTransform.GetComponent<GameManager>();
		else gameManager = FindObjectOfType<GameManager>();

		if (mainCamera == null) mainCamera = Camera.main;
	}

	void Update()
	{
		if (gameManager == null || mainCamera == null) return;

		UpdateSky();
	}

	void UpdateSky()
	{
		float currentMaxHeight = Mathf.Max(0.01f, gameManager.maxHeight);
		float height = Mathf.Clamp(mainCamera.transform.position.y + 5f, 0f, currentMaxHeight);
		float t1 = height / currentMaxHeight;
		height = Mathf.Clamp(mainCamera.transform.position.y - 5f, 0f, currentMaxHeight);
		float t2 = height / currentMaxHeight;
		Color currentColor1 = Color.Lerp(SkyBottomColor, SkyTopColor, t1);
		Color currentColor2 = Color.Lerp(SkyBottomColor, SkyTopColor, t2);

		if (skyImage != null)
		{
			skyImage.leftTopColor = currentColor1;
			skyImage.rightTopColor = currentColor1;
			skyImage.leftBottomColor = currentColor2;
			skyImage.rightBottomColor = currentColor2;
		}
	}
}
