using UnityEngine;

// Fiyat kuralları tek yerde. Aging = taban fiyatın %60'ı, Spoiled satılmaz.
public static class PricingService
{
    public const float AgingMultiplier = 0.6f;

    public static int GetSellPrice(ItemData item, Freshness f)
    {
        switch (f)
        {
            case Freshness.Fresh:  return item.basePrice;
            case Freshness.Aging:  return Mathf.Max(1, Mathf.RoundToInt(item.basePrice * AgingMultiplier));
            default:               return 0;
        }
    }

    public static Freshness GetFreshness(ItemData item, int ageInDays)
    {
        if (!item.perishable) return Freshness.Fresh;
        if (ageInDays < item.freshDays) return Freshness.Fresh;
        if (ageInDays < item.freshDays + item.agingDays) return Freshness.Aging;
        return Freshness.Spoiled;
    }
}
