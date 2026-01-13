using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class NpcCoinCarrier : MonoBehaviour
{
    [Header("Enable")]
    [Tooltip("If false, NPCs will not pick up or drop coins.")]
    public bool allowCoinCarry = false;

    [Header("Collection")]
    public int maxCoins = 10;
    public float pickupDelay = 0.10f; // prevents instantly picking a just-dropped coin

    [Header("Delivery")]
    public float dropHoldTime = 1.5f;
    public float playerDetectRadius = 0.75f;

    [Header("References")]
    public PlayerWallet player; // optional, will auto-find

    [Header("Coin drop")]
    public Coin coinPrefab;          // drag your Coin prefab here
    public float dropSpacing = 0.12f; // small spread so coins don't perfectly overlap
    public float dropYOffset = 0.10f; // drop slightly below NPC feet

    int carried;
    float playerTimer;
    float nextAllowedPickupTime;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void Awake()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    // Auto-collect coins when they touch the NPC (simple)
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!allowCoinCarry) return;
        var coin = other.GetComponent<Coin>();
        if (coin == null) return;

        // optional delay so NPC doesn't instantly pick up freshly dropped coins
        if (Time.time < nextAllowedPickupTime) return;

        if (TryCollect(coin))
        {
            nextAllowedPickupTime = Time.time + pickupDelay;
            // Debug.Log($"{name}: picked coin. carried={carried}");
        }
    }

    public bool TryCollect(Coin coin)
    {
        if (!allowCoinCarry) return false;
        if (coin == null) return false;
        if (carried >= maxCoins) return false;
        if (!coin.TryConsume()) return false;

        carried++;
        return true;
    }

    void Update()
    {
        if (!allowCoinCarry) return;
        if (carried == 0)
        {
            playerTimer = 0f;
            return;
        }

        // Auto-find player if not assigned
        if (player == null)
            player = FindFirstObjectByType<PlayerWallet>(); // Unity 2022+

        if (player == null)
        {
            playerTimer = 0f;
            if (Time.frameCount % 60 == 0)
                Debug.LogWarning($"{name}: No PlayerWallet found in scene.");
            return;
        }

        float dist = Vector2.Distance(transform.position, player.transform.position);

        if (dist <= playerDetectRadius)
        {
            playerTimer += Time.deltaTime;

            if (playerTimer >= dropHoldTime)
            {
                DropCoinsOnGround();
                carried = 0;
                playerTimer = 0f;
            }
        }
        else
        {
            playerTimer = 0f;
        }
    }

    void DropCoinsOnGround()
    {
        if (coinPrefab == null)
        {
            Debug.LogWarning($"{name}: coinPrefab not assigned on NpcCoinCarrier.", this);
            return;
        }

        Vector3 basePos = transform.position;

        for (int i = 0; i < carried; i++)
        {
            // Spread coins slightly so they don't look like perfect stacks
            float offsetX = (i - (carried - 1) * 0.5f) * dropSpacing;

            Vector3 spawnPos = new Vector3(
                basePos.x + offsetX,
                basePos.y - dropYOffset,
                0f
            );

            Coin coin = Instantiate(coinPrefab, spawnPos, Quaternion.identity);

            // Ensure coins are not thrown
            var rb = coin.GetComponent<Rigidbody2D>();
            if (rb != null)
                rb.velocity = Vector2.zero;
        }
    }
}
