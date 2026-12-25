using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Spawns a moving platform copy that follows waypoints once and is destroyed at the end.</summary>
public sealed class OneWayMovingPlatformSpawner : MonoBehaviour
{
	[SerializeField] private WaypointMovingPlatform platformPrefab;
	[SerializeField] private Transform[] waypoints;
	[SerializeField, Min(0.01f)] private float speed = 2f;
	[SerializeField, Min(0f)] private float waitAtWaypoint;
	[FormerlySerializedAs("respawnDelay")]
	[SerializeField, Min(0.1f)] private float spawnInterval = 2f;
	[SerializeField] private bool spawnOnStart = true;
	[SerializeField] private bool repeat = true;
	[Tooltip("開始時に、すでに流れているはずの床を経路上に配置します。")]
	[SerializeField] private bool prefillOnStart;
	private float spawnTimer;

	private void OnValidate()
	{
		if (spawnInterval <= 0f) spawnInterval = 2f;
	}

	private void Start()
	{
		spawnTimer = GetInterval();
		if (prefillOnStart && TryGetRoute(out var route))
		{
			float duration = WaypointMovingPlatform.GetTravelDuration(route, speed, waitAtWaypoint);
			float interval = GetInterval();
			for (int i = 1; i * interval < duration; i++)
				SpawnAtElapsed(route, i * interval);
		}
		if (spawnOnStart) SpawnPlatform();
	}

	private void Update()
	{
		if (!repeat) return;
		spawnTimer -= Time.deltaTime;
		if (spawnTimer > 0f) return;
		SpawnPlatform();
		spawnTimer = GetInterval();
	}

	private float GetInterval() => spawnInterval > 0f ? Mathf.Max(0.1f, spawnInterval) : 2f;

	public void SpawnPlatform()
	{
		if (TryGetRoute(out var route)) SpawnAtElapsed(route, 0f);
	}

	private bool TryGetRoute(out Vector3[] route)
	{
		route = null;
		if (platformPrefab == null || waypoints == null || waypoints.Length < 2) return false;
		route = new Vector3[waypoints.Length];
		for (int i = 0; i < waypoints.Length; i++)
		{
			if (waypoints[i] == null) return false;
			route[i] = waypoints[i].position;
		}
		return true;
	}

	private void SpawnAtElapsed(Vector3[] route, float elapsed)
	{
		var platform = Instantiate(platformPrefab, route[0], platformPrefab.transform.rotation);
		platform.ConfigureWorldRoute(route, false, true, speed, waitAtWaypoint, null, elapsed);
	}
}
