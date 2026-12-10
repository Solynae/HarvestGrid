using System.Collections.Generic;
using UnityEngine;

// Aynı anda en fazla 3 müşteri. Sıklık itibara bağlı.
// Pazar kapalıyken (SalesStand.IsOpen) müşteri gelmez; açılınca ilki birkaç saniye içinde gelir.
// Müşteriler çoğunlukla depoda olan bir ürünü ister (stockedItemChance), böylece elindekini satabilirsin.
public class CustomerSpawner : MonoBehaviour
{
    public static CustomerSpawner Instance { get; private set; }

    [SerializeField] Customer customerPrefab;           // ana köylü (Villager1)
    [SerializeField] Customer[] extraCustomerPrefabs;   // diğer köylüler (Villager2, Villager3...)
    [SerializeField] Transform spawnPoint;       // köylülerin geldiği yer (aynı zamanda çıkış)
    [SerializeField] Transform[] standSlots;     // tezgâh önünde 3 bekleme noktası

    [Tooltip("Müşterinin depoda olan bir ürünü isteme ihtimali (0-1). Kalanında listeden rastgele ister.")]
    [Range(0f, 1f)] [SerializeField] float stockedItemChance = 0.7f;
    [Tooltip("Pazar açılınca ilk müşterinin gelme süresi (oyun saniyesi)")]
    [SerializeField] float firstCustomerDelay = 3f;

    readonly Dictionary<int, Customer> occupied = new Dictionary<int, Customer>(); // slot → müşteri
    float timer;
    bool wasOpen;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Update()
    {
        bool open = SalesStand.Instance == null || SalesStand.Instance.IsOpen;
        if (!open) { wasOpen = false; return; }
        if (!wasOpen) { wasOpen = true; timer = firstCustomerDelay; } // pazar yeni açıldı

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

        var s = BalanceSettings.Instance;
        int amount = Random.Range(s.customerAmountRange.x, s.customerAmountRange.y + 1);
        ItemType item = PickItem(s.customerItems, ref amount);
        // Sahil açıldıysa bazen balık isteyen müşteri gelir (balık pahalı: 1-2 tane)
        if (FisherPanel.IsUnlocked && Random.value < s.fishCustomerChance) { item = ItemType.Fish; amount = Random.Range(1, 3); }

        var c = Instantiate(PickPrefab(), spawnPoint.position, Quaternion.identity);
        c.Init(item, amount, s.customerPatience, standSlots[slot].position, spawnPoint.position);

        occupied[slot] = c;
        c.OnLeft += _ => occupied.Remove(slot);
    }

    // Çoğunlukla depoda olan bir ürünü seçer; o zaman miktar da stoktan fazla olmaz.
    ItemType PickItem(ItemType[] items, ref int amount)
    {
        var inv = InventoryManager.Instance;
        if (inv != null && Random.value < stockedItemChance)
        {
            var inStock = new List<ItemType>();
            foreach (var t in items) if (inv.GetCount(t) > 0) inStock.Add(t);
            if (inStock.Count > 0)
            {
                ItemType pick = inStock[Random.Range(0, inStock.Count)];
                amount = Mathf.Clamp(amount, 1, inv.GetCount(pick));
                return pick;
            }
        }
        return items[Random.Range(0, items.Length)];
    }

    // Pazar kapanınca bekleyen ve gelmekte olan herkes itibar kaybı olmadan gider
    public void SendAllHome()
    {
        foreach (var c in occupied.Values) if (c != null) c.Leave();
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
