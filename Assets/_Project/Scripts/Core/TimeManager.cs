using System;
using UnityEngine;

// Oyun zamanını yönetir: gün sayacı, oyun içi delta zaman, zaman çarpanı ve gün atlama.
// Diğer tüm zamanlayıcılar (büyüme, üretim, tazelik...) Time.deltaTime yerine
// TimeManager.GameDeltaTime kullanır. Projede Time.deltaTime'ı okuyan tek yer burasıdır.
public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    // Yeni gün başladığında çağrılır (parametre: gün numarası).
    // WeatherSystem (G4) bunu dinleyip havayı belirleyecek ve
    // GameEvents.OnDayStarted(today, tomorrow) olayını o yayınlayacak.
    public event Action<int> OnNewDay;

    [Header("Ayarlar")]
    [Tooltip("Bir oyun gününün gerçek saniye cinsinden uzunluğu (CLAUDE.md: 180 sn).")]
    [SerializeField] private float dayLengthSeconds = 180f;

    [Tooltip("Zaman çarpanı. 1 = normal, 2 = iki kat hızlı. Debug paneli değiştirir.")]
    [SerializeField] private float timeMultiplier = 1f;

    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private int currentDay = 1;
    [SerializeField] private float dayTimer = 0f;   // Bu günün içinde geçen oyun saniyesi

    private bool firstDayStarted = false;

    // Herkesin kullanacağı oyun delta zamanı.
    // Pause için Time.timeScale = 0 yapılınca Time.deltaTime zaten 0 olur, burası da 0 döner.
    public static float GameDeltaTime
    {
        get
        {
            if (Instance == null) return Time.deltaTime; // Sandbox'ta TimeManager yoksa normal zaman
            return Time.deltaTime * Instance.timeMultiplier;
        }
    }

    public int CurrentDay => currentDay;
    public float TimeMultiplier => timeMultiplier;
    public float DayLengthSeconds => dayLengthSeconds;

    // Günün ne kadarının geçtiği (0..1). HUD'daki gün çubuğu için.
    public float DayProgress => dayTimer / dayLengthSeconds;

    private void Awake()
    {
        // Basit singleton: sahnede ikinci bir TimeManager varsa kendini siler.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // İlk günü Start yerine ilk Update'te başlatıyoruz:
        // böylece tüm diğer script'lerin Start'ı çalışmış ve olaya abone olmuş olur.
        if (!firstDayStarted)
        {
            firstDayStarted = true;
            StartDay();
            return;
        }

        dayTimer += GameDeltaTime;

        // Gün doldu mu? Yeni güne geç.
        if (dayTimer >= dayLengthSeconds)
        {
            currentDay++;
            StartDay();
        }
    }

    // Günü atlar (debug paneli ve test için). Günün kalanı beklenmeden yeni gün başlar.
    public void SkipDay()
    {
        currentDay++;
        StartDay();
    }

    // Zaman çarpanını ayarlar (0 ile 10 arası). 0 verilirse oyun zamanı durur.
    public void SetTimeMultiplier(float multiplier)
    {
        timeMultiplier = Mathf.Clamp(multiplier, 0f, 10f);
    }

    // Kayıt yüklenirken (G8) günü geri koymak için.
    public void SetDay(int day)
    {
        currentDay = Mathf.Max(1, day);
        dayTimer = 0f;
    }

    // Gün sayacını sıfırlar ve yeni gün olayını yayınlar.
    private void StartDay()
    {
        dayTimer = 0f;
        Debug.Log($"[TimeManager] Gün {currentDay} başladı.");
        OnNewDay?.Invoke(currentDay);
    }
}
