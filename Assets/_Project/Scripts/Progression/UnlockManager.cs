using System;
using System.Collections.Generic;
using UnityEngine;

// Hangi özellik hangi levelde açılır. Diğerleri IsUnlocked / OnFeatureUnlocked kullanır.
public class UnlockManager : MonoBehaviour
{
    public static UnlockManager Instance { get; private set; }

    [Serializable]
    public struct UnlockRule { public FeatureId feature; public int level; }

    [SerializeField] List<UnlockRule> rules = new List<UnlockRule>
    {
        new UnlockRule { feature = FeatureId.LandExpansion, level = 3 },
        new UnlockRule { feature = FeatureId.TrainStation,  level = 5 },
        new UnlockRule { feature = FeatureId.Helipad,       level = 8 },
    };

    readonly HashSet<FeatureId> unlocked = new HashSet<FeatureId>();

    public event Action<FeatureId> OnFeatureUnlocked; // istasyon/heliped görünür, toast çıkar

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        ProgressionManager.Instance.OnLevelUp += CheckUnlocks;
        CheckUnlocks(ProgressionManager.Instance.Level);
    }

    void OnDestroy()
    {
        if (ProgressionManager.Instance != null) ProgressionManager.Instance.OnLevelUp -= CheckUnlocks;
    }

    public bool IsUnlocked(FeatureId f) => unlocked.Contains(f);

    public int GetRequiredLevel(FeatureId f)
    {
        foreach (var r in rules) if (r.feature == f) return r.level;
        return int.MaxValue;
    }

    // Kayıt yüklendikten sonra da çağrılır: level'e göre açık olanları yeniden hesaplar.
    public void CheckUnlocks(int level)
    {
        foreach (var r in rules)
        {
            if (level >= r.level && unlocked.Add(r.feature))
                OnFeatureUnlocked?.Invoke(r.feature);
        }
    }
}
