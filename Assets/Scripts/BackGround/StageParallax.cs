using UnityEngine;

// CameraFollow の移動後に、各レイヤーの初期配置を基準に視差を付ける。
[DefaultExecutionOrder(100)]
public sealed class StageParallax : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Vector2 parallax;
    [SerializeField] private float cloudSpeed;
    [SerializeField] private float loopWidth = 48f;

    private Vector3 origin;

    private void Awake()
    {
        origin = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = cameraTransform.position;
        transform.position = origin + new Vector3(
            cameraPosition.x * (1f - parallax.x),
            cameraPosition.y * (1f - parallax.y), 0f);

        if (cloudSpeed <= 0f) return;

        // 画面の外側で折り返し、カメラが逆走しても雲の間隔を保つ。
        float left = cameraPosition.x - loopWidth * 0.5f;
        foreach (Transform cloud in transform)
        {
            Vector3 position = cloud.position;
            position.x = left + Mathf.Repeat(position.x - left + cloudSpeed * Time.deltaTime, loopWidth);
            cloud.position = position;
        }
    }
}
