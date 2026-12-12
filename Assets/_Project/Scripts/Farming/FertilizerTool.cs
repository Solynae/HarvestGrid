using UnityEngine;

// Gübre verme kuralları. Sahnede obje gerekmez (static sınıf).
// Oyuncu ToolMode.Fertilizer ile büyüyen bir parsele tıklayınca FarmPlot.TryFertilize bunu çağırır.
// Gübre envanterde ItemType.Fertilizer olarak durur, kompost (PR 3) üretir.
// Etkisi: ekin olgunlaşana kadar BalanceSettings.fertilizerGrowthMultiplier kat hızlı büyür.
public static class FertilizerTool
{
    // Ekine gübre vermeyi dener. Başarılıysa envanterden 1 gübre düşer.
    public static bool TryApply(CropGrowthFSM crop)
    {
        if (crop == null || !crop.IsGrowing)
        {
            GameEvents.RaiseToast("Gübre sadece büyüyen ekine verilir.");
            return false;
        }

        if (crop.IsFertilized)
        {
            GameEvents.RaiseToast("Bu ekin zaten gübrelendi.");
            return false;
        }

        if (!TryTakeFertilizer())
        {
            GameEvents.RaiseToast("Gübre yok. Kompostta üretebilirsin.");
            return false;
        }

        crop.ApplyFertilizer();
        return true;
    }

    // Envanterden 1 gübre alır
    private static bool TryTakeFertilizer()
    {
        // Sandbox sahnesinde envanter yoksa ücretsiz ver (test kolaylığı)
        if (InventoryManager.Instance == null)
        {
            Debug.LogWarning("[FertilizerTool] Sahnede InventoryManager yok, gübre ücretsiz verildi.");
            return true;
        }

        return InventoryManager.Instance.TryRemove(ItemType.Fertilizer, 1);
    }
}
