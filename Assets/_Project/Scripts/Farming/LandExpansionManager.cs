using UnityEngine;

// Kilitli arazileri coin ile açar. FarmPlotSpawner'daki alan sırası şöyle varsayılır:
// alan 0 = başlangıç tarlası, alan 1..5 = genişletme arazileri (sırayla açılır, her biri öncekinden pahalı).
// Kilitli bir parsele tıklanınca FarmPlot buraya haber verir (OnLockedPlotClicked).
public class LandExpansionManager : MonoBehaviour
{
    public static LandExpansionManager Instance { get; private set; }

    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private int landsUnlocked;

    public int LandsUnlocked => landsUnlocked;

    // Toplam genişletme arazisi sayısı (başlangıç alanı hariç)
    public int TotalLands
    {
        get
        {
            FarmPlotSpawner spawner = FarmPlotSpawner.Instance;
            return spawner != null ? Mathf.Max(0, spawner.AreaCount - 1) : 0;
        }
    }

    private void Awake()
    {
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

    // Sıradaki arazinin fiyatı. Liste biterse son fiyat kullanılır.
    public int NextPrice
    {
        get
        {
            int[] prices = BalanceSettings.Instance.landPrices;
            if (prices == null || prices.Length == 0) return 0;
            return prices[Mathf.Min(landsUnlocked, prices.Length - 1)];
        }
    }

    // Arazi genişletme level'i tuttu mu? UnlockManager yoksa (Sandbox) serbest.
    private bool IsLevelReached()
    {
        return UnlockManager.Instance == null || UnlockManager.Instance.IsUnlocked(FeatureId.LandExpansion);
    }

    // Parselin hangi alanda olduğunu bulur (başlangıç alanı 0 aranmaz). Bulunamazsa -1.
    private int FindAreaIndex(FarmPlot plot)
    {
        FarmPlotSpawner spawner = FarmPlotSpawner.Instance;
        if (spawner == null) return -1;

        for (int i = 1; i < spawner.AreaCount; i++)
        {
            if (spawner.GetAreaPlots(i).Contains(plot)) return i;
        }
        return -1;
    }

    // Kilitli parselin üstündeki yazı
    public string GetLabel(FarmPlot plot)
    {
        int area = FindAreaIndex(plot);
        if (area < 0) return "Kilitli arazi";
        if (area <= landsUnlocked) return "Açık arazi"; // satın alınmış, görünüm yenilenene kadar
        if (!IsLevelReached()) return $"Kilitli arazi – Level {BalanceSettings.Instance.landExpansionLevel} gerekli";
        if (area > landsUnlocked + 1) return "Kilitli arazi – önce sıradaki araziyi aç";
        return $"Arazi {area}/{TotalLands} – {NextPrice} coin, satın almak için tıkla";
    }

    // Kilitli parsele tıklanınca FarmPlot çağırır
    public void OnLockedPlotClicked(FarmPlot plot)
    {
        int area = FindAreaIndex(plot);
        if (area < 0) { GameEvents.RaiseToast("Bu arazi kilitli."); return; }

        if (!IsLevelReached())
        {
            GameEvents.RaiseToast($"Arazi genişletme Level {BalanceSettings.Instance.landExpansionLevel}'te açılır.");
            return;
        }

        // Araziler sırayla açılır
        if (area != landsUnlocked + 1)
        {
            GameEvents.RaiseToast("Önce sıradaki araziyi aç.");
            return;
        }

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpend(NextPrice))
        {
            GameEvents.RaiseToast($"Yeterli coin yok ({NextPrice} gerekli).");
            return;
        }

        UnlockArea(area);
        landsUnlocked++;
        GameEvents.RaiseToast("Yeni arazi açıldı!");
    }

    // Kayıt yüklenince çağrılır: ilk 'count' arazi coin harcanmadan açılır (PR 4, FarmSaveData)
    public void SetLandsUnlocked(int count)
    {
        count = Mathf.Clamp(count, 0, TotalLands);
        for (int area = 1; area <= count; area++) UnlockArea(area);
        landsUnlocked = count;
    }

    private void UnlockArea(int areaIndex)
    {
        foreach (FarmPlot plot in FarmPlotSpawner.Instance.GetAreaPlots(areaIndex))
            plot.Unlock();
    }
}
