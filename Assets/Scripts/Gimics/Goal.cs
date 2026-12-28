using UnityEngine;

public class Goal : MonoBehaviour
{
	[SerializeField] private string playerTag = "Player";
	[SerializeField] private bool transitionToEnding;
	[SerializeField] private string endingSceneName = "EndingMovie";

	private bool isCleared = false;

	public void Start()
	{
		//自身の高さをGameManagerに通知
		if (GameManager.Instance != null)
		{
			GameManager.Instance.maxHeight = transform.position.y;

		}
	}
	private void OnCollisionEnter2D(Collision2D other)
	{
		if (isCleared) return;
		if (!other.gameObject.CompareTag(playerTag)) return;

		isCleared = true;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.ClearGame();
		}
		else
		{
			Debug.LogWarning("GameManager.Instance が存在しません");
		}

		if (transitionToEnding)
		{
			PlayerPrefs.SetInt(CutSceneController.GameClearedKey, 1);
			PlayerPrefs.Save();
			var player = other.gameObject.GetComponent<Player>() ?? other.gameObject.GetComponentInParent<Player>();
			if (player != null)
			{
				player.enabled = false;
				var body = player.GetComponent<Rigidbody2D>();
				if (body != null)
				{
					body.linearVelocity = Vector2.zero;
					body.angularVelocity = 0f;
					body.simulated = false;
				}
			}
			Time.timeScale = 1f;
			SceneTransition.Load(endingSceneName);
		}
	}
}
