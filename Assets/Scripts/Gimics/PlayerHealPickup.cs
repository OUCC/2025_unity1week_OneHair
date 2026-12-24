using UnityEngine;

/// <summary>Heals the player on contact and disappears after a successful pickup.</summary>
[RequireComponent(typeof(Collider2D))]
public sealed class PlayerHealPickup : MonoBehaviour
{
	[SerializeField, Min(1f)] private float healAmount = 25f;
	[SerializeField] private bool healToFull;
	private bool consumed;

	private void Reset()
	{
		GetComponent<Collider2D>().isTrigger = true;
	}

	private void OnTriggerEnter2D(Collider2D other) => TryHeal(other);
	private void OnTriggerStay2D(Collider2D other) => TryHeal(other);

	private void TryHeal(Collider2D other)
	{
		if (consumed) return;
		var player = other.GetComponentInParent<Player>();
		if (player == null || player.currentHP <= 0f || player.currentHP >= player.maxHP) return;
		consumed = true;
		player.Heal(healToFull ? player.maxHP : healAmount);
		Destroy(gameObject);
	}
}
