using System.Collections.Generic;
using UnityEngine;

// Level atlayınca (GameEvents.OnLevelUp) bir ödül sandığı çıkarır.
// Sandıklar spawnPoints'teki boş yerlere konur; hepsi doluysa sırada bekler, biri açılınca gelir.
public class RewardChestSpawner : MonoBehaviour
{
    [SerializeField] RewardChest chestPrefab;
    [SerializeField] RewardTable table;
    [Tooltip("Sandıkların çıkacağı yerler (tezgâhın yanı gibi). Aynı anda en fazla bu kadar sandık olur.")]
    [SerializeField] Transform[] spawnPoints;
    [Tooltip("Level 1'den 2'ye geçişte de sandık gelsin mi")]
    [SerializeField] int firstRewardLevel = 2;

    readonly Queue<int> waiting = new Queue<int>();        // sırada bekleyen level'lar
    readonly Dictionary<int, RewardChest> used = new Dictionary<int, RewardChest>(); // nokta → sandık

    void OnEnable() => GameEvents.OnLevelUp += HandleLevelUp;
    void OnDisable() => GameEvents.OnLevelUp -= HandleLevelUp;

    void HandleLevelUp(int level)
    {
        if (level < firstRewardLevel || chestPrefab == null || table == null) return;
        waiting.Enqueue(level);
        TrySpawn();
    }

    void TrySpawn()
    {
        while (waiting.Count > 0)
        {
            int slot = FreeSlot();
            if (slot < 0) return;
            int level = waiting.Dequeue();
            Transform p = spawnPoints[slot];
            var chest = Instantiate(chestPrefab, p.position, p.rotation);
            used[slot] = chest;
            chest.Init(table, level, c => { used.Remove(slot); Invoke(nameof(TrySpawn), 0.8f); });
            GameEvents.RaiseToast($"Level {level}! Yeni bir ödül sandığı geldi");
            ZesnaGuide.Instance?.OnChestAppeared(); // ilk sandıkta Zesna anlatır
        }
    }

    int FreeSlot()
    {
        if (spawnPoints == null) return -1;
        for (int i = 0; i < spawnPoints.Length; i++)
            if (spawnPoints[i] != null && (!used.TryGetValue(i, out var c) || c == null)) return i;
        return -1;
    }
}
