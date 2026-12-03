using UnityEngine;

// Tıkla-sat: müşterinin istediğini depodan (FIFO) alır, coin + XP + itibar verir.
public class SalesStand : MonoBehaviour
{
    public static SalesStand Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public bool TryServe(Customer c)
    {
        var inv = InventoryManager.Instance;
        if (inv == null || c == null || !c.IsWaiting) return false;

        if (!inv.TryRemoveFifo(c.WantedItem, c.WantedAmount, out int price))
        {
            Debug.Log($"Yeterli {c.WantedItem} yok ({inv.GetCount(c.WantedItem)}/{c.WantedAmount})");
            // TODO: ToastNotifier.Show("Depoda yeterli ürün yok")
            return false;
        }

        EconomyManager.Instance?.AddCoins(price);
        var data = inv.GetData(c.WantedItem);
        ProgressionManager.Instance?.AddXP((data != null ? data.xpOnSell : 2) * c.WantedAmount);
        ReputationManager.Instance?.OnCustomerServed();
        // TODO: AudioManager.Play(SfxId.CashRegister)

        c.Leave();
        return true;
    }
}
