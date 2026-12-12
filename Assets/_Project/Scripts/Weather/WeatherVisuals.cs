using UnityEngine;

// 3. Kişi – Havanın görünümü ve sesi.
// Her yeni günde (GameEvents.OnDayStarted) güneş ışığının rengini ve parlaklığını havaya göre değiştirir:
//   Güneşli: sıcak beyaz, parlak   Yağmurlu: gri-mavi, karanlık   Kurak: turuncu, sert ve sıcak
// Gölgelerin rengi (ortam ışığı) de havaya göre değişir: kurakta turuncumsu, yağmurda serin.
// Yağmurlu günde yağmur sesi gün boyu döngüde çalar, gök gürültüsü bir kez. İstenirse bir yağmur parçacık sistemi bağlanabilir.
// Bunlar oyun mekaniği değil, sadece görünüm; büyüme çarpanları WeatherSystem/BalanceSettings'te (1. Kişi).
public class WeatherVisuals : MonoBehaviour
{
    [Tooltip("Boş bırakılırsa sahnedeki Directional Light otomatik bulunur.")]
    [SerializeField] private Light sun;

    [Tooltip("İsteğe bağlı: hazır bir yağmur parçacık sistemi. Boşsa ve Rain Material atanmışsa kod kendisi oluşturur.")]
    [SerializeField] private ParticleSystem rainParticles;

    [Header("Yağmur damlaları (kodla oluşturulur)")]
    [Tooltip("Damlaların malzemesi (URP Particles/Unlit). Boşsa yağmur damlası oluşturulmaz.")]
    [SerializeField] private Material rainMaterial;
    [Tooltip("Yağmurun yağacağı alanın merkezi (çiftliğin ortası).")]
    [SerializeField] private Vector3 rainCenter = new Vector3(12f, 14f, 12f);
    [Tooltip("Yağmur alanının genişliği (x ve z).")]
    [SerializeField] private float rainAreaSize = 40f;
    [Tooltip("Saniyede düşen damla sayısı.")]
    [SerializeField] private float dropsPerSecond = 800f;

    [Header("Işık renkleri")]
    [SerializeField] private Color sunnyColor = new Color(1f, 0.96f, 0.86f);
    [SerializeField] private Color rainyColor = new Color(0.62f, 0.68f, 0.78f);
    [SerializeField] private Color dryColor = new Color(1f, 0.84f, 0.58f);

    [Header("Işık parlaklığı")]
    [SerializeField] private float sunnyIntensity = 1.2f;
    [SerializeField] private float rainyIntensity = 0.6f;
    [SerializeField] private float dryIntensity = 1.4f;

    [Header("Ortam ışığı (gölgeli yerlerin rengi)")]
    [Tooltip("Kurak günde her yer sıcak, turuncumsu bir tona bürünsün.")]
    [SerializeField] private Color dryAmbient = new Color(0.86f, 0.68f, 0.48f);
    [Tooltip("Yağmurlu günde gölgeler serin ve koyu.")]
    [SerializeField] private Color rainyAmbient = new Color(0.45f, 0.5f, 0.6f);
    // Güneşli günde sahnenin kendi ortam rengi kullanılır (oyun başında okunur)

    [Tooltip("Renk geçişi kaç saniye sürsün.")]
    [SerializeField] private float fadeSeconds = 2f;

    private Color targetColor;
    private float targetIntensity;
    private Color sunnyAmbient;
    private Color targetAmbient;

    private void Awake()
    {
        // Sahnenin normal ortam rengi = güneşli gün
        sunnyAmbient = RenderSettings.ambientLight;
        targetAmbient = sunnyAmbient;

        if (sun == null) sun = FindDirectionalLight();
        if (sun != null)
        {
            targetColor = sun.color;
            targetIntensity = sun.intensity;
        }

        if (rainParticles == null && rainMaterial != null) rainParticles = CreateRain();
    }

    // Basit bir yağmur: çiftliğin üstündeki geniş, ince bir kutudan aşağı doğru hızlı düşen,
    // uzatılmış (çizgi gibi görünen) damlalar. Sadece görsel, oyun mantığını etkilemez.
    private ParticleSystem CreateRain()
    {
        GameObject go = new GameObject("RainParticles");
        go.transform.SetParent(transform, false);
        go.transform.position = rainCenter;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // parçacıklar aşağı doğru çıksın

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 1.2f;
        main.startSpeed = 16f;
        main.startSize = 0.05f;
        main.startColor = new Color(0.75f, 0.82f, 0.95f, 0.55f);
        main.maxParticles = 3000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = dropsPerSecond;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(rainAreaSize, rainAreaSize, 0.1f);

        ParticleSystemRenderer psRenderer = go.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Stretch; // damlalar çizgi gibi uzar
        psRenderer.lengthScale = 4f;
        psRenderer.sharedMaterial = rainMaterial;
        psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return ps;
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
                targetAmbient = rainyAmbient;
                // Yağmur sesi gün boyu döngüde çalar (bitince baştan başlar)
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLoop(SfxId.Rain);
                PlaySound(SfxId.Thunder);
                break;
            case WeatherType.Dry:
                targetColor = dryColor;
                targetIntensity = dryIntensity;
                targetAmbient = dryAmbient;
                break;
            default:
                targetColor = sunnyColor;
                targetIntensity = sunnyIntensity;
                targetAmbient = sunnyAmbient;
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
        float t0 = fadeSeconds > 0f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmbient, t0);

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
