using System.Collections;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
	[Header("Target")]
	public Transform target;        // 追いかける対象（プレイヤー）
	public Vector3 offset = new Vector3(0, 0, -10); // プレイヤーとの距離（Zは-10推奨）

	[Header("Settings")]
	public float smoothTime = 0.3f; // 追う速さのなめらかさ（小さいほど速く追う）
	public float maxSpeed = 10.0f;  // 追う速度の限界値

	private bool isFirstFrame = true;
	private Vector3 currentVelocity;

	private Camera cam;
	private float defaultOrthoSize;
	private float defaultOffsetZ;
	private float defaultOffsetY;
	private bool isDeathZooming = false;
	private Coroutine zoomCoroutine;

	void Awake()
	{
		cam = GetComponent<Camera>();
		if (cam != null && cam.orthographic)
		{
			defaultOrthoSize = cam.orthographicSize;
		}
		defaultOffsetZ = offset.z;
		defaultOffsetY = offset.y;
	}

	void Update()
	{
		if (target != null && currentVelocity == Vector3.zero && isFirstFrame)
		{
			Vector3 targetPosition = target.position + offset;
			targetPosition.z = offset.z;
			transform.position = targetPosition;
			isFirstFrame = false;
		}
	}

	void LateUpdate()
	{
		if (target == null) return;

		Vector3 targetPosition = target.position + offset;

		// 死亡ズーム中は動的に近づけたZ値を使用し、通常時は-10fを維持
		targetPosition.z = isDeathZooming ? offset.z : -10f;

		transform.position = Vector3.SmoothDamp(
			transform.position,
			targetPosition,
			ref currentVelocity,
			isDeathZooming ? 0.08f : smoothTime,
			maxSpeed
		);
	}

	/// <summary>
	/// 死亡時にカメラをプレイヤーへ近づける
	/// </summary>
	public void StartDeathZoom(float duration, float zoomRatio)
	{
		offset.y = 0f;
		if (zoomCoroutine != null)
			StopCoroutine(zoomCoroutine);

		zoomCoroutine = StartCoroutine(DeathZoomRoutine(duration, zoomRatio));
	}

	private IEnumerator DeathZoomRoutine(float duration, float zoomRatio)
	{
		isDeathZooming = true;
		float startOrtho = cam != null && cam.orthographic ? cam.orthographicSize : 5f;
		float targetOrtho = defaultOrthoSize * zoomRatio;

		float startZ = offset.z;
		// Z=0のプレイヤーに近づく（例: -10 -> -4）
		float targetZ = defaultOffsetZ * zoomRatio;

		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.001f));
			float ease = 1f - Mathf.Pow(1f - t, 3f);

			if (cam != null && cam.orthographic)
			{
				cam.orthographicSize = Mathf.Lerp(startOrtho, targetOrtho, ease);
			}
			offset.z = Mathf.Lerp(startZ, targetZ, ease);

			yield return null;
		}

		if (cam != null && cam.orthographic)
		{
			cam.orthographicSize = targetOrtho;
		}
		offset.z = targetZ;
	}

	/// <summary>
	/// リスポーン時にカメラの距離・ズームを元に戻す
	/// </summary>
	public void ResetZoom()
	{
		if (zoomCoroutine != null)
		{
			StopCoroutine(zoomCoroutine);
			zoomCoroutine = null;
		}

		isDeathZooming = false;
		offset.z = defaultOffsetZ;
		offset.y = defaultOffsetY;

		if (cam != null && cam.orthographic)
		{
			cam.orthographicSize = defaultOrthoSize;
		}
	}

	/// <summary>ワープ先へ追従カメラを即座に移動する。</summary>
	public void SnapToTarget()
	{
		if (target == null) return;
		currentVelocity = Vector3.zero;
		isFirstFrame = false;
		Vector3 position = target.position + offset;
		position.z = isDeathZooming ? offset.z : -10f;
		transform.position = position;
	}
}
