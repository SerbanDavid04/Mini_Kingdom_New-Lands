using UnityEngine;

public class NpcCampRetreatOnNight : MonoBehaviour
{
    [Header("References")]
    public DayNightCycle cycle;
    public Transform camp;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float arriveThreshold = 0.05f;

    [Tooltip("Randomized X offset so multiple NPCs don't stack perfectly.")]
    public float campXOffsetRange = 0.35f;

    [Header("Archer")]
    [Tooltip("If this NPC has an ArcherHunter, disable it during night and re-enable at day.")]
    public bool pauseArcherHuntingAtNight = true;

    [Header("Builder")]
    [Tooltip("If this NPC is a builder, ignore night retreat (builders keep their current jobs).")]
    public bool buildersIgnoreNight = true;

    ArcherHunter archer;
    ArcherNightGuard guard;
    BuilderAgent builder;
    float groundY;
    float homeOffsetX;
    bool returningToCamp;

    void Awake()
    {
        archer = GetComponent<ArcherHunter>();
        if (archer == null)
            archer = GetComponentInChildren<ArcherHunter>();

        guard = GetComponent<ArcherNightGuard>();
        if (guard == null)
            guard = GetComponentInChildren<ArcherNightGuard>();

        builder = GetComponent<BuilderAgent>();
        if (builder == null)
            builder = GetComponentInChildren<BuilderAgent>();

        groundY = transform.position.y;
        homeOffsetX = Random.Range(-campXOffsetRange, campXOffsetRange);

        AutoFindReferences();
    }

    void OnEnable()
    {
        AutoFindReferences();
        Subscribe();
    }

    void Start()
    {
        // Sync immediately if we spawn mid-cycle.
        if (cycle != null && cycle.IsNight)
            OnNightStarted();
        else
            OnDayStarted();
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Update()
    {
        if (!returningToCamp) return;
        if (camp == null) return;

        float targetX = camp.position.x + homeOffsetX;

        Vector3 pos = transform.position;
        pos.x = Mathf.MoveTowards(pos.x, targetX, moveSpeed * Time.deltaTime);
        pos.y = groundY;
        transform.position = pos;

        if (Mathf.Abs(pos.x - targetX) <= arriveThreshold)
            returningToCamp = false;
    }

    void Subscribe()
    {
        if (cycle == null) return;
        cycle.DayStarted -= OnDayStarted;
        cycle.NightStarted -= OnNightStarted;
        cycle.DayStarted += OnDayStarted;
        cycle.NightStarted += OnNightStarted;
    }

    void Unsubscribe()
    {
        if (cycle == null) return;
        cycle.DayStarted -= OnDayStarted;
        cycle.NightStarted -= OnNightStarted;
    }

    void OnNightStarted()
    {
        if (guard != null) return;

        // Builders should keep working at night (boat upgrades, repairs, etc.).
        if (buildersIgnoreNight && builder != null) return;

        returningToCamp = true;

        if (pauseArcherHuntingAtNight && archer != null)
            archer.enabled = false;

    }

    void OnDayStarted()
    {
        if (guard != null) return;

        // Builders ignore the retreat logic entirely.
        if (buildersIgnoreNight && builder != null) return;

        returningToCamp = false;

        if (archer != null)
            archer.enabled = true;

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
