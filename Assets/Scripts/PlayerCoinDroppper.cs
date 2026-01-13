using UnityEngine;

public class PlayerCoinDropper : MonoBehaviour
{
    public Coin coinPrefab;
    public Transform dropPoint;
    public KeyCode dropKey = KeyCode.Q;

    [Header("Toss feel")]
    public float tossX = 1.5f;
    public float tossY = 2.0f;

    PlayerWallet wallet;
    SpriteRenderer sr;

    void Awake()
    {
        wallet = GetComponent<PlayerWallet>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (Input.GetKeyDown(dropKey))
            DropOne();
    }

    void DropOne()
    {
        if (wallet == null || coinPrefab == null) return;
        if (!wallet.Spend(1)) return;

        // Drop under player (slightly below feet)
        Vector3 spawnPos = transform.position - Vector3.down * 0.05f + Vector3.left * (sr != null && sr.flipX ? -0.1f : 0.1f);

        Coin coin = Instantiate(coinPrefab, spawnPos, Quaternion.identity);

        // Ensure no toss
        var rb = coin.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.velocity = Vector2.zero;
    }

}
