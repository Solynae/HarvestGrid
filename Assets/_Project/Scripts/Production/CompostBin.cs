using UnityEngine;

// Kompost: bozuk (Spoiled) ürünler -> gübre. Girdi belirli bir ürün değil, "herhangi bir bozuk ürün".
// Sayılar BalanceSettings'ten okunur.
public class CompostBin : ProductionBuilding
{
    protected override int XpOnStart => BalanceSettings.Instance.compostXP;
    protected override string BuildingName => "Kompost";
    protected override float Seconds => BalanceSettings.Instance.compostSeconds;
    protected override ItemType OutputItem => ItemType.Fertilizer;
    protected override int OutputAmount => BalanceSettings.Instance.compostFertilizerOutput;
    protected override string InputText => $"{BalanceSettings.Instance.compostSpoiledInput} bozuk ürün";

    // İlk bozuk ürün çıkınca oyuncuya bir kez ipucu verilir (kayıt gerekmez, oturum başına bir kez)
    private bool hintShown;

    private void OnEnable()
    {
        GameEvents.OnItemsChanged += CheckSpoiledHint;
    }

    private void OnDisable()
    {
        GameEvents.OnItemsChanged -= CheckSpoiledHint;
    }

    // Envanter değişince (gün başı tazelik yenilemesi dahil) bozuk ürün var mı bakar
    private void CheckSpoiledHint()
    {
        if (hintShown || InventoryManager.Instance == null) return;
        if (InventoryManager.Instance.GetSpoiledCount() <= 0) return;

        hintShown = true;
        BalanceSettings balance = BalanceSettings.Instance;
        GameEvents.RaiseToast($"Bozuk ürünleri komposta götür: {balance.compostSpoiledInput} bozuk = " +
                              $"{balance.compostFertilizerOutput} gübre ({balance.fertilizerGrowthMultiplier:0.#}× büyüme)");
    }

    protected override bool TryTakeInput()
    {
        if (InventoryManager.Instance == null)
        {
            Debug.LogError("[Kompost] Sahnede InventoryManager yok.");
            return false;
        }

        int needed = BalanceSettings.Instance.compostSpoiledInput;

        // Önce yeterli var mı bak: TakeSpoiled eksik olsa da alıp götürür, yarım kalmasın
        if (InventoryManager.Instance.GetSpoiledCount() < needed)
        {
            GameEvents.RaiseToast($"Kompost: {needed} bozuk ürün gerekli.");
            return false;
        }

        InventoryManager.Instance.TakeSpoiled(needed);
        return true;
    }
}
