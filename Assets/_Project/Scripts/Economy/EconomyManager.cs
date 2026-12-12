using System;
using UnityEngine;

// Coin tutar. UI sadece GameEvents.OnCoinsChanged'i dinler, coin'i doğrudan değiştirmez.
public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    public int Coins { get; private set; }
    public bool MillOwned { get; set; }   // un değirmeni alındı mı (FlourMill.SetOwned değiştirir)


    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Coins = BalanceSettings.Instance.startingCoins;
    }

    void Start() => GameEvents.RaiseCoinsChanged(Coins); // HUD ilk değeri alsın

    public bool CanAfford(int amount) => amount >= 0 && Coins >= amount;

    public bool TrySpend(int amount)
    {
        if (!CanAfford(amount)) return false;
        Coins -= amount;
        GameEvents.RaiseCoinsChanged(Coins);
        return true;
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        Coins += amount;
        GameEvents.RaiseCoinsChanged(Coins);
    }

    // ---- Kayıt ----
    // 2. Kişi'nin tüm sistemlerini (coin, envanter, XP/level, itibar) tek veri sınıfında toplar.
    public EconomySaveData GetSaveData()
    {
        var data = new EconomySaveData { coins = Coins };

        if (InventoryManager.Instance != null)
        {
            data.items = InventoryManager.Instance.GetSaveData();
            data.siloBonus = InventoryManager.Instance.GetBonus(StorageType.Silo);
            data.barnBonus = InventoryManager.Instance.GetBonus(StorageType.Barn);
        }
        if (SalesStand.Instance != null) data.marketOpen = SalesStand.Instance.IsOpen;
        if (CollectionManager.Instance != null)
        {
            CollectionManager.Instance.GetSaveData(out var cp, out var co, out int pd, out var pp);
            data.cardPieces = cp;
            data.cardOwned = co;
            data.pieceDay = pd;
            data.piecePositions = pp;
        }
        if (ZesnaGuide.Instance != null)
        {
            ZesnaGuide.Instance.GetSaveData(out bool intro, out var tips, out string playerName);
            data.guideIntroSeen = intro;
            data.guideTipsSeen = tips;
            data.playerName = playerName;
        }
        if (ThiefSpawner.Instance != null) data.depotLock = ThiefSpawner.Instance.HasLock;
        data.millOwned = MillOwned;
        if (QuestBoard.Instance != null)
        {
            QuestBoard.Instance.GetSaveData(out int qd, out var ql);
            data.questDay = qd;
            data.quests = ql;
        }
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
        GameEvents.RaiseCoinsChanged(Coins);

        InventoryManager.Instance?.LoadBonus(data.siloBonus, data.barnBonus);
        InventoryManager.Instance?.LoadSaveData(data.items);
        SalesStand.Instance?.SetOpen(data.marketOpen, silent: true);
        CollectionManager.Instance?.LoadSaveData(data.cardPieces, data.cardOwned, data.pieceDay, data.piecePositions);
        ReputationManager.Instance?.Load(data.reputation);
        ProgressionManager.Instance?.Load(data.level, data.xp);
        QuestBoard.Instance?.LoadSaveData(data.questDay, data.quests); // level'den sonra: pano açık mı bilinsin
        ThiefSpawner.Instance?.LoadLock(data.depotLock);
        FlourMill.SetOwned(data.millOwned);
        ZesnaGuide.Instance?.LoadSaveData(data.guideIntroSeen, data.guideTipsSeen, data.playerName); // tren/heliped açılmadan önce: görülen anlatımlar tekrar çıkmasın
        UnlockManager.Instance?.CheckUnlocks(data.level); // tren/heliped level'e göre yeniden açılır
    }
}
