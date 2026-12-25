using UnityEngine;

public sealed class EndingHairGrowthController : MonoBehaviour
{
	[SerializeField] private Transform player;
	[SerializeField] private GameObject goldHair1;
	[SerializeField] private GameObject goldHair2;
	[SerializeField] private EndingCreditsController creditsController;
	[SerializeField] private GameObject creditsViewport;
	[SerializeField] private GameObject spaceBackground;
	[SerializeField] private Transform[] verticalSegments;
	[SerializeField] private Transform[] spaceSegments;
	[SerializeField] private GameObject[] hideWhenEnteringSpace;

	[Header("Vertical Loop Settings")]
	[SerializeField, Min(0.05f)] private float verticalSegmentHeight = 1.4f; // 実際の画像高さより少し小さめにする
	[SerializeField, Min(0.001f)] private float verticalScale = 0.12f;
	[SerializeField, Min(0.01f)] private float verticalRiseSpeed = 18f;

	[Header("Space Trail Settings")]
	[SerializeField] private Transform spaceRevealMask; // 伸びる演出に使うSpriteMask（任意）
	[SerializeField] private Vector3 maskStartPos;
	[SerializeField] private Vector3 maskEndPos;
	[SerializeField, Min(0.1f)] private float spaceRevealDuration = 2.0f;

	private float verticalStartTime;
	private float spaceStartTime;
	private bool verticalStarted;
	private bool spaceStarted;
	private Vector3[] spacePositions;

	private void Awake()
	{
		CacheSpacePositions();
		SetInactive(verticalSegments);
		SetInactive(spaceSegments);
	}

	public void ShowGoldHair1()
	{
		if (goldHair1 != null) goldHair1.SetActive(true);
		if (goldHair2 != null) goldHair2.SetActive(false);
	}

	public void SwitchToGoldHair2()
	{
		if (goldHair1 != null) goldHair1.SetActive(false);
		if (goldHair2 != null) goldHair2.SetActive(true);
	}

	public void BeginVerticalBurst()
	{
		if (player == null || verticalSegments == null || verticalSegments.Length == 0) return;

		if (goldHair1 != null) goldHair1.SetActive(false);
		if (goldHair2 != null) goldHair2.SetActive(false);

		verticalStartTime = Time.unscaledTime;
		verticalStarted = true;

		// 全セグメントを最初から隙間なく等間隔で並べて表示する
		for (int i = 0; i < verticalSegments.Length; i++)
		{
			Transform segment = verticalSegments[i];
			if (segment == null) continue;
			segment.rotation = Quaternion.identity;
			segment.localScale = Vector3.one * verticalScale;
			segment.gameObject.SetActive(true);
		}
	}

	public void SkipToSpaceEnd()
	{
		verticalStarted = false;
		spaceStarted = false;
		SetInactive(verticalSegments);

		if (hideWhenEnteringSpace != null)
			foreach (GameObject sceneObject in hideWhenEnteringSpace)
				if (sceneObject != null) sceneObject.SetActive(false);

		if (spaceBackground != null) spaceBackground.SetActive(true);
		CacheSpacePositions();
		if (spaceSegments != null)
			for (int i = 0; i < spaceSegments.Length; i++)
			{
				if (spaceSegments[i] == null) continue;
				spaceSegments[i].position = spacePositions[i];
				spaceSegments[i].gameObject.SetActive(true);
			}

		if (spaceRevealMask != null) spaceRevealMask.localPosition = maskEndPos;
	}

	public void StartCredits()
	{
		if (creditsViewport != null) creditsViewport.SetActive(true);
		if (creditsController != null) creditsController.StartCredits();
	}

	public void BeginSpaceTrail()
	{
		if (spaceSegments == null || spaceSegments.Length == 0) return;

		CacheSpacePositions();
		spaceStartTime = Time.unscaledTime;
		spaceStarted = true;
		verticalStarted = false;
		SetInactive(verticalSegments);

		if (hideWhenEnteringSpace != null)
		{
			foreach (GameObject sceneObject in hideWhenEnteringSpace)
				if (sceneObject != null) sceneObject.SetActive(false);
		}

		// 個別に出現させず、最初からすべて繋げて表示しておく
		for (int i = 0; i < spaceSegments.Length; i++)
		{
			if (spaceSegments[i] == null) continue;
			spaceSegments[i].position = spacePositions[i];
			spaceSegments[i].gameObject.SetActive(true);
		}

		if (spaceRevealMask != null)
			spaceRevealMask.localPosition = maskStartPos;
	}

	private void Update()
	{
		if (verticalStarted) UpdateVerticalSegments();
		if (spaceStarted) UpdateSpaceReveal();
	}

	private void UpdateVerticalSegments()
	{
		float elapsed = Time.unscaledTime - verticalStartTime;
		float loopLength = verticalSegments.Length * verticalSegmentHeight;

		for (int i = 0; i < verticalSegments.Length; i++)
		{
			Transform segment = verticalSegments[i];
			if (segment == null) continue;

			// インターバル計算を廃止し、配列インデックス×高さで厳密に等間隔配置してからループさせる
			float offset = i * verticalSegmentHeight;
			float distance = Mathf.Repeat(elapsed * verticalRiseSpeed + offset, loopLength);
			segment.position = player.position + new Vector3(0f, 0.21f + distance, -0.32f);
		}
	}

	private void UpdateSpaceReveal()
	{
		if (spaceRevealMask == null) return;

		float t = Mathf.Clamp01((Time.unscaledTime - spaceStartTime) / spaceRevealDuration);
		float smoothT = Mathf.SmoothStep(0f, 1f, t);
		spaceRevealMask.localPosition = Vector3.Lerp(maskStartPos, maskEndPos, smoothT);
	}

	private void CacheSpacePositions()
	{
		if (spaceSegments == null) return;
		spacePositions = new Vector3[spaceSegments.Length];
		for (int i = 0; i < spaceSegments.Length; i++)
			if (spaceSegments[i] != null) spacePositions[i] = spaceSegments[i].position;
	}

	private static void SetInactive(Transform[] segments)
	{
		if (segments == null) return;
		foreach (Transform segment in segments)
			if (segment != null) segment.gameObject.SetActive(false);
	}
}
