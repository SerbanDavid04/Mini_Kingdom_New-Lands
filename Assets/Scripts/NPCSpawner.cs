using UnityEngine;

public class NPCSpawner : MonoBehaviour
{
    public DayNightCycle cycle;
    public Transform camp;

    public GameObject beggarPrefab;

    [Header("Spawn tuning")]
    public int beggarsPerDay = 1;
    public float spawnRadius = 2.5f;
    public float minDistanceFromCamp = 1.0f;

    [Header("Ground snap")]
    public LayerMask groundMask;          // set this to Ground-only (avoid shop colliders)
    public float rayStartHeight = 10f;
    public float rayDistance = 50f;
    public float groundClearance = 0.0f;  // small value like 0.02 if needed

    void OnEnable()
    {
        if (cycle != null) cycle.DayStarted += SpawnBeggars;
    }

    void OnDisable()
    {
        if (cycle != null) cycle.DayStarted -= SpawnBeggars;
    }

    void SpawnBeggars()
    {
        if (camp == null || beggarPrefab == null) return;

        for (int i = 0; i < beggarsPerDay; i++)
        {
            float xOffset;
            do
            {
                xOffset = Random.Range(-spawnRadius, spawnRadius);
            }
            while (Mathf.Abs(xOffset) < minDistanceFromCamp);

            float x = camp.position.x + xOffset;

            // Raycast down to find ground surface Y.
            // Ignore triggers so shop triggers don't get treated as ground.
            int mask = groundMask.value == 0 ? Physics2D.AllLayers : groundMask.value;

            float rayY = camp.position.y + rayStartHeight;
            var filter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true,
                layerMask = mask
            };

            RaycastHit2D[] hits = new RaycastHit2D[1];
            Physics2D.Raycast(new Vector2(x, rayY), Vector2.down, filter, hits, rayDistance);

            float groundY = hits[0].collider != null ? hits[0].point.y : camp.position.y;

            // Spawn slightly above and then snap bottom to ground
            var npc = Instantiate(beggarPrefab, new Vector3(x, groundY + 2f, 0f), Quaternion.identity);
            SnapBottomToY(npc, groundY + groundClearance);
        }
    }

    void SnapBottomToY(GameObject go, float y)
    {
        var col = go.GetComponentInChildren<Collider2D>();
        if (col == null)
        {
            var p = go.transform.position;
            p.y = y;
            go.transform.position = p;
            return;
        }

        float delta = y - col.bounds.min.y;
        go.transform.position += Vector3.up * delta;
    }
}
