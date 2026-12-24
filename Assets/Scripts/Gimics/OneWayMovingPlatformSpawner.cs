using System.Collections;
using UnityEngine;

/// <summary>Spawns a moving platform copy that follows waypoints once and is destroyed at the end.</summary>
public sealed class OneWayMovingPlatformSpawner : MonoBehaviour
{
	[SerializeField] private WaypointMovingPlatform platformPrefab;
	[SerializeField] private Transform[] waypoints;
	[SerializeField, Min(0.01f)] private float speed = 2f;
	[SerializeField, Min(0f)] private float waitAtWaypoint;
	[SerializeField, Min(0f)] private float respawnDelay;
	[SerializeField] private bool spawnOnStart = true;
	private bool waitingToSpawn;

	private void Start()
	{
		if (spawnOnStart) SpawnPlatform();
	}

	public void SpawnPlatform()
	{
		if (platformPrefab == null || waypoints == null || waypoints.Length < 2 || waitingToSpawn) return;
		Vector3[] route = new Vector3[waypoints.Length];
		for (int i = 0; i < waypoints.Length; i++)
		{
			if (waypoints[i] == null) return;
			route[i] = waypoints[i].position;
		}
		var instance = Instantiate(platformPrefab, route[0], platformPrefab.transform.rotation);
		instance.ConfigureWorldRoute(route, false, true, speed, waitAtWaypoint, OnPlatformFinished);
	}

	private void OnPlatformFinished()
	{
		if (respawnDelay > 0f && !waitingToSpawn) StartCoroutine(RespawnAfterDelay());
	}

	private IEnumerator RespawnAfterDelay()
	{
		waitingToSpawn = true;
		yield return new WaitForSeconds(respawnDelay);
		waitingToSpawn = false;
		SpawnPlatform();
	}
}
