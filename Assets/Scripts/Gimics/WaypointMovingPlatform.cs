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
	private readonly Dictionary<Rigidbody2D, Player> riders = new Dictionary<Rigidbody2D, Player>();
	private readonly HashSet<Rigidbody2D> releasedRiders = new HashSet<Rigidbody2D>();
	private readonly List<Rigidbody2D> ridersToRelease = new List<Rigidbody2D>();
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
	public void ConfigureWorldRoute(Vector3[] worldPoints, bool shouldLoop, bool shouldDestroyAtEnd, float moveSpeed, float waypointWait, Action onComplete = null, float elapsed = 0f)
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
		if (!loop && elapsed > 0f) SetInitialElapsed(elapsed);
	}

	public static float GetTravelDuration(Vector3[] points, float moveSpeed, float waypointWait)
	{
		if (points == null || points.Length < 2) return 0f;
		float duration = 0f;
		for (int i = 1; i < points.Length; i++)
		{
			duration += Vector2.Distance(points[i - 1], points[i]) / Mathf.Max(0.01f, moveSpeed);
			if (i < points.Length - 1) duration += Mathf.Max(0f, waypointWait);
		}
		return duration;
	}

	private void SetInitialElapsed(float elapsed)
	{
		for (int i = 1; i < route.Length; i++)
		{
			Vector2 start = route[i - 1];
			Vector2 end = route[i];
			float travel = Vector2.Distance(start, end) / speed;
			if (elapsed < travel)
			{
				body.position = Vector2.Lerp(start, end, elapsed / travel);
				targetIndex = i;
				previousPosition = body.position;
				return;
			}
			elapsed -= travel;
			if (i < route.Length - 1 && elapsed < waitAtWaypoint)
			{
				body.position = end;
				targetIndex = i + 1;
				waitTimer = waitAtWaypoint - elapsed;
				previousPosition = body.position;
				return;
			}
			if (i < route.Length - 1) elapsed -= waitAtWaypoint;
		}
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
		float platformVerticalSpeed = delta.y / Time.fixedDeltaTime;
		ridersToRelease.Clear();
		foreach (var pair in riders)
		{
			var rider = pair.Key;
			if (rider == null || rider.linearVelocity.y > platformVerticalSpeed + 0.1f)
			{
				ridersToRelease.Add(rider);
				continue;
			}
			rider.MovePosition(rider.position + delta);
		}
		foreach (var rider in ridersToRelease) ReleaseRider(rider, true);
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
			if (releasedRiders.Contains(playerBody)) return;
			foreach (var contact in collision.contacts)
				if (contact.normal.y < -0.35f)
				{
					if (!riders.ContainsKey(playerBody))
					{
						riders.Add(playerBody, player);
						player.Jumped += OnRiderJumped;
					}
					return;
				}
			ReleaseRider(playerBody, false);
		}
		else
		{
			ReleaseRider(playerBody, false);
			releasedRiders.Remove(playerBody);
		}
	}

	private void OnRiderJumped(Player player)
	{
		if (player != null) ReleaseRider(player.GetComponent<Rigidbody2D>(), true);
	}

	private void ReleaseRider(Rigidbody2D bodyToRelease, bool untilExit)
	{
		if (ReferenceEquals(bodyToRelease, null)) return;
		if (riders.TryGetValue(bodyToRelease, out var player))
		{
			if (player != null) player.Jumped -= OnRiderJumped;
			riders.Remove(bodyToRelease);
		}
		if (untilExit) releasedRiders.Add(bodyToRelease);
	}

	private void OnDisable()
	{
		foreach (var player in riders.Values)
			if (player != null) player.Jumped -= OnRiderJumped;
		riders.Clear();
		releasedRiders.Clear();
	}
}
