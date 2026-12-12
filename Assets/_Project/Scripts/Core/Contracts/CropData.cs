using UnityEngine;

// SÖZLEŞME – Her ekin için bir asset: Create > HarvestGrid > Crop Data
// Ürünün kendisi (fiyat, depo, tazelik) ItemData'da; burada sadece ekim ve büyüme var.
// Değerler plan dokümanındaki "Başlangıç Denge Değerleri"nden asset'e girilir.
[CreateAssetMenu(menuName = "HarvestGrid/Crop Data", fileName = "Crop_")]
public class CropData : ScriptableObject
{
    public ItemType itemType; // Hasatta envantere eklenecek ürün

    [Header("Tohum")]
    [Min(0)] public int seedCost;      // Bir tohumun fiyatı (coin)
    [Min(0)] public int startingSeeds; // Oyun başında verilen tohum sayısı

    [Header("Büyüme")]
    [Min(1)] public float totalGrowSeconds = 1; // Tohumdan olgunluğa oyun saniyesi (hava ve gübre çarpanı hariç)

    [Header("Modeller")]
    public GameObject seedPrefab;   // Ortak model: tüm ekinlerde aynı prefab verilebilir
    public GameObject sproutPrefab; // Ortak model: tüm ekinlerde aynı prefab verilebilir
    public GameObject maturePrefab; // Ekine özel olgun model

    [Header("XP")]
    [Min(0)] public int xpOnPlant;
    [Min(0)] public int xpOnHarvest;
}
