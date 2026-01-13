using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CoinHUD : MonoBehaviour
{
    public PlayerWallet wallet;
    public TMP_Text coinText;
    public Text coinTextLegacy;
    public Image bagImage;

    public Sprite bagClosed;
    public Sprite bagOpen;

    void Start()
    {
        if (wallet != null)
            wallet.CoinsChanged += Refresh;

        Refresh(wallet != null ? wallet.Coins : 0);
    }

    void OnDestroy()
    {
        if (wallet != null)
            wallet.CoinsChanged -= Refresh;
    }

    void Refresh(int coins)
    {
        if (coinText != null)
            coinText.text = coins.ToString();

        if (coinText == null && coinTextLegacy != null)
            coinTextLegacy.text = coins.ToString();

        if (bagImage != null && bagClosed != null)
            bagImage.sprite = bagClosed;
    }
}
