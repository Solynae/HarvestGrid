
using UnityEngine;
using UnityEngine.InputSystem;

// F1 ile açılır. Sadece Editor ve Development Build'de çalışır; final build'de kendini siler.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
public class DebugPanel : MonoBehaviour
{
    bool visible;
    bool fastTime;

    // Ekran yüksekliğine göre otomatik ölçek: 1080p'de 1, 4K'da 2 olur.
    // extraScale bunun üstüne ek çarpan (1 = normal). Eski 'guiScale' alanı sahnelerde 2'de
    // kaldığı için ad değişti; böylece her sahne 1'den başlar.
    [Tooltip("Otomatik ölçeğin üstüne ek çarpan. 1 = normal.")]
    [Range(0.5f, 2f)] [SerializeField] float extraScale = 1f;

    void Awake()
    {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
        // Sadece bu bileşeni kaldır. Panel EconomyManagers objesinde duruyor;
        // gameObject silinirse aynı objedeki Inventory/Economy/Progression/Unlock yöneticileri de silinir.
        Destroy(this);
#endif
    }

    void Update()
    {
        // Yeni Input System: F1 bu karede basıldıysa paneli aç/kapat
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) visible = !visible;
    }

    void OnGUI()
    {
        if (!visible) return;

        // GUI.matrix ile tüm paneller büyük çizilir; işimiz bitince eski haline döner
        Matrix4x4 oldMatrix = GUI.matrix;
        // Küçük Game penceresinde de okunur kalsın diye en az 1 (eski boyut)
        float scale = extraScale * Mathf.Max(1f, Screen.height / 1080f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        GUILayout.BeginArea(new Rect(10, 10, 220, 530), "DEBUG (F1)", GUI.skin.window);

        if (GUILayout.Button("+100 coin"))
            EconomyManager.Instance?.AddCoins(100);

        if (GUILayout.Button("+50 XP"))
            ProgressionManager.Instance?.AddXP(50);

        if (GUILayout.Button("Level atla"))
        {
            var p = ProgressionManager.Instance;
            if (p != null) p.AddXP(p.XPToNext - p.XP);
        }

        if (GUILayout.Button("Gün atla")) SkipDay();

        if (GUILayout.Button("Parça çıkar (koleksiyon)"))
            CollectionManager.Instance?.SpawnPiece();

        if (GUILayout.Button("Hırsız gönder"))
            ThiefSpawner.Instance?.Spawn();

        if (GUILayout.Button("Tüm ürünlerden +10"))
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType)))
                InventoryManager.Instance?.TryAdd(t, 10, ignoreCapacity: true); // debug: kapasiteyi aşabilir

        if (GUILayout.Button("Ambarı boşalt"))
            InventoryManager.Instance?.ClearStorage(StorageType.Barn);

        if (GUILayout.Button("Üretimleri 5 dk ilerlet"))
            SkipProduction(300f);

        if (GUILayout.Button(fastTime ? "Zaman x1" : "Zaman x5"))
        {
            fastTime = !fastTime;
            TimeManager.Instance?.SetTimeMultiplier(fastTime ? 5f : 1f);
        }

        GUILayout.Space(8);
        if (GUILayout.Button("Kaydet (P2 test)")) SaveTest();
        if (GUILayout.Button("Yükle (P2 test)")) LoadTest();

        var prog = ProgressionManager.Instance;
        var eco = EconomyManager.Instance;
        GUILayout.Space(8);
        GUILayout.Label($"Gün: {TimeManager.Instance?.CurrentDay}  Coin: {eco?.Coins}  Level: {prog?.Level}");
        GUILayout.Label($"XP: {prog?.XP}/{prog?.XPToNext}");

        GUILayout.EndArea();

        GUI.matrix = oldMatrix;
    }

    // GEÇİCİ: Zeynep'in SaveSystem'i gelene kadar ekonomi kaydını tek başına JSON olarak dener.
    string TestPath => System.IO.Path.Combine(Application.persistentDataPath, "p2_economy_test.json");

    void SaveTest()
    {
        if (EconomyManager.Instance == null) return;
        string json = JsonUtility.ToJson(EconomyManager.Instance.GetSaveData(), true);
        System.IO.File.WriteAllText(TestPath, json);
        Debug.Log($"[Debug] Kaydedildi: {TestPath}\n{json}");
    }

    void LoadTest()
    {
        if (EconomyManager.Instance == null || !System.IO.File.Exists(TestPath)) { Debug.LogWarning("[Debug] Test kaydı yok."); return; }
        var data = JsonUtility.FromJson<EconomySaveData>(System.IO.File.ReadAllText(TestPath));
        EconomyManager.Instance.LoadSaveData(data);
        Debug.Log("[Debug] Yüklendi.");
    }

    void SkipDay()
    {
        if (TimeManager.Instance == null) { Debug.LogWarning("[Debug] Sahnede TimeManager yok."); return; }
        TimeManager.Instance.SkipDay();
        InventoryManager.Instance?.RefreshDay(); // Sandbox'ta WeatherSystem yoksa OnDayStarted gelmez, elle yenile
    }

    // Değirmen, kümes, ahır ve kompostun kalan süresinden düşer (1. Kişi'nin ProductionBuilding'ine dokunmadan)
    static void SkipProduction(float seconds)
    {
        var field = typeof(ProductionBuilding).GetField("remainingSeconds",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field == null) return;
        foreach (var b in FindObjectsByType<ProductionBuilding>(FindObjectsSortMode.None))
            if (b.State == ProductionState.Working)
                field.SetValue(b, Mathf.Max(0.01f, (float)field.GetValue(b) - seconds));
    }
}
