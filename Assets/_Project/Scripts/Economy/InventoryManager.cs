using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Partiler (batch): aynı gün eklenen aynı ürün tek partide tutulur -> "Buğday x12, Fresh".
[Serializable]
public class ItemBatch
{
    public ItemType type;
    public int amount;
    public int dayAdded;
}

// Gerçek envanter (ilk günden). Silo ve Ambar kapasitesi burada uygulanır.
public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }
    public static event Action<ItemType, int> OnItemAdded;   // depoya ürün girdi (ilan panosu "topla" görevleri dinler)

    [SerializeField] List<ItemData> items = new List<ItemData>(); // 8 ItemData asset'i

    readonly List<ItemBatch> batches = new List<ItemBatch>();
    Dictionary<ItemType, ItemData> lookup;

    // Gün bilgisi TimeManager'dan okunur (sahnede yoksa 1. gün sayılır).
    int CurrentDay => TimeManager.Instance != null ? TimeManager.Instance.CurrentDay : 1;


    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        lookup = items.Where(i => i != null).ToDictionary(i => i.type);
        // Sonradan eklenen ürünler (un gibi) Resources klasöründen gelir; sahnedeki listeye eklemeye gerek kalmaz
        foreach (var d in Resources.LoadAll<ItemData>(""))
            if (d != null && !lookup.ContainsKey(d.type)) lookup[d.type] = d;
    }

    // ---- Sorgular ----
    public ItemData GetData(ItemType t) => lookup.TryGetValue(t, out var d) ? d : null;
    public int GetCapacity(StorageType s) =>
        (s == StorageType.Silo ? BalanceSettings.Instance.siloCapacity : BalanceSettings.Instance.barnCapacity) + GetBonus(s);

    // ---- Depo büyütme (StorageUpgrade) ----
    int siloBonus, barnBonus;
    public int GetBonus(StorageType s) => s == StorageType.Silo ? siloBonus : barnBonus;
    public void AddCapacity(StorageType s, int amount)
    {
        if (s == StorageType.Silo) siloBonus += amount; else barnBonus += amount;
        GameEvents.RaiseItemsChanged();   // HUD'daki "Silo x/y" yenilensin
    }
    public void LoadBonus(int silo, int barn)
    {
        siloBonus = Mathf.Max(0, silo);
        barnBonus = Mathf.Max(0, barn);
        GameEvents.RaiseItemsChanged();
    }
    public int GetUsed(StorageType s) => batches.Where(b => StorageOf(b.type) == s).Sum(b => b.amount);
    public int GetFreeSpace(StorageType s) => GetCapacity(s) - GetUsed(s);
    public IReadOnlyList<ItemBatch> Batches => batches;

    public Freshness GetFreshness(ItemBatch b)
    {
        var data = GetData(b.type);
        return data == null ? Freshness.Fresh : PricingService.GetFreshness(data, CurrentDay - b.dayAdded);
    }

    // Spoiled hariç (satılabilir/yenilebilir) adet
    public int GetCount(ItemType t) =>
        batches.Where(b => b.type == t && GetFreshness(b) != Freshness.Spoiled).Sum(b => b.amount);

    public int GetSpoiledCount() => batches.Where(b => GetFreshness(b) == Freshness.Spoiled).Sum(b => b.amount);

    // ---- Değişiklikler ----
    public bool TryAdd(ItemType t, int amount, bool ignoreCapacity = false)
    {
        if (amount <= 0) return false;
        if (GetData(t) == null)
        {
            Debug.LogError($"[Inventory] {t} için ItemData yok. Asset'i oluşturup InventoryManager 'items' listesine ekle.");
            return false;
        }
        var s = StorageOf(t);
        if (!ignoreCapacity && GetFreeSpace(s) < amount)
        {
            Debug.LogWarning($"[Inventory] {s} dolu ({GetUsed(s)}/{GetCapacity(s)}), {amount} {t} eklenemedi.");
            GameEvents.RaiseStorageFull(s);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.StorageFull);
            GameEvents.RaiseToast(s == StorageType.Silo ? "Silo dolu!" : "Ambar dolu!");
            return false;
        }
        var batch = batches.FirstOrDefault(b => b.type == t && b.dayAdded == CurrentDay);
        if (batch != null) batch.amount += amount;
        else batches.Add(new ItemBatch { type = t, amount = amount, dayAdded = CurrentDay });
        OnItemAdded?.Invoke(t, amount);
        GameEvents.RaiseItemsChanged();
        return true;
    }

    // Debug paneli için: bir deponun (silo ya da ambar) içindeki her şeyi siler
    public void ClearStorage(StorageType s)
    {
        batches.RemoveAll(b => StorageOf(b.type) == s);
        GameEvents.RaiseItemsChanged();
    }

    // FIFO: önce en eski (bozuk olmayan) parti kullanılır.
    public bool TryRemove(ItemType t, int amount) => TryRemoveFifo(t, amount, out _);

    // Satış için: FIFO çıkarır ve toplam fiyatı döndürür (Aging %60).
    public bool TryRemoveFifo(ItemType t, int amount, out int totalPrice)
    {
        totalPrice = 0;
        if (amount <= 0 || GetCount(t) < amount) return false;
        int left = amount;
        foreach (var b in batches.Where(b => b.type == t && GetFreshness(b) != Freshness.Spoiled)
                                 .OrderBy(b => b.dayAdded).ToList())
        {
            int take = Mathf.Min(left, b.amount);
            totalPrice += take * PricingService.GetSellPrice(GetData(t), GetFreshness(b));
            b.amount -= take;
            left -= take;
            if (left == 0) break;
        }
        batches.RemoveAll(b => b.amount <= 0);
        GameEvents.RaiseItemsChanged();
        return true;
    }

    // Kompost için: en fazla 'max' bozuk ürün çeker, kaç tane alındığını döndürür.
    public int TakeSpoiled(int max)
    {
        int taken = 0;
        foreach (var b in batches.Where(b => GetFreshness(b) == Freshness.Spoiled)
                                 .OrderBy(b => b.dayAdded).ToList())
        {
            int take = Mathf.Min(max - taken, b.amount);
            b.amount -= take;
            taken += take;
            if (taken == max) break;
        }
        if (taken > 0)
        {
            batches.RemoveAll(b => b.amount <= 0);
            GameEvents.RaiseItemsChanged();
        }
        return taken;
    }

    // Yeni günde tazelik renkleri (yeşil/sarı/kahverengi) güncellensin diye.
    void OnEnable()  => GameEvents.OnDayStarted += HandleDayStarted;
    void OnDisable() => GameEvents.OnDayStarted -= HandleDayStarted;
    void HandleDayStarted(WeatherType today, WeatherType tomorrow) => RefreshDay();

    public void RefreshDay() => GameEvents.RaiseItemsChanged();

    StorageType StorageOf(ItemType t) => GetData(t) != null ? GetData(t).storage : StorageType.Barn;

    // Kayıt (G8'de EconomySaveData'ya taşınacak)
    public List<ItemBatch> GetSaveData() => batches.Select(b => new ItemBatch { type = b.type, amount = b.amount, dayAdded = b.dayAdded }).ToList();
    public void LoadSaveData(List<ItemBatch> data)
    {
        batches.Clear();
        if (data != null) batches.AddRange(data);
        GameEvents.RaiseItemsChanged();
    }
}
