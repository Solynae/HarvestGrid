using System.IO;
using UnityEngine;

// 3. Kişi – Kayıt sistemi (otomatik kayıt, tek dosya).
// Kaydetme: her yeni günde (GameEvents.OnDayStarted) ve oyundan çıkarken.
// Yükleme: ana menüdeki "Kaldığın Yerden Devam Et" butonu çağırır.
//
// ÖNEMLİ (Esma'nın uyarısı): Oyun açılır açılmaz TimeManager 1. günü başlatır ve OnDayStarted gelir.
// O anda kayıt alınırsa eski kayıt "1. gün" ile ezilir. Bu yüzden otomatik kayıt, oyuncu
// "Yeni Oyun" ya da "Devam Et" seçene kadar kapalıdır (autoSaveEnabled = false).
//
// Yükleme sırası (Nazlı'nın notu): önce çiftlik (gün burada geri konur), sonra ekonomi.
// Böylece ürünlerin tazeliği doğru güne göre hesaplanır.
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    private const string FileName = "harvestgrid_save.json";
    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave => File.Exists(SavePath);

    private bool autoSaveEnabled;
    private bool isLoading; // yükleme sırasında gelen olaylar kayıt tetiklemesin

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

    private void OnEnable() => GameEvents.OnDayStarted += HandleDayStarted;
    private void OnDisable() => GameEvents.OnDayStarted -= HandleDayStarted;

    private void HandleDayStarted(WeatherType today, WeatherType tomorrow)
    {
        if (autoSaveEnabled && !isLoading) Save();
    }

    private void OnApplicationQuit()
    {
        if (autoSaveEnabled) Save();
    }

    // "Yeni Oyun": eski kaydı siler, otomatik kaydı açar
    public void StartNewGame()
    {
        if (HasSave) File.Delete(SavePath);
        autoSaveEnabled = true;
    }

    public void Save()
    {
        GameSaveData data = new GameSaveData
        {
            farm = FarmSaveManager.Instance != null ? FarmSaveManager.Instance.GetSaveData() : null,
            economy = EconomyManager.Instance != null ? EconomyManager.Instance.GetSaveData() : null,
            settings = GameSettings.Current
        };

        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        Debug.Log($"[SaveSystem] Kaydedildi: {SavePath}");
    }

    // Kayıt dosyasını okuyup tüm sistemlere dağıtır. Kayıt yoksa false döner.
    public bool Load()
    {
        if (!HasSave) return false;

        // Oyun kayıt yazarken kapanırsa dosya yarım kalabilir. Okunamazsa hata vermek yerine
        // false döneriz; MenuPanel bu durumda yeni oyun başlatır (bozuk kaydı da siler).
        GameSaveData data;
        try
        {
            data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SavePath));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Kayıt okunamadı, yeni oyun başlayacak: {e.Message}");
            return false;
        }
        if (data == null) return false;

        isLoading = true;
        if (FarmSaveManager.Instance != null) FarmSaveManager.Instance.LoadSaveData(data.farm);   // 1. çiftlik + gün
        if (EconomyManager.Instance != null) EconomyManager.Instance.LoadSaveData(data.economy);  // 2. ekonomi
        isLoading = false;

        autoSaveEnabled = true;
        Debug.Log("[SaveSystem] Kayıt yüklendi.");
        return true;
    }

    // Test: Play modunda bileşenin ⋮ menüsünden seçilir
    [ContextMenu("Test/Şimdi kaydet")]
    private void TestSave() => Save();

    [ContextMenu("Test/Kaydı sil")]
    private void TestDelete()
    {
        if (HasSave) File.Delete(SavePath);
        Debug.Log("[SaveSystem] Kayıt silindi.");
    }
}
