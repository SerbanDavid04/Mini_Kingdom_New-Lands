using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager I { get; private set; }

    [Header("UI")]
    public TMP_Text messageText;

    [Header("Crown")]
    [Tooltip("Optional: assign the king's crown transform to hide it on game over.")]
    public Transform playerCrown;

    [Tooltip("If true, sets Time.timeScale=0 on win/lose.")]
    public bool pauseOnEnd = true;

    public bool HasEnded { get; private set; }

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        EnsureUI();
        AutoFindPlayerCrown();

        if (messageText != null)
            messageText.gameObject.SetActive(false);
    }

    public static GameStateManager Ensure()
    {
        if (I != null) return I;

        var go = new GameObject("GameStateManager");
        return go.AddComponent<GameStateManager>();
    }

    public void GameOverCrownStolen(Enemy thief)
    {
        if (HasEnded) return;
        HasEnded = true;

        HidePlayerCrown();

        if (thief != null)
            thief.ShowCrownStolen();

        ShowMessage("You lost the crown. Game over");

        if (pauseOnEnd)
            Time.timeScale = 0f;
    }

    void HidePlayerCrown()
    {
        AutoFindPlayerCrown();
        if (playerCrown == null) return;
        playerCrown.gameObject.SetActive(false);
    }

    void AutoFindPlayerCrown()
    {
        if (playerCrown != null) return;

        var flipper = FindFirstObjectByType<PlayerSpriteFlipper>();
        if (flipper != null && flipper.crown != null)
        {
            playerCrown = flipper.crown;
            return;
        }

        // Fallback: look for common names.
        var crownGo = GameObject.Find("Crown");
        if (crownGo != null)
            playerCrown = crownGo.transform;
    }

    public void WinCrownSafe()
    {
        WinCrownSafe(null, null);
    }

    public void WinCrownSafe(Transform playerRoot, Transform boatSeat)
    {
        if (HasEnded) return;
        HasEnded = true;

        if (playerRoot != null)
        {
            // Stop motion and disable input before we pause time.
            var rb = playerRoot.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            var controller = playerRoot.GetComponent<PlayerController2D>();
            if (controller != null)
                controller.enabled = false;

            var flipper = playerRoot.GetComponent<PlayerSpriteFlipper>();
            if (flipper != null)
                flipper.enabled = false;

            if (boatSeat != null)
            {
                playerRoot.SetParent(boatSeat, worldPositionStays: true);
                playerRoot.position = boatSeat.position;
            }
        }

        ShowMessage("The crown is safe");

        if (pauseOnEnd)
            Time.timeScale = 0f;
    }

    void ShowMessage(string text)
    {
        EnsureUI();
        if (messageText == null) return;

        messageText.text = text;
        messageText.gameObject.SetActive(true);
    }

    void EnsureUI()
    {
        if (messageText != null) return;

        // Create a simple overlay canvas + centered TMP text.
        var canvasGo = new GameObject("GameStateCanvas");
        canvasGo.transform.SetParent(transform, worldPositionStays: false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();

        var textGo = new GameObject("GameStateMessage");
        textGo.transform.SetParent(canvasGo.transform, worldPositionStays: false);

        var rect = textGo.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = string.Empty;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 42;
        tmp.color = Color.white;
        tmp.enableWordWrapping = true;

        // Add a semi-transparent dark backdrop behind text.
        var bgGo = new GameObject("Backdrop");
        bgGo.transform.SetParent(canvasGo.transform, worldPositionStays: false);
        bgGo.transform.SetAsFirstSibling();

        var bgRect = bgGo.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        var img = bgGo.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);

        messageText = tmp;
        messageText.gameObject.SetActive(false);
    }
}
