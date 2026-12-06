using UnityEngine;

// Günün ve yarının havasını tutar.
// Sıra (CLAUDE.md "Olay yayıncıları"):
//   1. TimeManager.OnNewDay yayınlar
//   2. WeatherSystem havayı belirler
//   3. WeatherSystem GameEvents.OnDayStarted(today, tomorrow) yayınlar
public class WeatherSystem : MonoBehaviour
{
    public static WeatherSystem Instance { get; private set; }

    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private WeatherType today;
    [SerializeField] private WeatherType tomorrow;

    private bool firstDayChosen = false;

    public WeatherType Today => today;
    public WeatherType Tomorrow => tomorrow;

    // Bugünün havasına göre büyüme çarpanı. Değerler BalanceSettings'ten okunur.
    public float GrowthMultiplier
    {
        get
        {
            BalanceSettings balance = BalanceSettings.Instance;
            switch (today)
            {
                case WeatherType.Rainy: return balance.rainyGrowthMultiplier;
                case WeatherType.Dry:   return balance.dryGrowthMultiplier;
                default:                return balance.sunnyGrowthMultiplier;
            }
        }
    }

    private void Awake()
    {
        // Singleton: sahnede ikinci bir WeatherSystem varsa kendini siler
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Start'ta abone oluyoruz: TimeManager'ın Awake'i bu noktada çalışmış olur.
        // TimeManager ilk günü ilk Update'te başlattığı için ilk günü kaçırmayız.
        if (TimeManager.Instance != null)
            TimeManager.Instance.OnNewDay += HandleNewDay;
        else
            Debug.LogWarning("[WeatherSystem] Sahnede TimeManager yok, hava değişmeyecek.");
    }

    private void OnDestroy()
    {
        // Aboneliği bırak, yoksa yok edilen nesne çağrılmaya devam eder
        if (TimeManager.Instance != null)
            TimeManager.Instance.OnNewDay -= HandleNewDay;

        if (Instance == this) Instance = null;
    }

    private void HandleNewDay(int day)
    {
        if (!firstDayChosen)
        {
            // İlk gün: bugün de yarın da rastgele
            today = GetRandomWeather();
            firstDayChosen = true;
        }
        else
        {
            // Sonraki günler: dünün "yarın" tahmini bugün olur
            today = tomorrow;
        }
        tomorrow = GetRandomWeather();

        Debug.Log($"[WeatherSystem] Gün {day}: bugün {today}, yarın {tomorrow}.");
        GameEvents.RaiseDayStarted(today, tomorrow);
    }

    // Kayıt yüklenince havayı geri koyar ve HUD/pano güncellensin diye olayı yayınlar.
    // firstDayChosen = true: TimeManager'ın ilk günü, kayıtlı havayı rastgele ile ezmesin.
    public void LoadState(WeatherType savedToday, WeatherType savedTomorrow)
    {
        today = savedToday;
        tomorrow = savedTomorrow;
        firstDayChosen = true;
        GameEvents.RaiseDayStarted(today, tomorrow);
    }

    // Üç hava türünden birini eşit olasılıkla seçer
    private WeatherType GetRandomWeather()
    {
        int count = System.Enum.GetValues(typeof(WeatherType)).Length;
        return (WeatherType)Random.Range(0, count); // üst sınır dahil değil
    }
}
