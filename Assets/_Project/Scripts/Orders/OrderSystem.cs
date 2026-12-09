using System;
using System.Collections.Generic;
using UnityEngine;

// Aktif siparişleri tutar ve teslimatı yapar. İstasyonlar sipariş üretir, burası ödülü verir.
public class OrderSystem : MonoBehaviour
{
    public static OrderSystem Instance { get; private set; }

    readonly List<Order> activeOrders = new List<Order>();
    public IReadOnlyList<Order> ActiveOrders => activeOrders;

    public event Action OnOrdersChanged; // RequestBubble yenilensin

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Profile göre rastgele, ürünleri birbirinden farklı bir sipariş oluşturur.
    public Order CreateOrder(OrderProfile p)
    {
        var order = new Order { profile = p, timeLeft = p.timeLimit };
        var pool = new List<ItemType>(p.possibleItems);
        // Level ilerledikçe yeni ürünler de istenebilir
        int level = ProgressionManager.Instance != null ? ProgressionManager.Instance.Level : 1;
        if (p.extraItemsByLevel != null)
            foreach (var extra in p.extraItemsByLevel)
                if (extra != null && extra.items != null && level >= extra.minLevel)
                    foreach (var it in extra.items)
                        if (!pool.Contains(it)) pool.Add(it);
        int count = Mathf.Min(p.differentItems, pool.Count);

        // Kenar durum: siparişin tamamı depoya sığmalı. Her depo için kapasitenin en fazla yarısı istenir.
        var inv = InventoryManager.Instance;
        int siloLeft = inv != null ? inv.GetCapacity(StorageType.Silo) / 2 : int.MaxValue;
        int barnLeft = inv != null ? inv.GetCapacity(StorageType.Barn) / 2 : int.MaxValue;

        for (int i = 0; i < count; i++)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            ItemType item = pool[index];
            pool.RemoveAt(index); // aynı ürün iki kez gelmesin

            int amount = UnityEngine.Random.Range(p.amountRange.x, p.amountRange.y + 1);
            bool inSilo = inv != null && inv.GetData(item) != null && inv.GetData(item).storage == StorageType.Silo;
            int left = inSilo ? siloLeft : barnLeft;
            amount = Mathf.Min(amount, left);
            if (amount <= 0) continue; // bu depo için yer kalmadı, bu ürünü atla

            if (inSilo) siloLeft -= amount; else barnLeft -= amount;
            order.items.Add(item);
            order.amounts.Add(amount);
        }

        if (order.items.Count == 0) return null; // hiç ürün eklenemediyse sipariş yok

        activeOrders.Add(order);
        OnOrdersChanged?.Invoke();
        return order;
    }

    // Depoda her şey varsa hepsini alır ve ödülü verir. Eksik varsa hiçbir şey almaz.
    public bool TryDeliver(Order order)
    {
        var inv = InventoryManager.Instance;
        if (order == null || inv == null || !activeOrders.Contains(order)) return false;

        // 1) Önce kontrol: hepsi yeterli mi?
        for (int i = 0; i < order.items.Count; i++)
        {
            if (inv.GetCount(order.items[i]) < order.amounts[i])
            {
                Debug.Log($"[Order] Yeterli {order.items[i]} yok ({inv.GetCount(order.items[i])}/{order.amounts[i]})");
                GameEvents.RaiseToast($"Sipariş için yeterli {UIFactory.ItemName(order.items[i])} yok");
                return false;
            }
        }

        // 2) Sonra çıkar (FIFO) ve fiyatları topla
        int total = 0, fullTotal = 0;
        for (int i = 0; i < order.items.Count; i++)
        {
            inv.TryRemoveFifo(order.items[i], order.amounts[i], out int price);
            total += price;
            var d = inv.GetData(order.items[i]);
            fullTotal += d != null ? order.amounts[i] * PricingService.GetSellPrice(d, Freshness.Fresh) : price;
        }
        if (total < fullTotal) GameEvents.RaiseToast("Siparişte bayat ürün vardı, ödül biraz düştü");

        var p = order.profile;
        int reward = Mathf.RoundToInt(total * p.coinMultiplier);
        EconomyManager.Instance?.AddCoins(reward);
        DaySummary.AddCoins(reward);
        ProgressionManager.Instance?.AddXP(p.xpReward);
        if (p.reputationReward > 0) ReputationManager.Instance?.Add(p.reputationReward);

        Remove(order);
        GameEvents.RaiseOrderCompleted();
        return true;
    }

    public void Remove(Order order)
    {
        if (activeOrders.Remove(order)) OnOrdersChanged?.Invoke();
    }
}
