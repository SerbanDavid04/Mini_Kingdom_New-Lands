using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PayableCostIndicator : MonoBehaviour
{
    public int cost = 3;

    [Header("Optional bounds override")]
    public Collider2D referenceCollider;
    public SpriteRenderer referenceRenderer;

    PlayerWallet wallet;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void Awake()
    {
        if (referenceCollider == null) referenceCollider = GetComponent<Collider2D>();
        if (referenceRenderer == null) referenceRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        wallet = other.GetComponentInParent<PlayerWallet>();
        if (wallet == null) return;

        CoinIndicatorSystem.I.ShowFor(
            owner: this,
            target: transform,
            coinCount: cost,
            coinsPaid: 0f,
            referenceCollider: referenceCollider,
            referenceRenderer: referenceRenderer
        );
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var w = other.GetComponentInParent<PlayerWallet>();
        if (w == null || w != wallet) return;

        wallet = null;
        CoinIndicatorSystem.I.HideFor(this);
    }

    void OnDisable()
    {
        if (CoinIndicatorSystem.I != null)
            CoinIndicatorSystem.I.HideFor(this);
    }
}
