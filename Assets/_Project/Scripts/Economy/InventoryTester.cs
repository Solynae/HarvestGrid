using UnityEngine;

// Sandbox_P2 sahnesinde hızlı test. Commit'e girmeyebilir; DebugPanel (G4) gelince silinir.
// Q: 5 buğday ekle | W: 3 buğday sat | E: gün atla | R: 3 bozuk ürün çek
public class InventoryTester : MonoBehaviour
{
    int day;

    void Update()
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return;

        if (Input.GetKeyDown(KeyCode.Q)) Debug.Log($"Add 5 wheat: {inv.TryAdd(ItemType.Wheat, 5)}");
        if (Input.GetKeyDown(KeyCode.W) && inv.TryRemoveFifo(ItemType.Wheat, 3, out int price))
        {
            EconomyManager.Instance.AddCoins(price);
            Debug.Log($"Sold 3 wheat for {price}");
        }
        if (Input.GetKeyDown(KeyCode.E)) { inv.OnNewDay(++day); Debug.Log($"Day {day}"); }
        if (Input.GetKeyDown(KeyCode.R)) Debug.Log($"Took spoiled: {inv.TakeSpoiled(3)}");

        if (Input.anyKeyDown)
        {
            foreach (var b in inv.Batches)
                Debug.Log($"  {b.type} x{b.amount} (gün {b.dayAdded}) {inv.GetFreshness(b)}");
            Debug.Log($"Silo {inv.GetUsed(StorageType.Silo)}/{inv.GetCapacity(StorageType.Silo)} | Coins {EconomyManager.Instance.Coins}");
        }
    }
}
