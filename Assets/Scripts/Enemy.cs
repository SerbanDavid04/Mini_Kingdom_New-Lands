using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    public float speed = 0.5f;
    public int damage = 1;
    public float attackInterval = 1f;

    [Header("Coin Visual")]
    [Tooltip("Sprite to show in the enemy's hand while it is carrying a coin.")]
    public Sprite coinSprite;
    [Tooltip("Sprite to show when the enemy steals the crown (game over).")]
    public Sprite crownSprite;
    [Tooltip("Optional: where the coin sprite should be attached. If null, uses this transform.")]
    public Transform coinHoldPoint;
    [Tooltip("Local offset from coinHoldPoint for the coin sprite.")]
    public Vector3 coinLocalOffset = new Vector3(0.12f, -0.02f, 0f);
    [Tooltip("If true, mirrors the coinLocalOffset.x when the enemy flips direction.")]
    public bool mirrorCoinOffsetWithFlip = true;

    [Header("Melee spacing")]
    [Tooltip("How close the enemy must be (to wall/player) before it stops and attacks.")]
    public float stopDistance = 0.08f;

    [Header("Return home")]
    [Tooltip("How close in X the enemy must get to the spawn portal before despawning.")]
    public float homeArriveX = 0.15f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    SpriteRenderer coinSr;
    Collider2D col;

    Vector3 coinBaseLocalOffset;

    Transform campTarget;
    Transform home;

    Wall wallInRange;
    PlayerWallet playerInRange;

    Collider2D wallHitCollider;
    Collider2D playerHitCollider;

    float attackTimer;
    bool hasCoin;

    int enemyLayer;

    public void Init(Transform target, Transform home)
    {
        campTarget = target;
        this.home = home;

        hasCoin = false;
        SetHasCoinVisual(false);
        wallInRange = null;
        playerInRange = null;
        wallHitCollider = null;
        playerHitCollider = null;
        attackTimer = 0f;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();

        EnsureCoinVisual();
        SetHasCoinVisual(false);

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Let the AI pass through scenery/other NPCs while still triggering pickups, player, and walls
        if (col != null)
            col.isTrigger = true;

        // Prevent enemy traffic jams (works even if you forget to untick matrix)
        enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer != -1)
            Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);
    }

    void Update()
    {
        if (home == null) return;
        if (!hasCoin && campTarget == null) return;

        // Attack only if close enough
        if (!hasCoin && (wallInRange != null || playerInRange != null))
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                if (wallInRange != null && IsCloseEnoughTo(wallHitCollider))
                {
                    wallInRange.Damage(damage);
                    attackTimer = attackInterval;
                }
                else if (playerInRange != null && IsCloseEnoughTo(playerHitCollider))
                {
                    // steal 1 coin, if none -> lose
                    if (!playerInRange.Spend(1))
                    {
                        GameStateManager.Ensure().GameOverCrownStolen(this);
                        return;
                    }

                    hasCoin = true;
                    SetHasCoinVisual(true);
                    wallInRange = null;
                    playerInRange = null;
                    wallHitCollider = null;
                    playerHitCollider = null;

                    attackTimer = attackInterval;
                }
                else
                {
                    // Not close yet -> retry soon (don’t “waste” the cooldown)
                    attackTimer = 0.05f;
                }
            }
        }

        // Despawn when home reached (X-only so Y mismatch never blocks it)
        if (hasCoin && Mathf.Abs(rb.position.x - home.position.x) <= homeArriveX)
            Destroy(gameObject);

        // Flip sprite based on movement direction
        if (sr != null && Mathf.Abs(rb.velocity.x) > 0.01f)
            sr.flipX = rb.velocity.x < 0f;

        UpdateCoinVisualTransform();
    }

    void FixedUpdate()
    {
        if (home == null) return;
        if (!hasCoin && campTarget == null) return;

        // If carrying a coin, go home
        if (hasCoin)
        {
            MoveTowardX(home.position.x);
            return;
        }

        // If we detected a wall, walk to it until close enough, then stop and attack
        if (wallInRange != null && wallHitCollider != null)
        {
            float targetX = wallHitCollider.ClosestPoint(rb.position).x;
            if (Mathf.Abs(rb.position.x - targetX) <= stopDistance)
                StopX();
            else
                MoveTowardX(targetX);

            return;
        }

        // If we detected the player, walk to them until close enough, then stop and attack
        if (playerInRange != null && playerHitCollider != null)
        {
            float targetX = playerHitCollider.ClosestPoint(rb.position).x;
            if (Mathf.Abs(rb.position.x - targetX) <= stopDistance)
                StopX();
            else
                MoveTowardX(targetX);

            return;
        }

        // Otherwise run to camp
        MoveTowardX(campTarget.position.x);
    }

    void MoveTowardX(float targetX)
    {
        float dir = Mathf.Sign(targetX - rb.position.x);
        rb.velocity = new Vector2(dir * speed, 0f);
    }

    void StopX()
    {
        rb.velocity = new Vector2(0f, 0f);
    }

    bool IsCloseEnoughTo(Collider2D col)
    {
        if (col == null) return false;
        float x = col.ClosestPoint(rb.position).x;
        return Mathf.Abs(rb.position.x - x) <= stopDistance;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // 1) Grab a coin from the ground -> go home
        if (!hasCoin)
        {
            var coin = other.GetComponentInParent<Coin>();
            if (coin != null && coin.TryConsume())
            {
                hasCoin = true;
                SetHasCoinVisual(true);
                wallInRange = null;
                playerInRange = null;
                wallHitCollider = null;
                playerHitCollider = null;
                return;
            }
        }

        // 2) Wall detection (works even if collider is a child of the wall object)
        var w = other.GetComponentInParent<Wall>();
        if (w != null)
        {
            wallInRange = w;
            wallHitCollider = other;
            attackTimer = 0f;
            return;
        }

        // 3) Player detection (works if you touched PickupZone child collider)
        var wallet = other.GetComponentInParent<PlayerWallet>();
        if (wallet != null)
        {
            playerInRange = wallet;
            playerHitCollider = other;
            attackTimer = 0f;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var w = other.GetComponentInParent<Wall>();
        if (w != null && w == wallInRange)
        {
            wallInRange = null;
            wallHitCollider = null;
        }

        var wallet = other.GetComponentInParent<PlayerWallet>();
        if (wallet != null && wallet == playerInRange)
        {
            playerInRange = null;
            playerHitCollider = null;
        }
    }

    void EnsureCoinVisual()
    {
        if (coinSr != null) return;

        // If user didn't specify a hold point, default to self.
        if (coinHoldPoint == null)
            coinHoldPoint = transform;

        // Create a child sprite renderer for the carried coin.
        var go = new GameObject("CoinCarryVisual");
        go.transform.SetParent(coinHoldPoint, worldPositionStays: false);
        coinBaseLocalOffset = coinLocalOffset;
        go.transform.localPosition = coinBaseLocalOffset;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        coinSr = go.AddComponent<SpriteRenderer>();
        coinSr.sprite = coinSprite;

        if (sr != null)
        {
            coinSr.sortingLayerID = sr.sortingLayerID;
            coinSr.sortingOrder = sr.sortingOrder + 1;
        }
    }

    void UpdateCoinVisualTransform()
    {
        if (coinSr == null || sr == null) return;

        // Flip coin sprite with enemy.
        coinSr.flipX = sr.flipX;

        // Mirror offset so coin stays on the correct side/hand.
        if (mirrorCoinOffsetWithFlip)
        {
            Vector3 p = coinBaseLocalOffset;
            p.x = Mathf.Abs(p.x) * (sr.flipX ? -1f : 1f);
            coinSr.transform.localPosition = p;
        }
    }

    void SetHasCoinVisual(bool enabled)
    {
        if (coinSr == null)
            EnsureCoinVisual();

        if (coinSr == null) return;

        // If no sprite assigned, keep it hidden.
        if (coinSprite == null)
        {
            coinSr.enabled = false;
            return;
        }

        coinSr.sprite = coinSprite;
        coinSr.enabled = enabled;
    }

    public void ShowCrownStolen()
    {
        if (coinSr == null)
            EnsureCoinVisual();

        if (coinSr == null) return;
        if (crownSprite == null) return;

        coinSr.sprite = crownSprite;
        coinSr.enabled = true;
    }
}
