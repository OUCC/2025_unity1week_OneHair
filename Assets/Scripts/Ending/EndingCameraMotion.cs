using Unity.Cinemachine;
using UnityEngine;

/// <summary>TimelineのキーでCinemachine出力にカメラ揺れとズームアウトを加える。</summary>
[DefaultExecutionOrder(10000)]
public sealed class EndingCameraMotion : MonoBehaviour
{
	[SerializeField] private Camera outputCamera;
	[SerializeField] private CinemachineBrain brain;
	[SerializeField, Min(0f)] public float shakeAmplitude;
	[SerializeField, Range(0f, 1f)] public float pullBack;
	[SerializeField, Min(0f)] private float pullBackAmount = 4f;

	private float elapsed;

	private void Reset()
	{
		outputCamera = GetComponent<Camera>();
		brain = GetComponent<CinemachineBrain>();
	}

	private void LateUpdate()
	{
		if (outputCamera == null || brain == null || brain.ActiveVirtualCamera == null) return;
		elapsed += Time.unscaledDeltaTime;

		CameraState state = brain.State;
		Vector3 position = state.RawPosition + state.PositionCorrection;
		float x = Mathf.Sin(elapsed * 47f) * Mathf.Sin(elapsed * 19f);
		float y = Mathf.Cos(elapsed * 41f) * Mathf.Sin(elapsed * 23f);
		position.x += x * shakeAmplitude;
		position.y += y * shakeAmplitude;
		Quaternion rotation = state.RawOrientation * state.OrientationCorrection;
		outputCamera.transform.SetPositionAndRotation(position, rotation);

		if (outputCamera.orthographic)
			outputCamera.orthographicSize = state.Lens.OrthographicSize + pullBack * pullBackAmount;
	}
}
