using System;
using UnityEngine;

// Oyun zamanını yönetir: gün sayacı, oyun içi delta zaman, zaman çarpanı ve gün atlama.
// Diğer tüm zamanlayıcılar (büyüme, üretim, tazelik, sabır, sipariş)
// Time.deltaTime yerine TimeManager.GameDeltaTime kullanır.
public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    // Yeni gün başladığında yayınlanır (parametre: gün numarası).
    // Sadece WeatherSystem dinler. GameEvents.OnDayStarted(today, tomorrow)
    // olayını WeatherSystem yayınlar (bkz. CLAUDE.md "Olay yayıncıları").
    public event Action<int> OnNewDay;

    [Header("Ayarlar")]
    [Tooltip("Bir oyun gününün uzunluğu, oyun saniyesi cinsinden (CLAUDE.md: 180).")]
    [SerializeField] private float dayLengthSeconds = 180f;

    [Tooltip("Zaman çarpanı. 1 = normal, 2 = iki kat hızlı. Debug paneli değiştirir.")]
    [SerializeField] private float timeMultiplier = 1f;

    [Tooltip("Zaman çarpanının çıkabileceği en yüksek değer.")]
    [SerializeField] private float maxTimeMultiplier = 10f;

    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private int currentDay = 1;
    [SerializeField] private float dayTimer = 0f; // Bu gün içinde geçen oyun saniyesi

    private bool firstDayStarted = false;

    // Herkesin kullanacağı oyun delta zamanı.
    // Pause için Time.timeScale = 0 yapılınca Time.deltaTime 0 olur, bu da 0 döner.
    public static float GameDeltaTime
    {
        get
        {
            // Sandbox sahnesinde TimeManager yoksa normal zamanla çalış
            if (Instance == null) return Time.deltaTime;
            return Time.deltaTime * Instance.timeMultiplier;
        }
    }

    public int CurrentDay => currentDay;
    public float TimeMultiplier => timeMultiplier;
    public float DayLengthSeconds => dayLengthSeconds;

    // Günün ne kadarı geçti (0..1). HUD'daki gün çubuğu için.
    public float DayProgress => dayTimer / dayLengthSeconds;

    private void Awake()
    {
        // Singleton: sahnede ikinci bir TimeManager varsa kendini siler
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
        // İlk günü Start yerine ilk Update'te başlatıyoruz.
        // Böylece diğer script'lerin Start'ı çalışmış ve olaya abone olmuş olur.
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

    // Günün kalanını beklemeden yeni güne geçer (debug paneli ve test için).
    public void SkipDay()
    {
        currentDay++;
        StartDay();
    }

    // Zaman çarpanını ayarlar. 0 verilirse oyun zamanı durur (UI yine çalışır).
    public void SetTimeMultiplier(float multiplier)
    {
        timeMultiplier = Mathf.Clamp(multiplier, 0f, maxTimeMultiplier);
    }

    // Kayıt yüklenirken (G8) günü geri koymak için. Olay yayınlamaz.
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
