using UnityEngine;
using System.Collections;

public class EnemySpawner : MonoBehaviour
{
    [Header("References")]
    public Enemy enemyPrefab;
    public Transform target;             // Camp / center target
    public Transform[] spawnPoints;      // Drag SpawnLeft, SpawnRight here

    [Header("Wave")]
    public int enemiesPerNight = 4;
    [Tooltip("Seconds between each enemy spawn. Will be clamped to at least 1 second.")]
    public float spawnInterval = 0.15f;

    [Header("Spawn Offset")]
    [Tooltip("Raises spawned enemies so they don't appear sunk into the ground.")]
    public float spawnYOffset = 0.15f;

    Coroutine waveRoutine;

    public void SpawnNightWave()
    {
        if (enemyPrefab == null || target == null || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("EnemySpawner: Missing enemyPrefab/target/spawnPoints.");
            return;
        }

        if (waveRoutine != null)
            StopCoroutine(waveRoutine);

        waveRoutine = StartCoroutine(SpawnNightWaveRoutine());
    }

    IEnumerator SpawnNightWaveRoutine()
    {
        float interval = Mathf.Max(1f, spawnInterval);

        for (int i = 0; i < enemiesPerNight; i++)
        {
            // Deterministic: cycle through spawn points in array order (e.g., Left, Right, Left, Right...)
            Transform sp = spawnPoints[i % spawnPoints.Length];
            Vector3 pos = sp.position;

            // small y offset so they don't appear sunk into the ground
            pos.y += spawnYOffset;

            // small x offset so they don't stack perfectly on spawn
            pos.x += Random.Range(-0.05f, 0.05f);

            Enemy e = Instantiate(enemyPrefab, pos, Quaternion.identity);

            // IMPORTANT: home = the spawn point the enemy came from
            e.Init(target, sp);

            if (i < enemiesPerNight - 1)
                yield return new WaitForSeconds(interval);
        }

        waveRoutine = null;
    }
}
