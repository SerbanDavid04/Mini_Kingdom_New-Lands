using UnityEngine;

public class RabbitSpawner : MonoBehaviour
{
    public Rabbit rabbitPrefab;
    [Tooltip("Bushes where rabbits can spawn around.")]
    public Transform[] bushes;

    [Header("Spawn limits")]
    public int maxPerBush = 3;
    public float spawnRadius = 0.8f;
    public float checkInterval = 5f;

    [Header("Start population")]
    public int initialPerBush = 1;

    float nextCheck;

    void Start()
    {
        // Initial population
        if (rabbitPrefab != null && bushes != null)
        {
            foreach (var b in bushes)
            {
                if (b == null) continue;
                for (int i = 0; i < initialPerBush; i++)
                    TrySpawnAtBush(b);
            }
        }
        nextCheck = Time.time + checkInterval;
    }

    void Update()
    {
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + checkInterval;

        if (rabbitPrefab == null || bushes == null) return;

        foreach (var b in bushes)
        {
            if (b == null) continue;

            int nearby = CountNear(b.position, spawnRadius * 1.5f);
            if (nearby >= maxPerBush) continue;

            TrySpawnAtBush(b);
        }
    }

    int CountNear(Vector3 center, float radius)
    {
        float r2 = radius * radius;
        int count = 0;
        foreach (var r in Rabbit.All)
        {
            if (r == null) continue;
            if ((r.transform.position - center).sqrMagnitude <= r2)
                count++;
        }
        return count;
    }

    void TrySpawnAtBush(Transform bush)
    {
        int nearby = CountNear(bush.position, spawnRadius * 1.5f);
        if (nearby >= maxPerBush) return;

        float xOffset = Random.Range(-spawnRadius, spawnRadius);

        float groundY = bush.position.y; // simplest assumption (same ground line)

        Vector3 pos = new Vector3(
            bush.position.x + xOffset,
            groundY,
            0f
        );

        Instantiate(rabbitPrefab, pos, Quaternion.identity);
    }

}
