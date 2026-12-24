using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Moves a placed platform through local waypoints, carrying players standing on it.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public sealed class WaypointMovingPlatform : MonoBehaviour
{
	[SerializeField] private Transform[] waypoints;
	[SerializeField, Min(0.01f)] private float speed = 2f;
	[SerializeField, Min(0f)] private float waitAtWaypoint;
	[SerializeField] private bool loop = true;
	[SerializeField] private bool destroyAtEnd;

	private Rigidbody2D body;
	private Vector3[] route;
	private int targetIndex = 1;
	private float waitTimer;
	private Vector2 previousPosition;
	private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();
	private Action completed;
	private bool configured;

	private void Awake()
	{
		body = GetComponent<Rigidbody2D>();
		body.bodyType = RigidbodyType2D.Kinematic;
		body.interpolation = RigidbodyInterpolation2D.Interpolate;
		previousPosition = body.position;
	}

	private void Start()
	{
		if (!configured) BuildRouteFromTransforms();
	}

	/// <summary>Overrides route settings, used by a spawner before the first Update.</summary>
	public void ConfigureWorldRoute(Vector3[] worldPoints, bool shouldLoop, bool shouldDestroyAtEnd, float moveSpeed, float waypointWait, Action onComplete = null)
	{
		if (worldPoints == null || worldPoints.Length < 2) return;
		route = worldPoints;
		loop = shouldLoop;
		destroyAtEnd = shouldDestroyAtEnd;
		speed = Mathf.Max(0.01f, moveSpeed);
		waitAtWaypoint = Mathf.Max(0f, waypointWait);
		completed = onComplete;
		body.position = route[0];
		previousPosition = body.position;
		targetIndex = 1;
		configured = true;
	}

	private void BuildRouteFromTransforms()
	{
		if (waypoints == null || waypoints.Length < 2) return;
		route = new Vector3[waypoints.Length];
		for (int i = 0; i < waypoints.Length; i++)
			route[i] = waypoints[i] != null ? waypoints[i].position : transform.position;
		body.position = route[0];
		previousPosition = body.position;
		targetIndex = 1;
	}

	private void FixedUpdate()
	{
		if (route == null || route.Length < 2) return;
		if (waitTimer > 0f) { waitTimer -= Time.fixedDeltaTime; return; }
		Vector2 destination = route[targetIndex];
		Vector2 next = Vector2.MoveTowards(body.position, destination, speed * Time.fixedDeltaTime);
		body.MovePosition(next);
		Vector2 delta = next - previousPosition;
		foreach (var rider in riders)
			if (rider != null) rider.MovePosition(rider.position + delta);
		previousPosition = next;
		if (Vector2.Distance(next, destination) > 0.001f) return;
		waitTimer = waitAtWaypoint;
		targetIndex++;
		if (targetIndex < route.Length) return;
		if (loop) targetIndex = 0;
		else if (destroyAtEnd)
		{
			completed?.Invoke();
			Destroy(gameObject);
		}
		else targetIndex = route.Length - 1;
	}

	private void OnCollisionEnter2D(Collision2D collision) => UpdateRider(collision, true);
	private void OnCollisionStay2D(Collision2D collision) => UpdateRider(collision, true);
	private void OnCollisionExit2D(Collision2D collision) => UpdateRider(collision, false);

	private void UpdateRider(Collision2D collision, bool add)
	{
		var player = collision.collider.GetComponentInParent<Player>();
		if (player == null) return;
		var playerBody = player.GetComponent<Rigidbody2D>();
		if (playerBody == null) return;
		if (add)
		{
			foreach (var contact in collision.contacts)
				if (contact.normal.y < -0.35f) { riders.Add(playerBody); return; }
			riders.Remove(playerBody);
		}
		else riders.Remove(playerBody);
	}
}
