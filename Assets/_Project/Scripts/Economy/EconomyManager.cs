using System;
using UnityEngine;

// Coin tutar. UI sadece OnCoinsChanged'i dinler, coin'i doğrudan değiştirmez.
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    public int Coins { get; private set; }

    public event Action<int> OnCoinsChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Coins = BalanceSettings.Instance.startingCoins;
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

    // ---- Kayıt ----
    // 2. Kişi'nin tüm sistemlerini (coin, envanter, XP/level, itibar) tek veri sınıfında toplar.
    public EconomySaveData GetSaveData()
    {
        var data = new EconomySaveData { coins = Coins };

        if (InventoryManager.Instance != null) data.items = InventoryManager.Instance.GetSaveData();
        if (ProgressionManager.Instance != null)
        {
            data.level = ProgressionManager.Instance.Level;
            data.xp = ProgressionManager.Instance.XP;
        }
        if (ReputationManager.Instance != null) data.reputation = ReputationManager.Instance.Reputation;
        return data;
    }

    public void LoadSaveData(EconomySaveData data)
    {
        if (data == null) return;

        Coins = Mathf.Max(0, data.coins);
        OnCoinsChanged?.Invoke(Coins);

        InventoryManager.Instance?.LoadSaveData(data.items);
        ReputationManager.Instance?.Load(data.reputation);
        ProgressionManager.Instance?.Load(data.level, data.xp);
        UnlockManager.Instance?.CheckUnlocks(data.level); // tren/heliped level'e göre yeniden açılır
    }
}
