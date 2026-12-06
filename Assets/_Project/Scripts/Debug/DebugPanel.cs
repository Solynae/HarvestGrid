using UnityEngine;
using UnityEngine.InputSystem;

// F1 ile açılır. Sadece Editor ve Development Build'de çalışır; final build'de kendini siler.
public class DebugPanel : MonoBehaviour
{
    bool visible;
    bool fastTime;

    [Tooltip("Paneller bu kat büyük çizilir (2K/4K ekranda okunur olsun).")]
    [Range(1f, 4f)] [SerializeField] float guiScale = 2f;

    void Awake()
    {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
        Destroy(gameObject);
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
        GUI.matrix = Matrix4x4.Scale(new Vector3(guiScale, guiScale, 1f));

        GUILayout.BeginArea(new Rect(10, 10, 220, 400), "DEBUG (F1)", GUI.skin.window);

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

        if (GUILayout.Button("Tüm ürünlerden +10"))
            foreach (ItemType t in System.Enum.GetValues(typeof(ItemType)))
                InventoryManager.Instance?.TryAdd(t, 10, ignoreCapacity: true); // debug: kapasiteyi aşabilir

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

        DrawStorage(); // GEÇİCİ: Zeynep'in StoragePanel'i gelene kadar

        GUI.matrix = oldMatrix;
    }

    // Sağ üstte depo listesi: doluluk + her parti (ürün, adet, tazelik)
    void DrawStorage()
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return;

        GUILayout.BeginArea(new Rect(Screen.width / guiScale - 240, 10, 230, 400), "DEPO", GUI.skin.window);
        GUILayout.Label($"Silo: {inv.GetUsed(StorageType.Silo)}/{inv.GetCapacity(StorageType.Silo)}");
        GUILayout.Label($"Ambar: {inv.GetUsed(StorageType.Barn)}/{inv.GetCapacity(StorageType.Barn)}");
        GUILayout.Space(6);

        foreach (var b in inv.Batches)
        {
            var f = inv.GetFreshness(b);
            // Tazelik rengi: yeşil / sarı / kahverengi
            GUI.contentColor = f == Freshness.Fresh ? Color.green
                             : f == Freshness.Aging ? Color.yellow
                             : new Color(0.6f, 0.4f, 0.2f);
            GUILayout.Label($"{b.type} x{b.amount}  ({f}, gün {b.dayAdded})");
        }
        GUI.contentColor = Color.white;
        GUILayout.EndArea();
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
}
