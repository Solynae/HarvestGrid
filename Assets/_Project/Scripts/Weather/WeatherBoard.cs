using TMPro;
using UnityEngine;

// Çiftlikteki hava panosu: yarının havasını ikon ve kısa yazıyla gösterir.
// Canvas UI değil, sahnedeki bir nesnedir. GameEvents.OnDayStarted'ı dinler.
public class WeatherBoard : MonoBehaviour
{
    [Header("Panonun parçaları (kendi child objeleri)")]
    [SerializeField] private TextMeshPro label;
    [SerializeField] private SpriteRenderer iconRenderer;

    [Header("İkonlar (boş bırakılırsa sadece yazı görünür)")]
    [SerializeField] private Sprite sunnyIcon;
    [SerializeField] private Sprite rainyIcon;
    [SerializeField] private Sprite dryIcon;

    private void OnEnable()
    {
        GameEvents.OnDayStarted += HandleDayStarted;
    }

    private void OnDisable()
    {
        // Aboneliği bırak, yoksa yok edilen pano çağrılmaya devam eder
        GameEvents.OnDayStarted -= HandleDayStarted;
    }

    private void Start()
    {
        // İlk gün başlayana kadar boş görünmesin
        if (label != null) label.text = "Yarın: ...";
        if (iconRenderer != null) iconRenderer.enabled = false;
    }

    private void HandleDayStarted(WeatherType today, WeatherType tomorrow)
    {
        // Pano sadece yarını gösterir (tahmin). Bugünün havası HUD'da (3. Kişi).
        if (label != null)
            label.text = $"Yarın: {GetName(tomorrow)}\n<size=70%>{GetHint(tomorrow)}</size>";

        if (iconRenderer != null)
        {
            Sprite icon = GetIcon(tomorrow);
            iconRenderer.sprite = icon;
            iconRenderer.enabled = icon != null; // ikon yoksa gizle
        }
    }

    private string GetName(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Rainy: return "Yağmurlu";
            case WeatherType.Dry:   return "Kurak";
            default:                return "Güneşli";
        }
    }

    // Oyuncuya havanın ne işe yaradığını söyleyen kısa yazı
    private string GetHint(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Rainy: return "Ekinler hızlı büyür";
            case WeatherType.Dry:   return "Ekinler yavaş büyür";
            default:                return "Normal büyüme";
        }
    }

    private Sprite GetIcon(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Rainy: return rainyIcon;
            case WeatherType.Dry:   return dryIcon;
            default:                return sunnyIcon;
        }
    }
}
