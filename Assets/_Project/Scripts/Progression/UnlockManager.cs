using System;
using System.Collections.Generic;
using UnityEngine;

// Hangi özellik hangi levelde açılır. Diğerleri IsUnlocked / OnFeatureUnlocked kullanır.
public class UnlockManager : MonoBehaviour
{
    public static UnlockManager Instance { get; private set; }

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

    // Hangi özellik kaçıncı levelde açılır (BalanceSettings'ten)
    public int GetRequiredLevel(FeatureId f)
    {
        var s = BalanceSettings.Instance;
        switch (f)
        {
            case FeatureId.LandExpansion: return s.landExpansionLevel;
            case FeatureId.TrainStation:  return s.trainStationLevel;
            case FeatureId.Helipad:       return s.helipadLevel;
            default:                      return int.MaxValue;
        }
    }

    // Kayıt yüklendikten sonra da çağrılır: level'e göre açık olanları yeniden hesaplar.
    public void CheckUnlocks(int level)
    {
        foreach (FeatureId f in Enum.GetValues(typeof(FeatureId)))
        {
            if (level >= GetRequiredLevel(f) && unlocked.Add(f))
                OnFeatureUnlocked?.Invoke(f);
        }
    }
}
