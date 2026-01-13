using UnityEngine;

public class BeggarNPC : MonoBehaviour
{
    public GameObject peasantPrefab;

    [Tooltip("If false, beggars will ignore coins (NPCs won't pick up coins).")]
    public bool acceptCoins = true;

    // Called when a coin overlaps the beggar.
    public void ReceiveCoin(Coin coin)
    {
        if (!acceptCoins) return;
        if (coin == null) return;

        // Consume the coin (so it can't also be picked up)
        if (!coin.TryConsume()) return;

        // Transform into peasant
        Instantiate(peasantPrefab, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!acceptCoins) return;
        // Coin must physically touch beggar
        var coin = other.GetComponent<Coin>();
        ReceiveCoin(coin);
    }
}
