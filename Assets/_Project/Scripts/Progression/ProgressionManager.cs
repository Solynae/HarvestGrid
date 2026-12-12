using System;
using UnityEngine;

// XP ve level. Herkes XP'yi sadece AddXP ile verir (ekim, hasat, besleme, satış, sipariş, kompost).
public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    public int Level { get; private set; } = 1;
    public int XP { get; private set; }                      // bu level içindeki XP
    public int XPToNext => GetRequiredXP(Level);
    const int MaxRequiredXP = 1000000000;                    // bir level için en fazla 1 milyar XP (int taşmasın)


    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start() => GameEvents.RaiseXPChanged(XP, XPToNext);

    // Gereken XP: L1–L3 sabit liste, L10'a kadar sabit artış, sonrası katlanarak (değerler BalanceSettings'te)
    public int GetRequiredXP(int level)
    {
        var s = BalanceSettings.Instance;
        int[] introLevels = s.introLevelXP;
        int stepAfterIntro = s.xpStepAfterIntro;
        float steepAfter10 = s.xpGrowthAfter10;

        if (level <= introLevels.Length) return introLevels[level - 1];
        int last = introLevels[introLevels.Length - 1];
        if (level <= 10) return last + (level - introLevels.Length) * stepAfterIntro;
        int at10 = last + (10 - introLevels.Length) * stepAfterIntro;
        // Katlanarak artış çok yüksek levellerde int sınırını aşıyordu (L76'da eksi sayıya dönüp AddXP'deki
        // döngüyü sonsuza sokuyor, Unity donuyordu). double ile hesaplanıp üst sınırda tutulur.
        double required = at10 * Math.Pow(steepAfter10, level - 10);
        return (int)Math.Min(required, MaxRequiredXP);
    }

    public void AddXP(int amount)
    {
        if (amount <= 0) return;
        XP += amount;
        while (XP >= XPToNext && XPToNext > 0)   // birden fazla level atlanabilir (0 ya da eksi gereksinimde dur)
        {
            XP -= XPToNext;
            Level++;
            GameEvents.RaiseToast($"Level {Level}!"); // önce level bildirimi, sonra açılan özellik
            GameEvents.RaiseLevelUp(Level);
        }
        GameEvents.RaiseXPChanged(XP, XPToNext);
    }

    // Kayıt (G8'de EconomySaveData'ya taşınacak)
    public void Load(int level, int xp)
    {
        Level = Mathf.Max(1, level);
        XP = Mathf.Max(0, xp);
        GameEvents.RaiseXPChanged(XP, XPToNext);
    }
}
