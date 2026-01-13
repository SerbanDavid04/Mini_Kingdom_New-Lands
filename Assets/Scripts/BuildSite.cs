// BuildSite.cs
using UnityEngine;

public class BuildSite : MonoBehaviour
{
    public int cost = 3;
    public float holdTimeToBuild = 1.5f;

    public GameObject builtPrefab; // Wall prefab
    public Transform spawnPoint;
    public Transform camp;

    PlayerWallet wallet;
    bool inside;
    float holdTimer = 0f;

    [Header("Optional bounds override")]
    [SerializeField] Collider2D referenceCollider;
    [SerializeField] SpriteRenderer referenceRenderer;

    void Awake()
    {
        if (referenceCollider == null) referenceCollider = GetComponent<Collider2D>();
        if (referenceCollider == null) referenceCollider = GetComponentInChildren<Collider2D>();
        if (referenceRenderer == null) referenceRenderer = GetComponentInChildren<SpriteRenderer>();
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
        inside = true;
        holdTimer = 0f;
        if (CoinIndicatorSystem.I != null)
        {
            CoinIndicatorSystem.I.ShowFor(
                owner: this,
                target: transform,
                coinCount: cost,
                coinsPaid: 0f,
                referenceCollider: referenceCollider,
                referenceRenderer: referenceRenderer
            );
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

        if (CoinIndicatorSystem.I != null)
        {
            CoinIndicatorSystem.I.ShowFor(
                owner: this,
                target: transform,
                coinCount: cost,
                coinsPaid: GetCoinsPaidProgress(),
                referenceCollider: referenceCollider,
                referenceRenderer: referenceRenderer
            );
        }

        // Hold E to build (only progresses if you can afford it)
        if (Input.GetKey(KeyCode.E))
        {
            if (wallet.Coins < cost)
            {
                holdTimer = 0f;
                return;
            }

            holdTimer += Time.deltaTime;

            if (holdTimer >= holdTimeToBuild)
            {
                // Spend once at completion
                if (wallet.Spend(cost))
                {
                    Build();
                }

                holdTimer = 0f;
            }
        }
        else
        {
            holdTimer = 0f; // released early -> reset
        }
    }

    void Build()
    {
        var wall = Instantiate(builtPrefab, spawnPoint.position, Quaternion.identity);

        // Flip wall outward from camp (left wall faces left, right wall faces right)
        var sr = wall.GetComponent<SpriteRenderer>();
        if (sr != null && camp != null)
        {
            sr.flipX = wall.transform.position.x < camp.position.x;
        }
        var wallComponent = wall.GetComponent<Wall>();
        if (wallComponent != null)
        {
            wallComponent.RegisterBuildSite(this);
        }

        inside = false;
        wallet = null;
        holdTimer = 0f;
        if (CoinIndicatorSystem.I != null)
            CoinIndicatorSystem.I.HideFor(this);

        gameObject.SetActive(false);
    }

    public void Reactivate()
    {
        if (gameObject.activeSelf) return;

        inside = false;
        wallet = null;
        holdTimer = 0f;
        if (CoinIndicatorSystem.I != null)
            CoinIndicatorSystem.I.HideFor(this);

        gameObject.SetActive(true);
    }

    float GetCoinsPaidProgress()
    {
        if (cost <= 0 || holdTimeToBuild <= 0f) return 0f;
        return cost * Mathf.Clamp01(holdTimer / holdTimeToBuild);
    }
}
