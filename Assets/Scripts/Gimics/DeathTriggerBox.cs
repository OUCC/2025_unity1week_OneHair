using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class DeathTriggerBox : MonoBehaviour
{
	private void Reset()
	{
		GetComponent<BoxCollider2D>().isTrigger = true;
	}

	private void Awake()
	{
		GetComponent<BoxCollider2D>().isTrigger = true;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		var player = other.GetComponentInParent<Player>();
		if (player == null || player.isDead) return;
		var manager = GameManager.Instance;
		if (manager != null)
		{
			if (manager.IsPlaying()) manager.GameOver();
		}
		else player.Die();
	}

	private void OnDrawGizmosSelected()
	{
		var box = GetComponent<BoxCollider2D>();
		if (box == null) return;
		Gizmos.matrix = transform.localToWorldMatrix;
		Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.3f);
		Gizmos.DrawCube(box.offset, box.size);
		Gizmos.color = Color.red;
		Gizmos.DrawWireCube(box.offset, box.size);
	}
}
