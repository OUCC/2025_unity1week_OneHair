using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Damage accrues while a player is touching OR has their hair attached.</summary>
public sealed class BreakableDamageObject : MonoBehaviour
{
	[Header("Durability")]
	[SerializeField, Min(1)] private int maxDurability = 4;
	[SerializeField, Min(1)] private int jumpDamage = 1;
	[SerializeField, Min(0.05f)] private float damageInterval = 0.5f;
	[Header("Visuals")]
	[SerializeField] private SpriteRenderer bodyRenderer;
	[SerializeField] private SpriteRenderer crackRenderer;
	[SerializeField] private Sprite[] crackStages;
	[SerializeField] private Sprite brokenSprite;
	[SerializeField] private Collider2D objectCollider;
	[Header("Repair")]
	[SerializeField, Min(0f)] private float brokenSpriteDuration = 0.15f;
	[SerializeField, Min(0)] private float respawnDelay = 2f;
	[SerializeField, Min(0.01f)] private float regrowDuration = 0.7f;
	[SerializeField, Range(0.01f, 0.99f)] private float brokenScale = 0.2f;

	private readonly HashSet<Player> touchingPlayers = new HashSet<Player>();
	private readonly HashSet<Player> latchedPlayers = new HashSet<Player>();
	private int durability;
	private float damageTimer;
	private bool broken;
	private Vector3 originalScale;
	private Sprite originalSprite;

	private void Awake()
	{
		if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
		if (objectCollider == null) objectCollider = GetComponent<Collider2D>();
		if (bodyRenderer != null) originalSprite = bodyRenderer.sprite;
		originalScale = transform.localScale;
		durability = Mathf.Max(1, maxDurability);
		if (crackRenderer == null && bodyRenderer != null)
		{
			var overlay = new GameObject("CrackOverlay");
			overlay.transform.SetParent(transform, false);
			crackRenderer = overlay.AddComponent<SpriteRenderer>();
			crackRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
			crackRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
		}
		SetCrackVisible(false);
	}

	private void Update()
	{
		if (broken || (touchingPlayers.Count == 0 && latchedPlayers.Count == 0))
		{
			damageTimer = 0f;
			return;
		}
		damageTimer += Time.deltaTime;
		if (damageTimer >= damageInterval)
		{
			damageTimer %= damageInterval;
			ApplyDamage(1);
		}
	}

	public void ResetToInitialState()
	{
		StopAllCoroutines();
		var playersToRelease = new List<Player>(latchedPlayers);
		latchedPlayers.Clear();
		foreach (var player in playersToRelease)
			if (player != null) player.NotifyGrappleTargetBroken(this);
		touchingPlayers.Clear();
		durability = Mathf.Max(1, maxDurability);
		damageTimer = 0f;
		broken = false;
		transform.localScale = originalScale;
		if (bodyRenderer != null)
		{
			bodyRenderer.sprite = originalSprite;
			bodyRenderer.enabled = true;
		}
		if (objectCollider != null) objectCollider.enabled = true;
		SetCrackVisible(false);
		if (crackRenderer != null) crackRenderer.sprite = null;
	}

	public static void ResetAll()
	{
		foreach (var breakable in FindObjectsByType<BreakableDamageObject>(FindObjectsSortMode.None))
			breakable.ResetToInitialState();
	}

	public void SetHairStuck(Player player, bool stuck)
	{
		if (player == null) return;
		if (stuck) latchedPlayers.Add(player);
		else latchedPlayers.Remove(player);
	}

	public void TakeJumpDamage(Player player)
	{
		if (!broken && player != null) ApplyDamage(jumpDamage);
	}

	private void ApplyDamage(int amount)
	{
		if (broken || amount <= 0) return;
		durability = Mathf.Max(0, durability - amount);
		if (crackRenderer != null && crackStages != null && crackStages.Length > 0)
		{
			int crackIndex = Mathf.Clamp(maxDurability - durability - 1, 0, crackStages.Length - 1);
			crackRenderer.sprite = crackStages[crackIndex];
			SetCrackVisible(crackRenderer.sprite != null);
		}
		if (durability == 0) StartCoroutine(BreakAndRegrow());
	}

	private IEnumerator BreakAndRegrow()
	{
		broken = true;
		StageEnvironmentController.PlayIceBreak();
		var playersToRelease = new List<Player>(latchedPlayers);
		latchedPlayers.Clear();
		foreach (var player in playersToRelease)
			if (player != null) player.NotifyGrappleTargetBroken(this);
		touchingPlayers.Clear();
		if (objectCollider != null) objectCollider.enabled = false;
		SetCrackVisible(false);
		if (brokenSprite != null && bodyRenderer != null)
		{
			bodyRenderer.sprite = brokenSprite;
			yield return new WaitForSeconds(brokenSpriteDuration);
		}
		if (bodyRenderer != null) bodyRenderer.enabled = false;
		yield return new WaitForSeconds(respawnDelay);

		if (bodyRenderer != null)
		{
			bodyRenderer.enabled = true;
			bodyRenderer.sprite = originalSprite;
		}
		Vector3 smallScale = originalScale * brokenScale;
		transform.localScale = smallScale;
		float elapsed = 0f;
		while (elapsed < regrowDuration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / regrowDuration);
			transform.localScale = Vector3.LerpUnclamped(smallScale, originalScale, t * t * (3f - 2f * t));
			yield return null;
		}
		transform.localScale = originalScale;
		if (objectCollider != null) objectCollider.enabled = true;
		durability = Mathf.Max(1, maxDurability);
		damageTimer = 0f;
		broken = false;
	}

	private void OnCollisionEnter2D(Collision2D collision) => AddTouch(collision.collider);
	private void OnCollisionStay2D(Collision2D collision) => AddTouch(collision.collider);
	private void OnCollisionExit2D(Collision2D collision) => RemoveTouch(collision.collider);
	private void OnTriggerEnter2D(Collider2D other) => AddTouch(other);
	private void OnTriggerStay2D(Collider2D other) => AddTouch(other);
	private void OnTriggerExit2D(Collider2D other) => RemoveTouch(other);

	private void AddTouch(Collider2D collider)
	{
		var player = collider != null ? collider.GetComponentInParent<Player>() : null;
		if (player != null) touchingPlayers.Add(player);
	}

	private void RemoveTouch(Collider2D collider)
	{
		var player = collider != null ? collider.GetComponentInParent<Player>() : null;
		if (player != null) touchingPlayers.Remove(player);
	}

	private void SetCrackVisible(bool visible)
	{
		if (crackRenderer != null) crackRenderer.enabled = visible;
	}
}
