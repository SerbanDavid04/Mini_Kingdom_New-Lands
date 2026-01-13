using System.Collections;
using UnityEngine;

/// <summary>
/// Creates a darkness overlay that is visible outside a circular SpriteMask around the player.
/// Works in built-in 2D (no URP required).
/// </summary>
public class MoonlightRadiusController : MonoBehaviour
{
    [Header("References")]
    public DayNightCycle cycle;
    public Transform player;
    public Camera targetCamera;

    [Header("Moonlight")]
    [Tooltip("Radius (world units) of the visible area around the player at night.")]
    public float radius = 2.5f;

    [Tooltip("0 = no darkness, 1 = fully black.")]
    [Range(0f, 1f)]
    public float nightDarknessAlpha = 0.70f;

    [Tooltip("Additional darkness applied INSIDE the moonlight radius (0 = fully clear inside, 1 = fully black inside).")]
    [Range(0f, 1f)]
    public float insideRadiusAlpha = 0.10f;

    [Tooltip("Seconds to fade in/out.")]
    public float fadeDuration = 0.6f;

    [Header("Rendering")]
    [Tooltip("Sorting order for the darkness overlay (should be above world sprites).")]
    public int overlaySortingOrder = 999;

    [Tooltip("How large (world units) the overlay should be. Bigger than your camera view.")]
    public float overlayWorldSize = 50f;

    SpriteRenderer overlay;
    SpriteRenderer insideOverlay;
    SpriteMask mask;
    Coroutine fadeRoutine;

    void Awake()
    {
        if (cycle == null)
            cycle = FindFirstObjectByType<DayNightCycle>();

        if (player == null)
        {
            var wallet = FindFirstObjectByType<PlayerWallet>();
            if (wallet != null) player = wallet.transform;
        }

        if (targetCamera == null)
            targetCamera = Camera.main;

        EnsureObjects();
    }

    void OnEnable()
    {
        if (cycle != null)
        {
            cycle.DayStarted += OnDay;
            cycle.NightStarted += OnNight;
        }

        // Snap to current state.
        if (cycle != null && cycle.IsNight)
            SetAlphaImmediate(nightDarknessAlpha, enable: true);
        else
            SetAlphaImmediate(0f, enable: false);
    }

    void OnDisable()
    {
        if (cycle != null)
        {
            cycle.DayStarted -= OnDay;
            cycle.NightStarted -= OnNight;
        }
    }

    void LateUpdate()
    {
        if (player == null || overlay == null || insideOverlay == null || mask == null) return;

        // Follow player.
        Vector3 p = player.position;
        p.z = 0f;
        mask.transform.position = p;

        // Keep overlay centered on camera (so it covers the whole view).
        Vector3 c = targetCamera != null ? targetCamera.transform.position : p;
        c.z = 0f;
        overlay.transform.position = c;
        insideOverlay.transform.position = c;

        // Apply radius.
        float diameter = Mathf.Max(0.01f, radius * 2f);
        mask.transform.localScale = new Vector3(diameter, diameter, 1f);

        // Ensure overlay stays large.
        overlay.transform.localScale = new Vector3(overlayWorldSize, overlayWorldSize, 1f);
        insideOverlay.transform.localScale = new Vector3(overlayWorldSize, overlayWorldSize, 1f);
    }

    void OnNight() => FadeTo(nightDarknessAlpha, insideRadiusAlpha, enable: true);

    void OnDay() => FadeTo(0f, 0f, enable: false);

    void FadeTo(float outsideTargetAlpha, float insideTargetAlpha, bool enable)
    {
        if (overlay == null || insideOverlay == null) return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeRoutine(outsideTargetAlpha, insideTargetAlpha, enable));
    }

    IEnumerator FadeRoutine(float outsideTargetAlpha, float insideTargetAlpha, bool enable)
    {
        overlay.gameObject.SetActive(true);
        insideOverlay.gameObject.SetActive(true);

        float startAlpha = overlay.color.a;
        float startInsideAlpha = insideOverlay.color.a;
        float t = 0f;
        float dur = Mathf.Max(0.01f, fadeDuration);

        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float a = Mathf.Lerp(startAlpha, outsideTargetAlpha, k);
            float ai = Mathf.Lerp(startInsideAlpha, insideTargetAlpha, k);
            SetOverlayAlpha(a);
            SetInsideOverlayAlpha(ai);
            yield return null;
        }

        SetOverlayAlpha(outsideTargetAlpha);
        SetInsideOverlayAlpha(insideTargetAlpha);

        if (!enable)
        {
            overlay.gameObject.SetActive(false);
            insideOverlay.gameObject.SetActive(false);
        }

        fadeRoutine = null;
    }

    void SetAlphaImmediate(float a, bool enable)
    {
        if (overlay == null || insideOverlay == null) return;

        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = null;

        overlay.gameObject.SetActive(enable);
        insideOverlay.gameObject.SetActive(enable);
        SetOverlayAlpha(a);
        SetInsideOverlayAlpha(enable ? insideRadiusAlpha : 0f);
    }

    void SetOverlayAlpha(float a)
    {
        if (overlay == null) return;
        var c = overlay.color;
        c.a = Mathf.Clamp01(a);
        overlay.color = c;
    }

    void SetInsideOverlayAlpha(float a)
    {
        if (insideOverlay == null) return;
        var c = insideOverlay.color;
        c.a = Mathf.Clamp01(a);
        insideOverlay.color = c;
    }

    void EnsureObjects()
    {
        // Overlay
        if (overlay == null)
        {
            var go = new GameObject("MoonlightDarknessOverlay");
            go.transform.SetParent(transform, worldPositionStays: true);
            overlay = go.AddComponent<SpriteRenderer>();
            overlay.sprite = CreateSolidSprite(Color.black);
            overlay.color = new Color(0f, 0f, 0f, 0f);
            overlay.sortingOrder = overlaySortingOrder;
            overlay.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            go.SetActive(false);
        }

        // Inside overlay (applies darkness inside the radius)
        if (insideOverlay == null)
        {
            var go = new GameObject("MoonlightInsideOverlay");
            go.transform.SetParent(transform, worldPositionStays: true);
            insideOverlay = go.AddComponent<SpriteRenderer>();
            insideOverlay.sprite = CreateSolidSprite(Color.black);
            insideOverlay.color = new Color(0f, 0f, 0f, 0f);
            insideOverlay.sortingOrder = overlaySortingOrder + 1;
            insideOverlay.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            go.SetActive(false);
        }

        // Mask
        if (mask == null)
        {
            var m = new GameObject("MoonlightMask");
            m.transform.SetParent(transform, worldPositionStays: true);
            mask = m.AddComponent<SpriteMask>();
            mask.sprite = CreateCircleMaskSprite(256);
        }
    }

    static Sprite CreateSolidSprite(Color color)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;

        // 1 pixel per unit so we can scale in world units directly.
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    static Sprite CreateCircleMaskSprite(int size)
    {
        size = Mathf.Clamp(size, 32, 1024);

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float r = (size - 1) * 0.5f;
        Vector2 center = new Vector2(r, r);

        // Simple soft edge for nicer look.
        float feather = Mathf.Max(1f, size * 0.04f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float a = 0f;

                if (d <= r)
                {
                    // 1 inside, fade out near edge
                    float edge = Mathf.InverseLerp(r, r - feather, d);
                    a = Mathf.Clamp01(edge);
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();

        // Pixels per unit = size, so sprite is ~1 world unit wide.
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
