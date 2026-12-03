using System.Collections.Generic;
using UnityEngine;

// Aynı anda en fazla 3 müşteri. Talep rastgele; sıklık itibara bağlı.
public class CustomerSpawner : MonoBehaviour
{
    [SerializeField] Customer customerPrefab;
    [SerializeField] Transform spawnPoint;       // köylülerin geldiği yer (aynı zamanda çıkış)
    [SerializeField] Transform[] standSlots;     // tezgâh önünde 3 bekleme noktası

    [Header("Ayarlar (G7'de ayar dosyasına taşınacak)")]
    [SerializeField] float baseSpawnInterval = 20f;
    [SerializeField] float patienceSeconds = 60f;
    [SerializeField] Vector2Int amountRange = new Vector2Int(1, 3);
    [SerializeField] ItemType[] requestableItems =
        { ItemType.Wheat, ItemType.Corn, ItemType.Carrot, ItemType.Tomato, ItemType.Strawberry, ItemType.Egg, ItemType.Milk };

    readonly Dictionary<int, Customer> occupied = new Dictionary<int, Customer>(); // slot → müşteri
    float timer;

    void Start() => timer = 3f; // ilk müşteri hemen gelsin

    void Update()
    {
        timer -= Time.deltaTime; // TODO: TimeManager.GameDeltaTime
        if (timer > 0f) return;

        float mult = ReputationManager.Instance != null ? ReputationManager.Instance.SpawnIntervalMultiplier : 1f;
        timer = baseSpawnInterval * mult;
        TrySpawn();
    }

    void TrySpawn()
    {
        int slot = FindFreeSlot();
        if (slot < 0) return;

        var c = Instantiate(customerPrefab, spawnPoint.position, Quaternion.identity);
        var item = requestableItems[Random.Range(0, requestableItems.Length)];
        int amount = Random.Range(amountRange.x, amountRange.y + 1);
        c.Init(item, amount, patienceSeconds, standSlots[slot].position, spawnPoint.position);

        occupied[slot] = c;
        c.OnLeft += _ => occupied.Remove(slot);
    }

    int FindFreeSlot()
    {
        for (int i = 0; i < standSlots.Length; i++)
            if (!occupied.ContainsKey(i)) return i;
        return -1;
    }
}
