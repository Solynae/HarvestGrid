using System.Collections.Generic;
using UnityEngine;

// Oyuncunun elindeki tohumları tutar.
// Oyun başında her ekinden CropData.startingSeeds kadar tohum verilir.
// Tohum bitince ekim için CropData.seedCost kadar coin ödenir.
// Tohumlar depoya (Silo/Ambar) girmez, bu yüzden InventoryManager'da değil burada tutulur.
public class SeedInventory : MonoBehaviour
{
    public static SeedInventory Instance { get; private set; }

    [Tooltip("5 CropData asset'i. Sıra hotbar sırasıdır: buğday, mısır, havuç, domates, çilek.")]
    [SerializeField] private List<CropData> crops = new List<CropData>();

    // Her ekinin kalan ücretsiz tohum sayısı
    private readonly Dictionary<CropData, int> seeds = new Dictionary<CropData, int>();

    // Hotbar (3. Kişi) ve FarmTestTool 1–5 tuşları için ekin listesi
    public IReadOnlyList<CropData> Crops => crops;

    private void Awake()
    {
        // Singleton: sahnede ikinci bir SeedInventory varsa kendini siler
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Başlangıç tohumları
        foreach (CropData crop in crops)
        {
            if (crop != null) seeds[crop] = crop.startingSeeds;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public int GetSeedCount(CropData crop)
    {
        return seeds.TryGetValue(crop, out int count) ? count : 0;
    }

    // ItemType'tan CropData'yı bulur (kayıt yüklerken kullanılır)
    public CropData FindCrop(ItemType type)
    {
        foreach (CropData crop in crops)
        {
            if (crop != null && crop.itemType == type) return crop;
        }
        return null;
    }

    // Kayıt: kalan ücretsiz tohumlar
    public System.Collections.Generic.List<SeedSaveData> GetSaveData()
    {
        var list = new System.Collections.Generic.List<SeedSaveData>();
        foreach (CropData crop in crops)
        {
            if (crop != null) list.Add(new SeedSaveData { crop = crop.itemType, count = GetSeedCount(crop) });
        }
        return list;
    }

    public void LoadSaveData(System.Collections.Generic.List<SeedSaveData> data)
    {
        if (data == null) return;
        foreach (SeedSaveData entry in data)
        {
            CropData crop = FindCrop(entry.crop);
            if (crop != null) seeds[crop] = entry.count;
        }
    }

    // Köydeki Tohumcu'dan alınan tohum paketleri (2. Kişi ekledi)
    public void AddSeeds(CropData crop, int amount)
    {
        if (crop == null || amount <= 0) return;
        seeds[crop] = GetSeedCount(crop) + amount;
    }

    // Bir ekim için tohum kullanır: önce ücretsiz tohum, yoksa coin ile satın alır.
    // Ekim yapılamıyorsa false döner ve toast gösterir.
    public bool TryUseSeed(CropData crop)
    {
        int count = GetSeedCount(crop);
        if (count > 0)
        {
            seeds[crop] = count - 1;
            return true;
        }

        // Sandbox sahnesinde ekonomi yoksa ücretsiz ek (test kolaylığı)
        if (EconomyManager.Instance == null) return true;

        if (EconomyManager.Instance.TrySpend(crop.seedCost)) return true;

        GameEvents.RaiseToast($"Tohum için {crop.seedCost} coin gerekli.");
        return false;
    }
}
