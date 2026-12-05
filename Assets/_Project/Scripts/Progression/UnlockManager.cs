using System;
using System.Collections.Generic;
using UnityEngine;

// Hangi özellik hangi levelde açılır. Diğerleri IsUnlocked / GameEvents.OnFeatureUnlocked kullanır.
public class UnlockManager : MonoBehaviour
{
    public static UnlockManager Instance { get; private set; }

    readonly HashSet<FeatureId> unlocked = new HashSet<FeatureId>();


    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnEnable()  => GameEvents.OnLevelUp += HandleLevelUp;
    void OnDisable() => GameEvents.OnLevelUp -= HandleLevelUp;

    void Start()
    {
        if (ProgressionManager.Instance != null)
            CheckUnlocks(ProgressionManager.Instance.Level, showToast: false);
    }

    void HandleLevelUp(int level) => CheckUnlocks(level, showToast: true);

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
    // showToast=false: kayıt yüklenirken bildirim yağmuru olmasın.
    public void CheckUnlocks(int level, bool showToast = false)
    {
        foreach (FeatureId f in Enum.GetValues(typeof(FeatureId)))
        {
            if (level >= GetRequiredLevel(f) && unlocked.Add(f))
            {
                GameEvents.RaiseFeatureUnlocked(f);
                if (showToast) GameEvents.RaiseToast(UnlockMessage(f));
            }
        }
    }

    static string UnlockMessage(FeatureId f)
    {
        switch (f)
        {
            case FeatureId.LandExpansion: return "Yeni araziler satın alınabilir!";
            case FeatureId.TrainStation:  return "Tren istasyonu açıldı!";
            case FeatureId.Helipad:       return "Heliped açıldı!";
            default:                      return $"{f} açıldı!";
        }
    }
}
