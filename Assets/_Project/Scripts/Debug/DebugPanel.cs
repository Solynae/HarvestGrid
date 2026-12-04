using UnityEngine;
using UnityEngine.InputSystem;

// F1 ile açılır. Sadece Editor ve Development Build'de çalışır; final build'de kendini siler.
public class DebugPanel : MonoBehaviour
{
    bool visible;
    bool fastTime;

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
            TimeManager.Instance?.SetTimeMultiplier(fastTime ? 5f : 1f);
        }

        var prog = ProgressionManager.Instance;
        var eco = EconomyManager.Instance;
        GUILayout.Space(8);
        GUILayout.Label($"Gün: {TimeManager.Instance?.CurrentDay}  Coin: {eco?.Coins}  Level: {prog?.Level}");
        GUILayout.Label($"XP: {prog?.XP}/{prog?.XPToNext}");

        GUILayout.EndArea();
    }

    void SkipDay()
    {
        if (TimeManager.Instance == null) { Debug.LogWarning("[Debug] Sahnede TimeManager yok."); return; }
        TimeManager.Instance.SkipDay();
        InventoryManager.Instance?.RefreshDay(); // GEÇİCİ: GameEvents.OnDayStarted gelince kaldırılacak
    }
}
