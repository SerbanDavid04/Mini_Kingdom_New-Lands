using System;
using UnityEngine;

public class PlayerWallet : MonoBehaviour
{
    [SerializeField] int coins = 6; // starting coins for testing
    public int Coins => coins;

    public event Action<int> CoinsChanged;

    public void Add(int amount)
    {
        if (amount <= 0) return;
        coins += amount;
        CoinsChanged?.Invoke(coins);
    }

    public bool Spend(int amount)
    {
        if (amount <= 0) return true;
        if (coins < amount) return false;
        coins -= amount;
        CoinsChanged?.Invoke(coins);
        return true;
    }
}
