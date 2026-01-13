using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages progressive upgrades for the boat by spending coins per stage.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BoatUpgrade : MonoBehaviour
{
    [Serializable]
    struct BoatStage
    {
        public string displayName;
        [Min(0)]
        public int cost;
        [Tooltip("Prefab that represents this stage of the boat.")]
        public GameObject visualPrefab;
        [Tooltip("Local offset applied when spawning the prefab.")]
        public Vector3 localOffset;
    }

    [Header("Stages")]
    [SerializeField]
    BoatStage[] stages = Array.Empty<BoatStage>();

    [Header("Interaction")]
    [SerializeField, Min(0.1f)]
    float holdTimeToUpgrade = 1.5f;
    [SerializeField]
    KeyCode upgradeKey = KeyCode.E;
    [SerializeField]
    Transform stageRoot;
    [SerializeField]
    bool makeCollidersTriggers = true;
    [SerializeField]
    bool mirrorPrefabs = true;

    [Header("Rendering")]
    [Tooltip("If enabled, forces the boat visuals to render in front by setting a high sorting order.")]
    [SerializeField]
    bool forceBoatInFront = true;
    [Tooltip("The minimum sorting order the boat visuals should use. Higher draws in front.")]
    [SerializeField]
    int boatFrontOrderInLayer = 50;
    [Tooltip("Optional sorting layer name for the boat visuals (leave empty to keep existing layer).")]
    [SerializeField]
    string boatFrontSortingLayer = "";

    [Header("Builder Work")]
    [Tooltip("How long builders must work at the boat before the upgrade completes.")]
    [SerializeField, Min(0.1f)]
    float builderWorkTime = 3f;
    [Tooltip("How close a builder must be (X distance) to count as working.")]
    [SerializeField, Min(0.01f)]
    float builderWorkRadius = 0.35f;
    [Tooltip("How many builders to send. If 0, sends all builders.")]
    [SerializeField, Min(0)]
    int buildersToSend = 1;
    [Tooltip("Horizontal spacing between builders while they work.")]
    [SerializeField, Min(0.01f)]
    float builderLineSpacing = 0.35f;
    [Tooltip("Optional: where builders should stand while building. If null, uses stageRoot.")]
    [SerializeField]
    Transform buildPoint;
    [Tooltip("If builders don't arrive, continue anyway after this many seconds.")]
    [SerializeField, Min(0.1f)]
    float maxWaitForBuilders = 8f;

    [Header("Win")]
    [Tooltip("Where the king should appear when the boat is complete and the player enters it.")]
    [SerializeField]
    Transform winSeatPoint;

    PlayerWallet wallet;
    bool inside;
    float holdTimer;
    int currentStageIndex = -1;
    GameObject activeVisual;

    bool upgradeInProgress;
    Coroutine upgradeRoutine;

    bool winTriggered;

    [Header("Optional bounds override")]
    [SerializeField] Collider2D referenceCollider;
    [SerializeField] SpriteRenderer referenceRenderer;

    public bool IsComplete => currentStageIndex >= stages.Length - 1;
    public int NextStageCost => IsComplete || stages.Length == 0 ? 0 : stages[currentStageIndex + 1].cost;

    void Awake()
    {
        if (makeCollidersTriggers)
        {
            foreach (var col in GetComponentsInChildren<Collider2D>())
            {
                if (col == null) continue;
                col.isTrigger = true;
            }
        }

        if (stageRoot == null)
        {
            stageRoot = transform;
        }

        if (referenceCollider == null) referenceCollider = GetComponent<Collider2D>();
        if (referenceCollider == null) referenceCollider = GetComponentInChildren<Collider2D>();
        if (referenceRenderer == null) referenceRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void OnDisable() => UpdateCoinIndicator(false);

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Win condition: enter the boat after it's complete.
        if (!winTriggered && IsComplete)
        {
            winTriggered = true;
            Transform seat = winSeatPoint != null ? winSeatPoint : stageRoot;
            GameStateManager.Ensure().WinCrownSafe(other.transform, seat);
            return;
        }

        wallet = other.GetComponent<PlayerWallet>();
        inside = wallet != null;
        holdTimer = 0f;
        UpdateCoinIndicator(inside && !IsComplete && stages.Length > 0);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        inside = false;
        wallet = null;
        holdTimer = 0f;
        UpdateCoinIndicator(false);
    }

    void Update()
    {
        bool canUpgrade = inside && wallet != null && stages.Length > 0 && !IsComplete && !upgradeInProgress;

        if (!canUpgrade)
        {
            holdTimer = 0f;
            UpdateCoinIndicator(false);
            return;
        }

        UpdateCoinIndicator(true);

        if (Input.GetKey(upgradeKey) && wallet.Coins >= NextStageCost)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= holdTimeToUpgrade)
            {
                var nextStage = stages[Mathf.Min(currentStageIndex + 1, stages.Length - 1)];
                if (wallet.Spend(nextStage.cost))
                {
                    BeginBuilderUpgrade();
                }

                holdTimer = 0f;
            }
        }
        else
        {
            holdTimer = 0f;
        }
    }

    void AdvanceStage()
    {
        currentStageIndex = Mathf.Min(currentStageIndex + 1, stages.Length - 1);
        ApplyVisual();
        UpdateCoinIndicator(inside && wallet != null && !IsComplete);
    }

    void BeginBuilderUpgrade()
    {
        if (upgradeInProgress) return;

        upgradeInProgress = true;
        UpdateCoinIndicator(false);

        if (upgradeRoutine != null)
            StopCoroutine(upgradeRoutine);

        upgradeRoutine = StartCoroutine(BuilderUpgradeRoutine());
    }

    IEnumerator BuilderUpgradeRoutine()
    {
        int targetStageIndex = Mathf.Min(currentStageIndex + 1, stages.Length - 1);
        Transform point = buildPoint != null ? buildPoint : stageRoot;

        // Select builders to send (closest-first).
        List<BuilderAgent> selected = SelectBuilders(point);
        // Give each builder its own spot so they don't stack.
        int n = selected.Count;
        float start = -(n - 1) * 0.5f * builderLineSpacing;
        for (int i = 0; i < n; i++)
        {
            var b = selected[i];
            if (b == null) continue;
            float offsetX = start + i * builderLineSpacing;
            b.GoTo(point, offsetX);
        }

        // Wait for at least 1 builder (or required count) to arrive, but don't hang forever.
        float waitTimer = 0f;
        int required = buildersToSend <= 0 ? 1 : Mathf.Max(1, buildersToSend);

        while (waitTimer < maxWaitForBuilders)
        {
            int arrived = CountArrived(selected, point, markAsBuilding: false);
            if (arrived >= Mathf.Min(required, selected.Count == 0 ? required : selected.Count))
                break;

            waitTimer += Time.deltaTime;
            yield return null;
        }

        // Build timer: counts only while at least one builder is at the boat.
        float buildTimer = 0f;
        while (buildTimer < builderWorkTime)
        {
            if (CountArrived(selected, point, markAsBuilding: true) > 0)
                buildTimer += Time.deltaTime;

            yield return null;
        }

        // Complete upgrade.
        currentStageIndex = targetStageIndex;
        ApplyVisual();

        // Builders are free again.
        foreach (var b in selected)
        {
            if (b == null) continue;
            b.Stop();
        }

        upgradeInProgress = false;
        upgradeRoutine = null;
        UpdateCoinIndicator(inside && wallet != null && !IsComplete);
    }

    List<BuilderAgent> SelectBuilders(Transform point)
    {
        var result = new List<BuilderAgent>();
        if (point == null) return result;

        // Copy all existing builders.
        var candidates = new List<BuilderAgent>();
        foreach (var b in BuilderAgent.All)
        {
            if (b == null) continue;
            candidates.Add(b);
        }

        // Sort by distance to boat.
        candidates.Sort((a, b) =>
        {
            float da = Mathf.Abs(a.transform.position.x - point.position.x);
            float db = Mathf.Abs(b.transform.position.x - point.position.x);
            return da.CompareTo(db);
        });

        int count = buildersToSend <= 0 ? candidates.Count : Mathf.Min(buildersToSend, candidates.Count);
        for (int i = 0; i < count; i++)
            result.Add(candidates[i]);

        return result;
    }

    int CountArrived(List<BuilderAgent> builders, Transform point, bool markAsBuilding)
    {
        if (builders == null || point == null) return 0;
        int n = 0;
        for (int i = 0; i < builders.Count; i++)
        {
            var b = builders[i];
            if (b == null) continue;
            bool at = b.IsAt(point, builderWorkRadius);
            if (markAsBuilding)
                b.SetBuilding(at);
            else
                b.SetBuilding(false);

            if (at)
                n++;
        }
        return n;
    }

    void ApplyVisual()
    {
        if (activeVisual != null)
        {
            Destroy(activeVisual);
            activeVisual = null;
        }

        if (currentStageIndex < 0 || currentStageIndex >= stages.Length)
        {
            return;
        }

        var stage = stages[currentStageIndex];
        if (stage.visualPrefab == null)
        {
            return;
        }

        activeVisual = Instantiate(stage.visualPrefab, stageRoot.position, Quaternion.identity, stageRoot);
        var t = activeVisual.transform;
        t.localPosition = stage.localOffset;
        t.localRotation = Quaternion.identity;

        if (mirrorPrefabs)
        {
            Vector3 s = t.localScale;
            s.x = -Mathf.Abs(s.x); // mirror on X without touching prefab asset
            t.localScale = s;
        }

        if (forceBoatInFront)
        {
            ApplyFrontSorting(activeVisual);
        }
    }

    void ApplyFrontSorting(GameObject root)
    {
        if (root == null) return;

        var renderers = root.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
        if (renderers == null || renderers.Length == 0) return;

        int minOrder = int.MaxValue;
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;
            if (r.sortingOrder < minOrder) minOrder = r.sortingOrder;
        }

        if (minOrder == int.MaxValue) return;

        int offset = boatFrontOrderInLayer - minOrder;
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;
            if (!string.IsNullOrEmpty(boatFrontSortingLayer))
                r.sortingLayerName = boatFrontSortingLayer;
            r.sortingOrder += offset;
        }
    }

    void UpdateCoinIndicator(bool canShow)
    {
        if (CoinIndicatorSystem.I == null) return;

        if (canShow && NextStageCost > 0)
        {
            CoinIndicatorSystem.I.ShowFor(
                owner: this,
                target: stageRoot,
                coinCount: NextStageCost,
                coinsPaid: GetCoinsPaidProgress(),
                referenceCollider: referenceCollider,
                referenceRenderer: referenceRenderer
            );
        }
        else
        {
            CoinIndicatorSystem.I.HideFor(this);
        }
    }

    float GetCoinsPaidProgress()
    {
        int nextCost = NextStageCost;
        if (nextCost <= 0 || holdTimeToUpgrade <= 0f) return 0f;
        return nextCost * Mathf.Clamp01(holdTimer / holdTimeToUpgrade);
    }
}
