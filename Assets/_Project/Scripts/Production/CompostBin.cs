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
