using UnityEngine;

// 3. Kişi – Havanın görünümü ve sesi.
// Her yeni günde (GameEvents.OnDayStarted) güneş ışığının rengini ve parlaklığını havaya göre değiştirir:
//   Güneşli: sıcak beyaz, parlak   Yağmurlu: gri-mavi, karanlık   Kurak: sarımsı, sıcak
// Yağmurlu günde yağmur sesi gün boyu döngüde çalar, gök gürültüsü bir kez. İstenirse bir yağmur parçacık sistemi bağlanabilir.
// Bunlar oyun mekaniği değil, sadece görünüm; büyüme çarpanları WeatherSystem/BalanceSettings'te (1. Kişi).
public class WeatherVisuals : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki Directional Light otomatik bulunur.")]
    [SerializeField] private Light sun;

    [Tooltip("İsteğe bağlı: yağmur parçacık sistemi. Boşsa sadece ışık ve ses değişir.")]
    [SerializeField] private ParticleSystem rainParticles;

    [Header("Işık renkleri")]
    [SerializeField] private Color sunnyColor = new Color(1f, 0.96f, 0.86f);
    [SerializeField] private Color rainyColor = new Color(0.62f, 0.68f, 0.78f);
    [SerializeField] private Color dryColor = new Color(1f, 0.84f, 0.58f);

    [Header("Işık parlaklığı")]
    [SerializeField] private float sunnyIntensity = 1.2f;
    [SerializeField] private float rainyIntensity = 0.6f;
    [SerializeField] private float dryIntensity = 1.4f;

    [Tooltip("Renk geçişi kaç saniye sürsün.")]
    [SerializeField] private float fadeSeconds = 2f;

    private Color targetColor;
    private float targetIntensity;

    private void Awake()
    {
        if (sun == null) sun = FindDirectionalLight();
        if (sun != null)
        {
            targetColor = sun.color;
            targetIntensity = sun.intensity;
        }
    }

    private void OnEnable() => GameEvents.OnDayStarted += HandleDayStarted;
    private void OnDisable() => GameEvents.OnDayStarted -= HandleDayStarted;

    private void HandleDayStarted(WeatherType today, WeatherType tomorrow)
    {
        switch (today)
        {
            case WeatherType.Rainy:
                targetColor = rainyColor;
                targetIntensity = rainyIntensity;
                // Yağmur sesi gün boyu döngüde çalar (bitince baştan başlar)
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLoop(SfxId.Rain);
                PlaySound(SfxId.Thunder);
                break;
            case WeatherType.Dry:
                targetColor = dryColor;
                targetIntensity = dryIntensity;
                break;
            default:
                targetColor = sunnyColor;
                targetIntensity = sunnyIntensity;
                break;
        }

        // Yağmurlu olmayan günde yağmur sesi sussun
        if (today != WeatherType.Rainy && AudioManager.Instance != null) AudioManager.Instance.StopLoop();

        if (rainParticles != null)
        {
            if (today == WeatherType.Rainy) rainParticles.Play();
            else rainParticles.Stop();
        }
    }

    private void Update()
    {
        if (sun == null) return;

        // Işığı hedef renge yavaşça yaklaştırır. Bu bir oyun zamanlayıcısı değil, görsel geçiş;
        // menü açıkken de tamamlansın diye unscaled zaman kullanılır.
        float t = fadeSeconds > 0f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
        sun.color = Color.Lerp(sun.color, targetColor, t);
        sun.intensity = Mathf.Lerp(sun.intensity, targetIntensity, t);
    }

    private static Light FindDirectionalLight()
    {
        if (RenderSettings.sun != null) return RenderSettings.sun;

        foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional) return light;
        }
        return null;
    }

    private static void PlaySound(SfxId id)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id);
    }
}
