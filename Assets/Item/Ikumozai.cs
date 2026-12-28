using UnityEngine;

public class Ikumozai : MonoBehaviour, IItem
{
	[SerializeField] private float healAmount = 100f;
	private bool consumed;

	public void OnPickup(GameObject playerObject)
	{
		if (consumed || playerObject == null) return;
		var player = playerObject.GetComponent<Player>();
		if (player == null || player.isDead || !player.HasArrivalInitialized ||
		    player.IsArrivalItemIgnored(GetComponent<Collider2D>())) return;
		consumed = true;
		player.PlayHairPickupFeedback();
		float previousHp = player.currentHP;
		player.Heal(healAmount);
		if (player.currentHP > previousHp)
			HealBurst.Spawn(player.transform.position + Vector3.up * 0.4f);
		GetComponent<SpriteRenderer>().enabled = false;
		// チェックポイントの復帰位置とトリガーは取得後も保持する。
	}
}
