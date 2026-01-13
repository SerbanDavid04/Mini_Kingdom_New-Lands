using System.Collections.Generic;
using UnityEngine;

public class CoinIndicatorSystem : MonoBehaviour
{
    public static CoinIndicatorSystem I { get; private set; }

    [Header("Sprites")]
    [SerializeField] Sprite coinIndicatorSprite; // "empty" indicator coin
    [SerializeField] Sprite paidCoinSprite;      // optional

    [Header("Layout")]
    [SerializeField, Min(0.01f)] float horizontalSpacing = 0.25f;
    [SerializeField, Min(0.01f)] float rowSpacing = 0.25f;
    [SerializeField, Min(0f)] float verticalMargin = 0.15f;
    [SerializeField] float horizontalOffset = 0f;

    [Header("Rows")]
    [SerializeField, Min(1)] int maxCoinsPerRow = 5;

    [Header("Timing")]
    [Tooltip("Reveal coins one-by-one. Each additional coin appears after this many seconds.")]
    [SerializeField, Min(0.01f)] float secondsPerCoin = 0.5f;

    [Header("Visuals")]
    [SerializeField] Color emptyColor = new(1f, 1f, 1f, 0.6f);
    [SerializeField] Color filledColor = Color.white;
    [SerializeField] int sortingOrderOffset = 10;

    [Header("Limits")]
    [SerializeField, Min(1)] int maxCoinsPerIndicator = 12;

    class IndicatorInstance
    {
        public Transform target;
        public Collider2D overrideCollider;
        public SpriteRenderer overrideRenderer;

        public GameObject rootGO;
        public Transform root;
        public readonly List<SpriteRenderer> coins = new();

        public int coinCount;
        public float coinsPaid; // target paid amount (can be fractional)
        public bool active;

        public float displayedPaid; // what we currently render (animates toward coinsPaid)
        public float nextPaidStepTime;
    }

    readonly Dictionary<object, IndicatorInstance> instances = new();

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
    }

    void LateUpdate()
    {
        foreach (var kv in instances)
        {
            var inst = kv.Value;
            if (!inst.active || inst.target == null) continue;

            UpdatePaidAnimation(inst);
            ApplyFill(inst);
            UpdateAnchor(inst);
        }
    }

    public void ShowFor(
        object owner,
        Transform target,
        int coinCount,
        float coinsPaid = 0f,
        Collider2D referenceCollider = null,
        SpriteRenderer referenceRenderer = null)
    {
        if (coinIndicatorSprite == null || owner == null || target == null || coinCount <= 0)
            return;

        coinCount = Mathf.Clamp(coinCount, 1, maxCoinsPerIndicator);

        if (!instances.TryGetValue(owner, out var inst) || inst == null)
        {
            inst = CreateInstance();
            instances[owner] = inst;
        }

        bool wasActive = inst.active;
        int oldCount = inst.coinCount;

        inst.target = target;
        inst.overrideCollider = referenceCollider;
        inst.overrideRenderer = referenceRenderer;

        inst.coinCount = coinCount;
        inst.coinsPaid = Mathf.Clamp(coinsPaid, 0f, coinCount);
        inst.active = true;

        if (!wasActive || oldCount != coinCount || inst.coinsPaid < inst.displayedPaid)
        {
            inst.displayedPaid = Mathf.Floor(inst.coinsPaid);
            inst.nextPaidStepTime = Time.time + secondsPerCoin;
        }

        EnsureCoins(inst, coinCount);
        LayoutCoins(inst, coinCount);
        ApplyFill(inst);

        inst.rootGO.SetActive(true);
        UpdateAnchor(inst);
    }

    public void HideFor(object owner)
    {
        if (owner == null) return;
        if (!instances.TryGetValue(owner, out var inst) || inst == null) return;

        inst.active = false;
        if (inst.rootGO != null) inst.rootGO.SetActive(false);
    }

    IndicatorInstance CreateInstance()
    {
        var inst = new IndicatorInstance();

        inst.rootGO = new GameObject("CoinIndicator");
        inst.root = inst.rootGO.transform;
        inst.root.SetParent(transform, true); // under the system, NOT under the payable object
        inst.rootGO.SetActive(false);

        return inst;
    }

    void EnsureCoins(IndicatorInstance inst, int targetCount)
    {
        GetSortingReference(inst, out int sortingLayerID, out int baseOrder);

        while (inst.coins.Count < targetCount)
        {
            var go = new GameObject($"Coin_{inst.coins.Count}");
            go.transform.SetParent(inst.root, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = coinIndicatorSprite;
            sr.color = emptyColor;
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = baseOrder + sortingOrderOffset;
            sr.enabled = true;

            inst.coins.Add(sr);
        }

        for (int i = 0; i < inst.coins.Count; i++)
            inst.coins[i].enabled = i < targetCount;
    }

    void LayoutCoins(IndicatorInstance inst, int count)
    {
        int perRow = Mathf.Max(1, maxCoinsPerRow);
        int rows = Mathf.CeilToInt(count / (float)perRow);

        for (int i = 0; i < count; i++)
        {
            int row = i / perRow;
            int col = i % perRow;

            int rowCount = Mathf.Min(perRow, count - row * perRow);
            float rowWidth = (rowCount - 1) * horizontalSpacing;

            float x = (rowCount == 1) ? 0f : (-rowWidth * 0.5f + col * horizontalSpacing);
            float y = -row * rowSpacing;

            inst.coins[i].transform.localPosition = new Vector3(x, y, 0f);
        }
    }

    void UpdatePaidAnimation(IndicatorInstance inst)
    {
        int targetFull = Mathf.Clamp(Mathf.FloorToInt(inst.coinsPaid + 0.0001f), 0, inst.coinCount);
        int displayedFull = Mathf.Clamp(Mathf.FloorToInt(inst.displayedPaid + 0.0001f), 0, inst.coinCount);

        if (displayedFull > targetFull)
        {
            inst.displayedPaid = targetFull;
            inst.nextPaidStepTime = Time.time + secondsPerCoin;
            return;
        }

        if (displayedFull == targetFull)
            return;

        if (secondsPerCoin <= 0f || Time.time >= inst.nextPaidStepTime)
        {
            displayedFull = Mathf.Min(displayedFull + 1, targetFull);
            inst.displayedPaid = displayedFull;
            inst.nextPaidStepTime = Time.time + secondsPerCoin;
        }
    }

    void ApplyFill(IndicatorInstance inst)
    {
        int fullCoins = Mathf.FloorToInt(inst.coinsPaid);
        float partial = inst.coinsPaid - fullCoins;

        for (int i = 0; i < inst.coinCount; i++)
        {
            var sr = inst.coins[i];

            if (i < fullCoins)
            {
                sr.sprite = paidCoinSprite != null ? paidCoinSprite : coinIndicatorSprite;
                sr.color = filledColor;
            }
            else if (i == fullCoins && partial > 0f)
            {
                sr.sprite = coinIndicatorSprite;
                sr.color = Color.Lerp(emptyColor, filledColor, partial);
            }
            else
            {
                sr.sprite = coinIndicatorSprite;
                sr.color = emptyColor;
            }
        }
    }

    void UpdateAnchor(IndicatorInstance inst)
    {
        if (!TryGetTargetBounds(inst, out var b))
        {
            inst.root.position = inst.target.position + new Vector3(horizontalOffset, verticalMargin, 0f);
            return;
        }

        float topY = b.max.y + verticalMargin;
        inst.root.position = new Vector3(b.center.x + horizontalOffset, topY, inst.root.position.z);
    }

    bool TryGetTargetBounds(IndicatorInstance inst, out Bounds b)
    {
        b = default;

        if (inst.target == null)
            return false;

        // 1) Explicit override renderer
        if (inst.overrideRenderer != null)
        {
            b = inst.overrideRenderer.bounds;
            return true;
        }

        // 2) Any sprite renderer in target hierarchy
        bool has = false;
        var renderers = inst.target.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        if (has) return true;

        // 3) Explicit override collider
        if (inst.overrideCollider != null)
        {
            b = inst.overrideCollider.bounds;
            return true;
        }

        // 4) Any collider in target hierarchy
        var cols = inst.target.GetComponentsInChildren<Collider2D>(true);
        foreach (var c in cols)
        {
            if (c == null) continue;
            if (!has) { b = c.bounds; has = true; }
            else b.Encapsulate(c.bounds);
        }

        return has;
    }

    void GetSortingReference(IndicatorInstance inst, out int sortingLayerID, out int baseOrder)
    {
        sortingLayerID = 0;
        baseOrder = 0;

        // Prefer a renderer on the target so indicators draw above it
        if (inst.target == null) return;

        var renderers = inst.target.GetComponentsInChildren<SpriteRenderer>(true);
        bool found = false;

        foreach (var r in renderers)
        {
            if (r == null) continue;

            if (!found)
            {
                sortingLayerID = r.sortingLayerID;
                baseOrder = r.sortingOrder;
                found = true;
            }
            else
            {
                if (r.sortingLayerID == sortingLayerID && r.sortingOrder > baseOrder)
                    baseOrder = r.sortingOrder;
            }
        }
    }
}
