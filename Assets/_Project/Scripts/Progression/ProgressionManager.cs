using System;
using UnityEngine;

// XP ve level. Herkes XP'yi sadece AddXP ile verir (ekim, hasat, besleme, satış, sipariş, kompost).
public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    [Header("XP eğrisi")]
    [SerializeField] int[] introLevels = { 100, 150, 200 }; // L1, L2, L3 için gereken XP (kısa giriş)
    [SerializeField] int stepAfterIntro = 100;               // L4–L10: her level +100
    [SerializeField] float steepAfter10 = 1.25f;             // L10 sonrası her level x1.25

    public int Level { get; private set; } = 1;
    public int XP { get; private set; }                      // bu level içindeki XP
    public int XPToNext => GetRequiredXP(Level);

    public event Action<int, int, int> OnXPChanged;          // (xp, gerekli, level) → HUD
    public event Action<int> OnLevelUp;                      // (yeni level) → Unlock, Toast

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start() => OnXPChanged?.Invoke(XP, XPToNext, Level);

    public int GetRequiredXP(int level)
    {
        if (level <= introLevels.Length) return introLevels[level - 1];
        int last = introLevels[introLevels.Length - 1];
        if (level <= 10) return last + (level - introLevels.Length) * stepAfterIntro;
        int at10 = last + (10 - introLevels.Length) * stepAfterIntro;
        return Mathf.RoundToInt(at10 * Mathf.Pow(steepAfter10, level - 10));
    }

    public void AddXP(int amount)
    {
        if (amount <= 0) return;
        XP += amount;
        while (XP >= XPToNext)              // birden fazla level atlanabilir
        {
            XP -= XPToNext;
            Level++;
            OnLevelUp?.Invoke(Level);
        }
        OnXPChanged?.Invoke(XP, XPToNext, Level);
    }

    // Kayıt (G8'de EconomySaveData'ya taşınacak)
    public void Load(int level, int xp)
    {
        Level = Mathf.Max(1, level);
        XP = Mathf.Max(0, xp);
        OnXPChanged?.Invoke(XP, XPToNext, Level);
    }
}
