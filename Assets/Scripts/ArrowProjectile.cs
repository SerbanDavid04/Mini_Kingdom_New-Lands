using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ArrowProjectile : MonoBehaviour
{
    [Header("Lifetime")]
    public float lifetime = 3f;

    [Header("Range")]
    [Tooltip("If > 0, arrow destroys itself after traveling this distance.")]
    public float maxTravelDistance = 0f;

    Rigidbody2D rb;
    Collider2D ownerCollider;

    Vector3 launchPos;
    bool launched;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // Prefer trigger so it works with existing trigger-based enemies.
        var col = GetComponent<Collider2D>();
        if (col != null)
            col.isTrigger = true;
    }

    void OnEnable()
    {
        if (lifetime > 0f)
            Destroy(gameObject, lifetime);
    }

    public void Launch(Vector2 direction, float speed, Collider2D owner, float maxDistance = 0f)
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        ownerCollider = owner;

        // Range limit for this shot.
        maxTravelDistance = maxDistance;
        launchPos = transform.position;
        launched = true;

        // Ignore immediate collision with shooter.
        var myCol = GetComponent<Collider2D>();
        if (myCol != null && ownerCollider != null)
            Physics2D.IgnoreCollision(myCol, ownerCollider, true);

        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        rb.velocity = direction * speed;

        // Point arrow in flight direction (optional)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void Update()
    {
        if (!launched) return;
        if (maxTravelDistance <= 0f) return;

        if ((transform.position - launchPos).sqrMagnitude >= maxTravelDistance * maxTravelDistance)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        if (ownerCollider != null && other == ownerCollider) return;

        // Let arrows pass through walls (archers shoot from inside the camp).
        var wall = other.GetComponentInParent<Wall>();
        if (wall != null)
            return;

        // Kill rabbit
        var rabbit = other.GetComponentInParent<Rabbit>();
        if (rabbit != null)
        {
            rabbit.Kill();
            Destroy(gameObject);
            return;
        }

        // Kill enemy
        var enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            Destroy(enemy.gameObject);
            Destroy(gameObject);
            return;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        // Just in case collider isn't trigger.
        if (collision == null) return;
        var other = collision.collider;
        if (other == null) return;
        OnTriggerEnter2D(other);
    }
}
