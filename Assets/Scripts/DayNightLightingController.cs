using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DayNightLightingController : MonoBehaviour
{
    [Header("References")]
    public DayNightCycle cycle;

    [Tooltip("Optional: a fullscreen UI Image (e.g., black) used as a darkness overlay.")]
    public Image overlayImage;

    [Tooltip("Optional: a CanvasGroup controlling the overlay alpha (recommended if your overlay has children).")]
    public CanvasGroup overlayCanvasGroup;

    [Tooltip("Optional: a fullscreen SpriteRenderer overlay (black sprite) used as a darkness overlay.")]
    public SpriteRenderer overlaySprite;

    [Header("Darkness")]
    [Range(0f, 1f)]
    public float dayAlpha = 0f;

    [Range(0f, 1f)]
    public float nightAlpha = 0.55f;

    [Tooltip("Seconds to fade between day/night.")]
    public float fadeDuration = 1.0f;

    Coroutine fadeRoutine;

    void Awake()
    {
        if (cycle == null)
            cycle = FindFirstObjectByType<DayNightCycle>();
    }

    void OnEnable()
    {
        if (cycle != null)
        {
            cycle.DayStarted += OnDay;
            cycle.NightStarted += OnNight;
        }

        // Snap to current state on enable.
        if (cycle != null)
            SetAlphaImmediate(cycle.IsNight ? nightAlpha : dayAlpha);
    }

    void OnDisable()
    {
        if (cycle != null)
        {
            cycle.DayStarted -= OnDay;
            cycle.NightStarted -= OnNight;
        }
    }

    void OnDay() => FadeTo(dayAlpha);
    void OnNight() => FadeTo(nightAlpha);

    void FadeTo(float targetAlpha)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);

        fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha));
    }

    IEnumerator FadeRoutine(float target)
    {
        float start = GetCurrentAlpha();
        float t = 0f;
        float dur = Mathf.Max(0.01f, fadeDuration);

        while (t < dur)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(start, target, Mathf.Clamp01(t / dur));
            ApplyAlpha(a);
            yield return null;
        }

        ApplyAlpha(target);
        fadeRoutine = null;
    }

    void SetAlphaImmediate(float a)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = null;
        ApplyAlpha(a);
    }

    float GetCurrentAlpha()
    {
        if (overlayCanvasGroup != null)
            return overlayCanvasGroup.alpha;

        if (overlayImage != null)
            return overlayImage.color.a;

        if (overlaySprite != null)
            return overlaySprite.color.a;

        return 0f;
    }

    void ApplyAlpha(float a)
    {
        a = Mathf.Clamp01(a);

        if (overlayCanvasGroup != null)
            overlayCanvasGroup.alpha = a;

        if (overlayImage != null)
        {
            var c = overlayImage.color;
            c.a = a;
            overlayImage.color = c;
        }

        if (overlaySprite != null)
        {
            var c = overlaySprite.color;
            c.a = a;
            overlaySprite.color = c;
        }
    }
}
