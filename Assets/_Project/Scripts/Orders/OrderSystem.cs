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
        int count = Mathf.Min(p.differentItems, pool.Count);

        for (int i = 0; i < count; i++)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            order.items.Add(pool[index]);
            order.amounts.Add(UnityEngine.Random.Range(p.amountRange.x, p.amountRange.y + 1));
            pool.RemoveAt(index); // aynı ürün iki kez gelmesin
        }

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
                // TODO: Toast "Siparişi tamamlamak için ürün eksik"
                return false;
            }
        }

        // 2) Sonra çıkar (FIFO) ve fiyatları topla
        int total = 0;
        for (int i = 0; i < order.items.Count; i++)
        {
            inv.TryRemoveFifo(order.items[i], order.amounts[i], out int price);
            total += price;
        }

        var p = order.profile;
        EconomyManager.Instance?.AddCoins(Mathf.RoundToInt(total * p.coinMultiplier));
        ProgressionManager.Instance?.AddXP(p.xpReward);
        if (p.reputationReward > 0) ReputationManager.Instance?.Add(p.reputationReward);

        Remove(order);
        return true;
    }

    public void Remove(Order order)
    {
        if (activeOrders.Remove(order)) OnOrdersChanged?.Invoke();
    }
}
