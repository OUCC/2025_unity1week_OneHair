using System.Collections.Generic;
using UnityEngine;

/// <summary>Heals the player on contact and disappears after a successful pickup.</summary>
[RequireComponent(typeof(Collider2D))]
public sealed class PlayerHealPickup : MonoBehaviour
{
	[SerializeField, Min(1f)] private float healAmount = 25f;
	[SerializeField] private bool healToFull;
	private bool consumed;
	private readonly HashSet<Collider2D> arrivalContacts = new HashSet<Collider2D>();

	private void Reset()
	{
		GetComponent<Collider2D>().isTrigger = true;
	}

	public void IgnoreArrivalContact(Collider2D other) => arrivalContacts.Add(other);
	public void ForgetArrivalContact(Collider2D other) => arrivalContacts.Remove(other);

	private void OnTriggerEnter2D(Collider2D other) => TryHeal(other);
	private void OnTriggerStay2D(Collider2D other) => TryHeal(other);
	private void OnTriggerExit2D(Collider2D other) => arrivalContacts.Remove(other);

	private void TryHeal(Collider2D other)
	{
		if (consumed) return;
		var player = other.GetComponentInParent<Player>();
		if (player == null || !player.HasArrivalInitialized) return;
		// 到着地点に重なっている間は取得せず、離れてから再接触できる。
		if (arrivalContacts.Contains(other)) return;
		consumed = true;
		player.PlayHairPickupFeedback();
		if (player.currentHP > 0f && player.currentHP < player.maxHP)
			player.Heal(healToFull ? player.maxHP : healAmount);
		else
			player.FlashHairGreen();
		HealBurst.Spawn(player.transform.position);
		Destroy(gameObject);
	}
}
