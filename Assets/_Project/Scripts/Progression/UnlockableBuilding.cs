using TMPro;
using UnityEngine;

// İstasyon ve heliped gibi binalar: özellik açılana kadar gizli, açılınca görünür.
// Bu script'i binanın ana objesine ekle; görünecek modeli 'unlockedVisual' alanına ver.
public class UnlockableBuilding : MonoBehaviour
{
    [SerializeField] FeatureId feature;
    [SerializeField] GameObject unlockedVisual;   // bina modeli (açılınca görünür)
    [SerializeField] GameObject lockedVisual;     // isteğe bağlı: kilitliyken görünen tabela
    [SerializeField] TMP_Text lockedLabel;        // isteğe bağlı: tabeladaki yazı (otomatik doldurulur)

    void Start()
    {
        var unlocks = UnlockManager.Instance;
        bool open = unlocks != null && unlocks.IsUnlocked(feature);

        // Tabela yazısı: gereken level BalanceSettings'ten gelir
        if (lockedLabel != null && unlocks != null)
            lockedLabel.text = $"Kilitli\nLevel {unlocks.GetRequiredLevel(feature)}";
        SetVisible(open);

        if (unlocks != null) unlocks.OnFeatureUnlocked += HandleUnlocked;
    }

    void OnDestroy()
    {
        if (UnlockManager.Instance != null) UnlockManager.Instance.OnFeatureUnlocked -= HandleUnlocked;
    }

    void HandleUnlocked(FeatureId f)
    {
        if (f != feature) return;
        SetVisible(true);
        Debug.Log($"[Unlock] {feature} açıldı!");
        // TODO: ToastNotifier ("Tren istasyonu açıldı!") + AudioManager açılış sesi
    }

    void SetVisible(bool open)
    {
        // Ana objenin kendi görüntüsü varsa (ör. pist küpü) onu da gizle/göster
        var ownRenderer = GetComponent<Renderer>();
        if (ownRenderer != null) ownRenderer.enabled = open;

        if (unlockedVisual != null) unlockedVisual.SetActive(open);
        if (lockedVisual != null) lockedVisual.SetActive(!open);
    }
}
