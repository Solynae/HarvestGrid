using UnityEngine;

// Silo / Ambar büyütme. Binanın üstüne eklenir (binada collider olmalı).
// Tıklayınca "Büyüt / Vazgeç" penceresi açılır; her büyütme bir öncekinden pahalıdır.
// Ek kapasite InventoryManager'da tutulur ve EconomySaveData ile kaydedilir.
public class StorageUpgrade : MonoBehaviour, IInteractable
{
    [SerializeField] StorageType storage = StorageType.Silo;
    [SerializeField] int capacityPerUpgrade = 25;
    [SerializeField] int baseCost = 150;
    [Tooltip("Her büyütmede fiyat bu oranla artar (1.6 = %60)")]
    [SerializeField] float costGrowth = 1.6f;
    [SerializeField] int maxUpgrades = 5;

    string Name => storage == StorageType.Silo ? "Silo" : "Ambar";
    int Level => capacityPerUpgrade > 0 && InventoryManager.Instance != null
        ? InventoryManager.Instance.GetBonus(storage) / capacityPerUpgrade : 0;
    int Cost => Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, Level));

    public void OnPrimaryClick()
    {
        var inv = InventoryManager.Instance;
        var eco = EconomyManager.Instance;
        if (inv == null || eco == null) return;

        if (Level >= maxUpgrades) { GameEvents.RaiseToast($"{Name} en büyük boyutunda"); return; }

        int cap = inv.GetCapacity(storage);
        int cost = Cost;
        RewardChoicePopup.Show(
            $"{Name}'yu büyüt?\n<size=80%>Kapasite {cap} → {cap + capacityPerUpgrade}\nFiyat: {cost} coin (sende {eco.Coins})</size>",
            "Büyüt", () => Buy(cost),
            "Vazgeç", null, this);
    }

    void Buy(int cost)
    {
        var eco = EconomyManager.Instance;
        if (eco == null || !eco.TrySpend(cost)) { GameEvents.RaiseToast($"Yeterli coin yok ({cost} gerekli)"); return; }
        InventoryManager.Instance.AddCapacity(storage, capacityPerUpgrade);
        GameEvents.RaiseToast($"{Name} büyüdü! Yeni kapasite: {InventoryManager.Instance.GetCapacity(storage)}");
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.OrderComplete);
    }

    void OnDestroy() => RewardChoicePopup.CloseIfOwner(this);

    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel()
    {
        var inv = InventoryManager.Instance;
        string fill = inv != null ? $"{inv.GetUsed(storage)}/{inv.GetCapacity(storage)}" : "";
        return Level >= maxUpgrades ? $"{Name} {fill}" : $"{Name} {fill} (büyütmek için tıkla: {Cost} coin)";
    }
}
