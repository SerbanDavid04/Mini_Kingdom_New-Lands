using UnityEngine;

public class Coin : MonoBehaviour
{
    public int value = 1;

    [Tooltip("Prevents instantly re-picking up the coin the moment you drop it.")]
    public float pickupDelay = 0.20f;

    float spawnTime;
    bool consumed;

    void Awake()
    {
        spawnTime = Time.time;
    }

    void OnTriggerEnter2D(Collider2D other) => HandleHit(other, isCollision: false);
    void OnCollisionEnter2D(Collision2D collision) => HandleHit(collision.collider, isCollision: true);

    void HandleHit(Collider2D other, bool isCollision)
    {
        if (consumed) return;

        // Beggars can consume coins immediately (ignore pickup delay so tossed coins work).
        var beggar = other.GetComponentInParent<BeggarNPC>();
        if (beggar != null)
        {
            beggar.ReceiveCoin(this);
            return;
        }

        // For players/others, respect the small delay to avoid instant re-pickup.
        if (Time.time - spawnTime < pickupDelay) return;

        // PickupZone is a child collider; wallet is on the Player parent.
        var wallet = other.GetComponentInParent<PlayerWallet>();
        if (wallet == null) return;

        wallet.Add(value);
        consumed = true;
        Destroy(gameObject);
    }

    // Utility for later (build sites / NPCs can "take" the coin)
    public bool TryConsume()
    {
        if (consumed) return false;
        consumed = true;
        Destroy(gameObject);
        return true;
    }
}


// using UnityEngine;

// public class Coin : MonoBehaviour
// {
    
//     public int value = 1;

//     [Tooltip("Prevents instantly re-picking up the coin the moment you drop it.")]
//     public float pickupDelay = 0.20f;

//     float spawnTime;
//     bool consumed;

//     void Awake()
//     {
//         spawnTime = Time.time;
//     }

//     void OnTriggerEnter2D(Collider2D other) => HandleHit(other, isCollision: false);
//     void OnCollisionEnter2D(Collision2D collision) => HandleHit(collision.collider, isCollision: true);

//     void HandleHit(Collider2D other, bool isCollision)
//     {
//         Debug.Log($"Coin hit by: {other.name} | layer={LayerMask.LayerToName(other.gameObject.layer)} | parent={other.transform.root.name}");

//         if (consumed) return;

//         // Beggars can consume coins immediately (ignore pickup delay so tossed coins work).
//         var beggar = other.GetComponentInParent<BeggarNPC>();
//         if (beggar != null)
//         {
//             beggar.ReceiveCoin(this);
//             return;
//         }

//         // Workers (peasants/builders/archers) collect coins to return to the player.
//         var carrier = other.GetComponentInParent<NpcCoinCarrier>();
//         if (carrier != null)
//         {
//             if (carrier.TryCollect(this))
//                 return;
//         }

//         // For players/others, respect the small delay to avoid instant re-pickup.
//         if (Time.time - spawnTime < pickupDelay) return;

//         // PickupZone is a child collider; wallet is on the Player parent.
//         var wallet = other.GetComponentInParent<PlayerWallet>();
//         if (wallet == null) return;

//         wallet.Add(value);
//         consumed = true;
//         Destroy(gameObject);
//     }

//     // Utility for later (build sites / NPCs can "take" the coin)
//     public bool TryConsume()
//     {
//         if (consumed) return false;
//         consumed = true;
//         Destroy(gameObject);
//         return true;
//     }

// }
