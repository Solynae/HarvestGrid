using UnityEngine;

// Çiftlik durumunu toplayıp geri yükler. SaveSystem (3. Kişi) bunu çağırır:
//   GameSaveData.farm = FarmSaveManager.Instance.GetSaveData();
//   FarmSaveManager.Instance.LoadSaveData(data.farm);
// Kaydedilenler: gün, hava, açık araziler, parseller (aşama + süre + gübre), kalan tohumlar.
public class FarmSaveManager : MonoBehaviour
{
    public static FarmSaveManager Instance { get; private set; }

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

    public FarmSaveData GetSaveData()
    {
        FarmSaveData data = new FarmSaveData();

        if (TimeManager.Instance != null) data.day = TimeManager.Instance.CurrentDay;

        if (WeatherSystem.Instance != null)
        {
            data.today = WeatherSystem.Instance.Today;
            data.tomorrow = WeatherSystem.Instance.Tomorrow;
        }

        if (LandExpansionManager.Instance != null)
            data.landsUnlocked = LandExpansionManager.Instance.LandsUnlocked;

        if (FarmPlotSpawner.Instance != null)
        {
            foreach (FarmPlot plot in FarmPlotSpawner.Instance.AllPlots)
                data.plots.Add(plot.GetSaveData());
        }

        if (SeedInventory.Instance != null)
            data.seeds = SeedInventory.Instance.GetSaveData();

        return data;
    }

    public void LoadSaveData(FarmSaveData data)
    {
        if (data == null) return;

        if (TimeManager.Instance != null) TimeManager.Instance.SetDay(data.day);

        // Önce araziler açılır, sonra parseller yüklenir (kilitli parsele yazılmaz)
        if (LandExpansionManager.Instance != null)
            LandExpansionManager.Instance.SetLandsUnlocked(data.landsUnlocked);

        if (FarmPlotSpawner.Instance != null)
        {
            foreach (FarmPlot plot in FarmPlotSpawner.Instance.AllPlots)
            {
                PlotSaveData saved = data.plots.Find(p => p.cell == plot.Cell);
                if (saved != null) plot.LoadSaveData(saved);
            }
        }

        if (SeedInventory.Instance != null) SeedInventory.Instance.LoadSaveData(data.seeds);

        // Hava en sonda: olay yayınlandığında her şey yüklenmiş olsun
        if (WeatherSystem.Instance != null)
            WeatherSystem.Instance.LoadState(data.today, data.tomorrow);
    }

    // ---------- Test: SaveSystem gelene kadar tek başına dene ----------
    // Play modunda bileşenin ⋮ menüsünden seçilir.

    private string TestPath => System.IO.Path.Combine(Application.persistentDataPath, "p1_farm_test.json");

    [ContextMenu("Test/Kaydet")]
    private void TestSave()
    {
        string json = JsonUtility.ToJson(GetSaveData(), true);
        System.IO.File.WriteAllText(TestPath, json);
        Debug.Log($"[FarmSave] Kaydedildi: {TestPath}\n{json}");
    }

    [ContextMenu("Test/Yükle")]
    private void TestLoad()
    {
        if (!System.IO.File.Exists(TestPath)) { Debug.LogWarning("[FarmSave] Test kaydı yok."); return; }
        LoadSaveData(JsonUtility.FromJson<FarmSaveData>(System.IO.File.ReadAllText(TestPath)));
        Debug.Log("[FarmSave] Yüklendi.");
    }
}
