using UnityEngine;

public class ToolShop : MonoBehaviour
{
    [Header("Collision")]
    [Tooltip("Convert any attached colliders into triggers so the player can walk in front.")]
    public bool makeCollidersTriggers = true;

    [Header("Tool")]
    public ToolType toolType;
    public ToolPickup toolPrefab;
    public Transform spawnPoint;
    [Tooltip("Horizontal spacing between spawned tools.")]
    public float spawnSpacing = 0.07f;
    [Tooltip("Spawn to the right (1) or left (-1) of the spawn point.")]
    public int spawnDirection = 1;

    [Header("Purchase")]
    [Tooltip("Seconds the player must hold E to buy.")]
    public float holdTimeToBuy = 1.25f;
    [Tooltip("Override cost; if 0 uses default (Hammer=3, Bow=2).")]
    public int costOverride = 0;
    [Tooltip("Maximum number of this tool the shop can sell.")]
    public int maxPurchases = 4;

    PlayerWallet wallet;
    bool inside;
    float holdTimer;
    readonly System.Collections.Generic.List<ToolPickup> spawned = new();
    int Cost => costOverride > 0 ? costOverride : (toolType == ToolType.Hammer ? 3 : 2);

    [Header("Optional bounds override")]
    [SerializeField] Collider2D referenceCollider;
    [SerializeField] SpriteRenderer referenceRenderer;

    void Awake()
    {
        if (referenceCollider == null) referenceCollider = GetComponent<Collider2D>();
        if (referenceCollider == null) referenceCollider = GetComponentInChildren<Collider2D>();
        if (referenceRenderer == null) referenceRenderer = GetComponentInChildren<SpriteRenderer>();

        if (!makeCollidersTriggers) return;

        // Shops should be passthrough; keep their triggers for interaction only.
        foreach (var col in GetComponentsInChildren<Collider2D>())
        {
            if (col == null) continue;
            col.isTrigger = true;
        }
    }

    void OnDisable()
    {
        if (CoinIndicatorSystem.I != null)
            CoinIndicatorSystem.I.HideFor(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        wallet = other.GetComponent<PlayerWallet>();
        inside = wallet != null;
        holdTimer = 0f;
        if (inside)
        {
            if (CoinIndicatorSystem.I != null)
            {
                CoinIndicatorSystem.I.ShowFor(
                    owner: this,
                    target: transform,
                    coinCount: Cost,
                    coinsPaid: 0f,
                    referenceCollider: referenceCollider,
                    referenceRenderer: referenceRenderer
                );
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        inside = false;
        wallet = null;
        holdTimer = 0f;
        if (CoinIndicatorSystem.I != null)
            CoinIndicatorSystem.I.HideFor(this);
    }

    void Update()
    {
        if (!inside || wallet == null)
        {
            holdTimer = 0f;
            if (CoinIndicatorSystem.I != null)
                CoinIndicatorSystem.I.HideFor(this);
            return;
        }

        CleanSpawned();
        int activeTools = spawned.Count;
        if (activeTools >= maxPurchases)
        {
            holdTimer = 0f;
            if (CoinIndicatorSystem.I != null)
                CoinIndicatorSystem.I.HideFor(this);
            return;
        }

        if (CoinIndicatorSystem.I != null)
        {
            CoinIndicatorSystem.I.ShowFor(
                owner: this,
                target: transform,
                coinCount: Cost,
                coinsPaid: GetCoinsPaidProgress(),
                referenceCollider: referenceCollider,
                referenceRenderer: referenceRenderer
            );
        }

        bool canAfford = wallet.Coins >= Cost;

        if (Input.GetKey(KeyCode.E) && canAfford)
        {
            holdTimer += Time.deltaTime;

            if (holdTimer >= holdTimeToBuy)
            {
                // spend once per completed hold
                if (wallet.Spend(Cost))
                {
                    SpawnTool(activeTools);
                }

                holdTimer = 0f;
            }
        }
        else
        {
            holdTimer = 0f; // released early or cannot afford
        }
    }

    void SpawnTool(int index)
    {
        if (toolPrefab == null || spawnPoint == null) return;

        float dir = Mathf.Sign(spawnDirection == 0 ? 1 : spawnDirection);
        float start = -(maxPurchases - 1) * 0.5f * spawnSpacing; // center the row
        float localX = start + index * spawnSpacing;
        Vector3 offset = Vector3.right * (localX * dir);

        var tool = Instantiate(toolPrefab, spawnPoint.position + offset, Quaternion.identity);
        spawned.Add(tool);

        // Immediately assign closest peasant (feels like Kingdom)
        PeasantAgent.AssignClosestToTool(tool);
    }

    void CleanSpawned()
    {
        // Remove destroyed or picked-up tools from the active list.
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            var t = spawned[i];
            if (t == null || t.IsPickedUp)
                spawned.RemoveAt(i);
        }
    }

    float GetCoinsPaidProgress()
    {
        if (Cost <= 0 || holdTimeToBuy <= 0f) return 0f;
        return Cost * Mathf.Clamp01(holdTimer / holdTimeToBuy);
    }
}
