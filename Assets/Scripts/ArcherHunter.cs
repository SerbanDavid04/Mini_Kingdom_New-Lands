using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class ArcherHunter : MonoBehaviour
{
    [Header("Detection")]
    public float detectionRadius = 4f;
    public float attackRange = 0.5f;
    public float recheckInterval = 0.5f;

    [Header("Movement")]
    public bool moveToRabbits = true;
    public float moveSpeed = 2f;

    [Header("Ranged")]
    public ArrowProjectile arrowPrefab;
    public Transform shootPoint;
    public float arrowSpeed = 6f;
    public float shootCooldown = 0.6f;

    [Header("Facing")]
    public SpriteRenderer sprite;

    Rabbit target;
    float nextCheck;
    float nextShoot;
    Collider2D myCollider;

    Animator anim;

    void Reset()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    void Awake()
    {
        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();

        anim = GetComponent<Animator>();

        if (shootPoint == null)
            shootPoint = transform;

        myCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        if (target == null || !Rabbit.All.Contains(target))
            target = null;

        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + recheckInterval;
            AcquireTarget();
        }

        if (target == null)
        {
            anim.SetFloat("Speed", 0f);
            return;
        }

        Vector3 pos = transform.position;
        Vector3 tpos = target.transform.position;
        Vector3 dir = tpos - pos;

        if (sprite != null && Mathf.Abs(dir.x) > 0.01f)
            sprite.flipX = dir.x < 0f;

        float dist = dir.magnitude;

        bool isMoving = false;

        if (moveToRabbits && dist > attackRange)
        {
            Vector3 step = dir.normalized * moveSpeed * Time.deltaTime;
            if (step.magnitude > dist) step = dir;
            transform.position = pos + step;
            isMoving = step.magnitude > 0.0005f;
        }

        anim.SetFloat("Speed", isMoving ? 1f : 0f);

        if (dist <= attackRange)
            TryShoot(dir);
    }

    void TryShoot(Vector3 dir)
    {
        if (Time.time < nextShoot) return;
        if (arrowPrefab == null) return;

        nextShoot = Time.time + shootCooldown;

        Vector3 spawnPos = shootPoint != null ? shootPoint.position : transform.position;
        var arrow = Instantiate(arrowPrefab, spawnPos, Quaternion.identity);

        Vector2 d = new Vector2(dir.x, dir.y);
        float maxDist = Mathf.Max(0.25f, attackRange + 0.25f);
        arrow.Launch(d, arrowSpeed, myCollider, maxDist);
    }

    void AcquireTarget()
    {
        float best = float.PositiveInfinity;
        Rabbit bestRabbit = null;
        float r2 = detectionRadius * detectionRadius;

        foreach (var r in Rabbit.All)
        {
            if (r == null) continue;
            float d2 = (r.transform.position - transform.position).sqrMagnitude;
            if (d2 > r2) continue;
            if (d2 < best)
            {
                best = d2;
                bestRabbit = r;
            }
        }

        target = bestRabbit;
    }
}
