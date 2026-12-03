using System;
using UnityEngine;

// Coin tutar. UI sadece OnCoinsChanged'i dinler, coin'i doğrudan değiştirmez.
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    [SerializeField] int startingCoins = 100;
    public int Coins { get; private set; }

    public event Action<int> OnCoinsChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Coins = startingCoins;
    }

    void Start() => OnCoinsChanged?.Invoke(Coins); // HUD ilk değeri alsın

    public bool CanAfford(int amount) => amount >= 0 && Coins >= amount;

    public bool TrySpend(int amount)
    {
        if (!CanAfford(amount)) return false;
        Coins -= amount;
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        Coins += amount;
        OnCoinsChanged?.Invoke(Coins);
    }

    // Kayıt (G8'de EconomySaveData'ya taşınacak)
    public void SetCoins(int value)
    {
        Coins = Mathf.Max(0, value);
        OnCoinsChanged?.Invoke(Coins);
    }
}
