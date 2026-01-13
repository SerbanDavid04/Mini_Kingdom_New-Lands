using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class ArcherNightGuard : MonoBehaviour
{
    public enum GuardSide { Left, Right }

    [Header("References")]
    public DayNightCycle cycle;
    public Transform camp;

    [Header("Guard Assignment")]
    public GuardSide side;
    public bool autoAssignSide = true;

    [Header("Walls")]
    public float campGuardOffset = 0.35f;
    public float wallInsideOffset = 0.4f;
    public float wallRescanInterval = 0.75f;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float arriveThreshold = 0.05f;

    [Header("Combat")]
    public float detectionRadius = 4f;
    public float shootRange = 1f;
    public float recheckInterval = 0.25f;

    [Header("Ranged")]
    public ArrowProjectile arrowPrefab;
    public Transform shootPoint;
    public float arrowSpeed = 6f;
    public float shootCooldown = 0.6f;

    [Header("Facing")]
    public SpriteRenderer sprite;

    ArcherHunter hunter;
    Animator anim;

    float groundY;
    float nextCheck;
    bool nightActive;

    float jitterX;
    Enemy target;

    float nextShoot;
    Collider2D myCollider;

    static int leftAssigned;
    static int rightAssigned;
    bool counted;

    Wall[] cachedWalls;
    float nextWallScan;

    void Reset()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    void Awake()
    {
        if (sprite == null)
            sprite = GetComponent<SpriteRenderer>();

        anim = GetComponent<Animator>();

        hunter = GetComponent<ArcherHunter>() ?? GetComponentInChildren<ArcherHunter>();

        groundY = transform.position.y;
        jitterX = Random.Range(-0.15f, 0.15f);

        if (shootPoint == null)
            shootPoint = transform;

        myCollider = GetComponent<Collider2D>();

        AutoFindReferences();
    }

    void OnEnable()
    {
        AutoFindReferences();
        Subscribe();
    }

    void Start()
    {
        if (autoAssignSide)
            AssignBalancedSide();

        if (cycle != null && cycle.IsNight)
            OnNightStarted();
        else
            OnDayStarted();
    }

    void OnDisable()
    {
        Unsubscribe();
        Uncount();
    }

    void OnNightStarted()
    {
        nightActive = true;
        if (hunter != null) hunter.enabled = false;
        target = null;
        nextCheck = 0f;

        if (autoAssignSide)
            AssignBalancedSide();
    }

    void OnDayStarted()
    {
        nightActive = false;
        target = null;
        if (hunter != null) hunter.enabled = true;
        anim.SetFloat("Speed", 0f);
        Uncount();
    }

    void Update()
    {
        if (!nightActive)
            return;

        if (Time.time >= nextCheck)
        {
            nextCheck = Time.time + recheckInterval;
            AcquireTarget();
        }

        Vector3 pos = transform.position;
        float guardX = GetGuardX();

        float newX = Mathf.MoveTowards(pos.x, guardX, moveSpeed * Time.deltaTime);
        bool isMoving = Mathf.Abs(newX - pos.x) > 0.0005f;

        pos.x = newX;
        pos.y = groundY;
        transform.position = pos;

        anim.SetFloat("Speed", isMoving ? 1f : 0f);

        if (target != null)
        {
            Vector3 dir = target.transform.position - transform.position;
            Face(dir);

            if (dir.magnitude <= shootRange)
                TryShoot(dir);
        }
        else
        {
            Face(new Vector3(guardX - transform.position.x, 0f, 0f));
        }
    }

    void TryShoot(Vector3 dir)
    {
        if (Time.time < nextShoot || arrowPrefab == null || target == null) return;

        nextShoot = Time.time + shootCooldown;

        Vector3 spawnPos = shootPoint != null ? shootPoint.position : transform.position;
        var arrow = Instantiate(arrowPrefab, spawnPos, Quaternion.identity);
        arrow.Launch(new Vector2(dir.x, dir.y), arrowSpeed, myCollider, shootRange);
    }

    void Face(Vector3 dir)
    {
        if (sprite != null && Mathf.Abs(dir.x) > 0.01f)
            sprite.flipX = dir.x < 0f;
    }

    void AcquireTarget()
    {
        target = null;
        float best = float.PositiveInfinity;
        float r2 = detectionRadius * detectionRadius;

        foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            if (e == null) continue;
            float d2 = (e.transform.position - transform.position).sqrMagnitude;
            if (d2 > r2) continue;
            if (d2 < best)
            {
                best = d2;
                target = e;
            }
        }
    }

    // ---------- unchanged helper methods ----------
    void Subscribe()
    {
        if (cycle == null) return;
        cycle.DayStarted += OnDayStarted;
        cycle.NightStarted += OnNightStarted;
    }

    void Unsubscribe()
    {
        if (cycle == null) return;
        cycle.DayStarted -= OnDayStarted;
        cycle.NightStarted -= OnNightStarted;
    }

    float GetGuardX()
    {
        float campX = camp != null ? camp.position.x : transform.position.x;
        float guardX = campX + (side == GuardSide.Left ? -campGuardOffset : campGuardOffset);

        Wall wall = GetPreferredWall(campX);
        if (wall != null)
        {
            float dirToCamp = side == GuardSide.Left ? 1f : -1f;
            guardX = wall.transform.position.x + dirToCamp * Mathf.Abs(wallInsideOffset);
        }

        return guardX + jitterX;
    }

    Wall GetPreferredWall(float campX)
    {
        if (cachedWalls == null || Time.time >= nextWallScan)
            RefreshWallCache();

        if (cachedWalls == null || cachedWalls.Length == 0)
            return null;

        Wall best = null;
        float bestDist = 0f;

        foreach (var wall in cachedWalls)
        {
            if (wall == null) continue;
            float x = wall.transform.position.x;
            if (side == GuardSide.Left && x >= campX) continue;
            if (side == GuardSide.Right && x <= campX) continue;

            float dist = Mathf.Abs(x - campX);
            if (best == null || dist > bestDist)
            {
                bestDist = dist;
                best = wall;
            }
        }

        return best;
    }

    void RefreshWallCache()
    {
        cachedWalls = FindObjectsByType<Wall>(FindObjectsSortMode.None);
        nextWallScan = Time.time + Mathf.Max(0.1f, wallRescanInterval);
    }

    void AssignBalancedSide()
    {
        if (counted) return;

        if (leftAssigned <= rightAssigned)
        {
            side = GuardSide.Left;
            leftAssigned++;
        }
        else
        {
            side = GuardSide.Right;
            rightAssigned++;
        }

        counted = true;
    }

    void Uncount()
    {
        if (!counted) return;
        if (side == GuardSide.Left) leftAssigned--;
        else rightAssigned--;
        counted = false;
    }

    void AutoFindReferences()
    {
        if (cycle == null)
            cycle = FindFirstObjectByType<DayNightCycle>();

        if (camp == null)
        {
            var spawner = FindFirstObjectByType<NPCSpawner>();
            if (spawner != null && spawner.camp != null)
                camp = spawner.camp;
        }

        if (camp == null)
        {
            var campGo = GameObject.FindWithTag("Camp");
            if (campGo != null)
                camp = campGo.transform;
        }

        if (camp == null)
        {
            var campGo = GameObject.Find("Camp");
            if (campGo != null)
                camp = campGo.transform;
        }
    }
}
