using System.Collections.Generic;
using UnityEngine;

// Aynı anda en fazla 3 müşteri. Talep rastgele; sıklık itibara bağlı.
public class CustomerSpawner : MonoBehaviour
{
    [SerializeField] Customer customerPrefab;           // ana köylü (Villager1)
    [SerializeField] Customer[] extraCustomerPrefabs;   // diğer köylüler (Villager2, Villager3...)
    [SerializeField] Transform spawnPoint;       // köylülerin geldiği yer (aynı zamanda çıkış)
    [SerializeField] Transform[] standSlots;     // tezgâh önünde 3 bekleme noktası

    readonly Dictionary<int, Customer> occupied = new Dictionary<int, Customer>(); // slot → müşteri
    float timer;

    void Start() => timer = 3f; // ilk müşteri hemen gelsin

    void Update()
    {
        timer -= TimeManager.GameDeltaTime;
        if (timer > 0f) return;

        float mult = ReputationManager.Instance != null ? ReputationManager.Instance.SpawnIntervalMultiplier : 1f;
        timer = BalanceSettings.Instance.customerSpawnInterval * mult;
        TrySpawn();
    }

    void TrySpawn()
    {
        int slot = FindFreeSlot();
        if (slot < 0) return;

        var c = Instantiate(PickPrefab(), spawnPoint.position, Quaternion.identity);
        var s = BalanceSettings.Instance;
        var item = s.customerItems[Random.Range(0, s.customerItems.Length)];
        int amount = Random.Range(s.customerAmountRange.x, s.customerAmountRange.y + 1);
        c.Init(item, amount, s.customerPatience, standSlots[slot].position, spawnPoint.position);

        occupied[slot] = c;
        c.OnLeft += _ => occupied.Remove(slot);
    }

    // Ana köylü + ekstra köylüler arasından rastgele birini seçer (boş alanları atlar).
    Customer PickPrefab()
    {
        var pool = new List<Customer> { customerPrefab };
        if (extraCustomerPrefabs != null)
            foreach (var p in extraCustomerPrefabs)
                if (p != null) pool.Add(p);
        return pool[Random.Range(0, pool.Count)];
    }

    int FindFreeSlot()
    {
        for (int i = 0; i < standSlots.Length; i++)
            if (!occupied.ContainsKey(i)) return i;
        return -1;
    }
}
