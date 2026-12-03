using System;
using UnityEngine;

// İtibar 0–100. Kaçan müşteri itibarı düşürür, düşük itibar müşteri sıklığını azaltır.
public class ReputationManager : MonoBehaviour
{
    public static ReputationManager Instance { get; private set; }

    [SerializeField] int startReputation = 50;
    [SerializeField] int gainOnServe = 2;
    [SerializeField] int lossOnMiss = 10;
    [SerializeField] float slowestSpawnMultiplier = 2f;   // itibar 0 iken müşteriler 2 kat seyrek
    [SerializeField] float fastestSpawnMultiplier = 0.7f; // itibar 100 iken biraz daha sık

    public int Reputation { get; private set; }
    public event Action<int> OnReputationChanged; // HUD

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Reputation = startReputation;
    }

    void Start() => OnReputationChanged?.Invoke(Reputation);

    public void OnCustomerServed() => Add(gainOnServe);
    public void OnCustomerMissed() => Add(-lossOnMiss);

    public void Add(int amount) // helikopter siparişi ekstra itibar için de kullanılır
    {
        Reputation = Mathf.Clamp(Reputation + amount, 0, 100);
        OnReputationChanged?.Invoke(Reputation);
    }

    // CustomerSpawner bekleme süresini bununla çarpar.
    public float SpawnIntervalMultiplier =>
        Mathf.Lerp(slowestSpawnMultiplier, fastestSpawnMultiplier, Reputation / 100f);

    public void Load(int value)
    {
        Reputation = Mathf.Clamp(value, 0, 100);
        OnReputationChanged?.Invoke(Reputation);
    }
}
