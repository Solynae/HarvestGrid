using UnityEngine;

// TASLAK SÖZLEŞME – Her ürün için bir asset: Create > HarvestGrid > Item Data
[CreateAssetMenu(menuName = "HarvestGrid/Item Data", fileName = "Item_")]
public class ItemData : ScriptableObject
{
    public ItemType type;
    public string displayName;
    public Sprite icon;
    public StorageType storage = StorageType.Barn;

    [Header("Fiyat")]
    public int basePrice = 10;          // Fresh satış fiyatı
    public int xpOnSell = 2;

    [Header("Tazelik (gün)")]
    public bool perishable = true;      // Gübre için false
    public int freshDays = 2;           // bu kadar gün Fresh
    public int agingDays = 2;           // sonra bu kadar gün Aging, ardından Spoiled
}
