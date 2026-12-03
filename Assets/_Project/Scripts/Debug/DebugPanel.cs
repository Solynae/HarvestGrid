using UnityEngine;

// F1 ile açılır. Sadece Editor ve Development Build'de çalışır; final build'de kendini siler.
public class DebugPanel : MonoBehaviour
{
    bool visible;
    bool fastTime;
    int fallbackDay; // TimeManager gelene kadar kendi gün sayacımız

    void Awake()
    {
#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
        Destroy(gameObject);
#endif
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) visible = !visible;
    }

    void OnGUI()
    {
        if (!visible) return;

        GUILayout.BeginArea(new Rect(10, 10, 220, 320), "DEBUG (F1)", GUI.skin.window);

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
            Time.timeScale = fastTime ? 5f : 1f; // TODO: TimeManager zaman çarpanına bağla
        }

        var prog = ProgressionManager.Instance;
        var eco = EconomyManager.Instance;
        GUILayout.Space(8);
        GUILayout.Label($"Coin: {eco?.Coins}  Level: {prog?.Level}");
        GUILayout.Label($"XP: {prog?.XP}/{prog?.XPToNext}");

        GUILayout.EndArea();
    }

    void SkipDay()
    {
        // TODO: TimeManager gelince bunun yerine TimeManager.Instance.SkipDay();
        fallbackDay++;
        InventoryManager.Instance?.OnNewDay(fallbackDay);
        Debug.Log($"[Debug] Gün {fallbackDay}");
    }
}
