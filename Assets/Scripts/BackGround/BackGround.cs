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
		float currentMaxHeight = gameManager.maxHeight;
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