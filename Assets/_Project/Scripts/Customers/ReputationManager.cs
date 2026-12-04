using System;
using UnityEngine;

// İtibar 0–100. Kaçan müşteri itibarı düşürür, düşük itibar müşteri sıklığını azaltır.
public class ReputationManager : MonoBehaviour
{
    public static ReputationManager Instance { get; private set; }

    public int Reputation { get; private set; }
    public event Action<int> OnReputationChanged; // HUD

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Reputation = BalanceSettings.Instance.startReputation;
    }

    void Start() => OnReputationChanged?.Invoke(Reputation);

    public void OnCustomerServed() => Add(BalanceSettings.Instance.reputationOnServe);
    public void OnCustomerMissed() => Add(-BalanceSettings.Instance.reputationOnMiss);

    public void Add(int amount) // helikopter siparişi ekstra itibar için de kullanılır
    {
        Reputation = Mathf.Clamp(Reputation + amount, 0, 100);
        OnReputationChanged?.Invoke(Reputation);
    }

    // CustomerSpawner bekleme süresini bununla çarpar.
    public float SpawnIntervalMultiplier =>
        Mathf.Lerp(BalanceSettings.Instance.spawnMultiplierAtZeroRep,
                   BalanceSettings.Instance.spawnMultiplierAtFullRep, Reputation / 100f);

    public void Load(int value)
    {
        Reputation = Mathf.Clamp(value, 0, 100);
        OnReputationChanged?.Invoke(Reputation);
    }
}
