using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

// 2. Kişi – Fragman çekimi için "yönetmen". Oyunun içinde kendi kendine oynayan kısa bir film çeker.
// Kullanım: Farm sahnesinde, Level 8+ bir kayıtla oyuna gir, Unity Recorder'ı başlat, F9'a bas.
// Arayüz gizlenir, kamera hazır çekimleri sırayla oynatır, karakterler rol yapar. Hiçbir şeye tıklamak gerekmez.
// Çekimlerin arasında yarım saniyelik siyah ekran var (kurguda kesmek kolay olsun). Bitince her şey eski haline döner.
// F9 tekrar basılırsa çekim yarıda kesilir.
// Sahneye bir şey eklemek gerekmez: oyun açılınca kendini oluşturur. Normal oyunda F9'a basılmadıkça hiçbir şey yapmaz.
public class TrailerDirector : MonoBehaviour
{
    public static bool IsRunning { get; private set; }

    const float BlackGap = 0.5f;   // çekimler arası siyah

    Camera cam;
    CameraController camController;
    Light sun;
    Behaviour weatherVisuals;
    readonly List<Canvas> hiddenCanvases = new List<Canvas>();
    readonly List<Behaviour> pausedGuides = new List<Behaviour>();
    Canvas blackCanvas;
    UnityEngine.UI.Image black;
    Coroutine film;
    readonly List<KeyValuePair<FarmPlot, PlotSaveData>> plotBackup = new List<KeyValuePair<FarmPlot, PlotSaveData>>();

    // Eski ayarlar (bitince geri konur)
    bool oldOrtho; float oldSize, oldFov; Vector3 oldPos; Quaternion oldRot; CameraClearFlags oldClear; Color oldBg;
    bool oldFog; FogMode oldFogMode; float oldFogStart, oldFogEnd; Color oldFogColor; Color oldAmbient;
    Color oldSunColor; float oldSunIntensity; Quaternion oldSunRot;

    static readonly BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    // Sadece Editor ve Development Build'de oluşur (DebugPanel gibi). Final build'de F9 hiçbir şey yapmaz.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
#endif
    static void Create()
    {
        if (FindAnyObjectByType<TrailerDirector>() != null) return;
        var go = new GameObject("TrailerDirector");
        DontDestroyOnLoad(go);
        go.AddComponent<TrailerDirector>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.f9Key.wasPressedThisFrame) return;
        if (IsRunning) Stop();
        else if (FindAnyObjectByType<GridManager>() != null && !MenuPanel.IsOpen) film = StartCoroutine(Film());
    }

    void LateUpdate()
    {
        if (!IsRunning) return;
        Time.timeScale = 1f;                                       // menü ya da Zesna oyunu durdurmasın
        if (TimeManager.Instance != null && TimeManager.Instance.TimeMultiplier != 1f) TimeManager.Instance.SetTimeMultiplier(1f);
    }

    // ================= Film =================
    IEnumerator Film()
    {
        Begin();
        Debug.Log("[Fragman] Başladı. Çekimler: 1 Gün doğumu, 2 Tarla, 3 Pazar, 4 Tren, 5 Helikopter, 6 Hırsız, 7 Final");

        yield return Shot1_Sunrise();
        yield return Gap();
        yield return Shot2_Crops();
        yield return Gap();
        yield return Shot3_Market();
        yield return Gap();
        yield return Shot4_Vehicle(FeatureId.TrainStation, 6.5f, 1.6f, 38f);
        yield return Gap();
        yield return Shot4_Vehicle(FeatureId.Helipad, 8f, 2.5f, 42f);
        yield return Gap();
        yield return Shot5_Thief();
        yield return Gap();
        yield return Shot6_Finale();

        yield return FadeBlack(1f, 0.6f);
        Debug.Log("[Fragman] Bitti.");
        Stop();
    }

    // 1) Gün doğumu: çiftliğin üstünden yavaşça süzülerek yaklaşma, ışık turuncudan beyaza
    IEnumerator Shot1_Sunrise()
    {
        Vector3 c = FarmCenter();
        SetSun(new Color(1f, 0.55f, 0.3f), 0.35f, 8f);
        yield return FadeBlack(0f, 0.6f);
        yield return Move(6f, t =>
        {
            Orbit(c, Mathf.Lerp(15f, 45f, t), Mathf.Lerp(28f, 36f, t), Mathf.Lerp(32f, 22f, t), 40f);
            SetSun(Color.Lerp(new Color(1f, 0.55f, 0.3f), new Color(1f, 0.95f, 0.85f), t), Mathf.Lerp(0.35f, 1.2f, t), Mathf.Lerp(8f, 45f, t));
        });
    }

    // 2) Tarla: alçak kamera, ekinler dalga dalga filizlenip sararıyor (hızlandırılmış çekim gibi)
    IEnumerator Shot2_Crops()
    {
        // Bütün parseller (kilitliler de) ekilir; çekim bitince hepsi eski haline döner (Stop)
        var plots = new List<FarmPlot>(FindObjectsByType<FarmPlot>(FindObjectsSortMode.None));
        plotBackup.Clear();
        foreach (var p in plots) plotBackup.Add(new KeyValuePair<FarmPlot, PlotSaveData>(p, p.GetSaveData()));
        var crops = SeedInventory.Instance != null ? SeedInventory.Instance.Crops : null;
        Vector3 c = plots.Count > 0 ? Average(plots) : FarmCenter();

        // Hepsi sürülmüş toprak olarak başlar
        foreach (var p in plots) { if (p.Growth != null) p.Growth.Clear(); p.SetState(PlotState.Plowed); }
        // Uzaklığa göre sırala: dalga kameraya yakın yerden yayılsın
        plots.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        yield return FadeBlack(0f, 0.25f);
        float shot = 6f, start = Time.time;
        int count = plots.Count;
        var stageOf = new int[count];
        while (Time.time - start < shot)
        {
            float t = (Time.time - start) / shot;
            Orbit(c, Mathf.Lerp(25f, 55f, t), 30f, 15f, 40f);

            float now = Time.time - start;
            for (int i = 0; i < count; i++)
            {
                // Her parsel biraz gecikmeyle başlar, her 0.9 saniyede bir aşama büyür
                float local = now - 0.4f - i * (2.2f / Mathf.Max(1, count));
                int stage = local < 0f ? -1 : Mathf.Min(3, (int)(local / 0.9f));   // 0 tohum, 1 filiz, 2 genç, 3 olgun
                if (stage >= 0 && stage + 1 > stageOf[i]) { Grow(plots[i], crops, i, stage); stageOf[i] = stage + 1; }
            }
            yield return null;
        }
    }

    void Grow(FarmPlot plot, IReadOnlyList<CropData> crops, int index, int stage)
    {
        if (plot.Growth == null || crops == null || crops.Count == 0) return;
        var crop = crops[(index / 3) % crops.Count];   // üçer parselde bir ekin değişsin
        if (stage >= 3) { plot.Growth.Restore(crop, CropStage.Mature, 0f, false); plot.SetState(PlotState.Ready); }
        else { plot.SetState(PlotState.Growing); plot.Growth.Restore(crop, (CropStage)stage, 0f, false); }
    }

    // 3) Pazar: köylüler tezgahta bekliyor, sırayla ürününü alıp sevinçle gidiyor
    IEnumerator Shot3_Market()
    {
        var stand = SalesStand.Instance;
        if (stand == null) yield break;
        if (!stand.IsOpen) stand.SetOpen(true, true);

        // Siyah ekranın arkasında üç köylü gelsin ve tezgaha yakın dursun
        var spawner = CustomerSpawner.Instance;
        var spawned = new List<Customer>();
        if (spawner != null)
        {
            var trySpawn = typeof(CustomerSpawner).GetMethod("TrySpawn", Any);
            for (int i = 0; i < 3 && trySpawn != null; i++) trySpawn.Invoke(spawner, null);
        }
        var standField = typeof(Customer).GetField("standPos", Any);
        var stateField = typeof(Customer).GetField("state", Any);
        foreach (var cu in FindObjectsByType<Customer>(FindObjectsSortMode.None))
        {
            if (stateField != null && stateField.GetValue(cu).ToString() == "Leaving") continue;   // giden köylüler kalsın
            spawned.Add(cu);
            if (standField == null) continue;
            Vector3 sp = (Vector3)standField.GetValue(cu);
            Vector3 from = cu.transform.position - sp; from.y = 0f;
            cu.transform.position = sp + (from.sqrMagnitude > 0.01f ? from.normalized * 0.6f : Vector3.zero);   // son birkaç adımı kalsın
        }

        Vector3 c = stand.transform.position;
        Vector3 crowd = c;
        if (spawned.Count > 0) { crowd = Vector3.zero; foreach (var cu in spawned) crowd += cu.transform.position; crowd /= spawned.Count; }
        Vector3 toCrowd = crowd - c; toCrowd.y = 0f;
        if (toCrowd.sqrMagnitude < 0.01f) toCrowd = Vector3.forward;
        toCrowd.Normalize();
        Vector3 perp = Vector3.Cross(Vector3.up, toCrowd);
        Vector3 mid = Vector3.Lerp(c, crowd, 0.55f) + Vector3.up * 0.9f;
        // Hangi yandan bakılırsa önü açıksa o yan
        Vector3 sideA = mid + (Quaternion.Euler(0f, 45f, 0f) * toCrowd) * 7.5f + Vector3.up * 3.2f;
        Vector3 sideB = mid + (Quaternion.Euler(0f, -45f, 0f) * toCrowd) * 7.5f + Vector3.up * 3.2f;
        Vector3 camBase = (Safe(mid, sideA) - sideA).sqrMagnitude <= (Safe(mid, sideB) - sideB).sqrMagnitude ? sideA : sideB;
        Vector3 slide = (camBase - mid); slide.y = 0f; slide = Vector3.Cross(Vector3.up, slide.normalized);
        yield return FadeBlack(0f, 0.25f);
        float shot = 6f, start = Time.time;
        int served = 0;
        while (Time.time - start < shot)
        {
            float t = (Time.time - start) / shot;
            Persp(40f);
            Vector3 pos = camBase + slide * Mathf.Lerp(-1f, 1f, t);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(mid - pos);
            float now = Time.time - start;
            if (served < spawned.Count && now > 1.6f + served * 1.1f)
            {
                var cu = spawned[served++];
                if (cu != null) { cu.Served(); if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.CashRegister); }
            }
            yield return null;
        }
    }

    // 4-5) Tren ve helikopter: alçaktan bakış, araç gelip duruyor
    IEnumerator Shot4_Vehicle(FeatureId feature, float sideDist, float camHeight, float fov)
    {
        OrderStation station = null;
        foreach (var s in FindObjectsByType<OrderStation>(FindObjectsSortMode.None)) if (s.Feature == feature) station = s;
        if (station == null) yield break;

        var vehicle = (GameObject)typeof(OrderStation).GetField("vehicle", Any)?.GetValue(station);
        var profile = (OrderProfile)typeof(OrderStation).GetField("profile", Any)?.GetValue(station);
        Vector3 rest = vehicle != null ? vehicle.transform.position : station.transform.position;
        Vector3 from = profile != null && vehicle != null && vehicle.transform.parent != null
            ? vehicle.transform.parent.TransformVector(profile.arriveFrom) : Vector3.left * 17f;
        Vector3 dir = from.sqrMagnitude > 0.01f ? from.normalized : Vector3.left;
        Vector3 dirH = new Vector3(dir.x, 0f, dir.z);               // helikopter yukarıdan iner: yatay yön yoksa
        if (dirH.sqrMagnitude < 0.04f) dirH = Vector3.forward;
        dirH.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, dirH).normalized;

        // Tren boşta değilse önce geri gönder, sonra baştan gelsin
        if (vehicle != null && vehicle.activeSelf)
        {
            vehicle.SetActive(false);
            var stateField = typeof(OrderStation).GetField("state", Any);
            if (stateField != null) stateField.SetValue(station, System.Enum.ToObject(stateField.FieldType, 0));   // Idle
        }
        typeof(OrderStation).GetMethod("StartArriving", Any)?.Invoke(station, null);

        yield return FadeBlack(0f, 0.25f);
        Vector3 look0 = rest + Vector3.up * 0.8f;
        Vector3 camA = rest + side * sideDist + dirH * 1.5f + Vector3.up * camHeight;
        Vector3 camB = rest - side * sideDist + dirH * 1.5f + Vector3.up * camHeight;
        Vector3 camPos = (Safe(look0, camA) - camA).sqrMagnitude <= (Safe(look0, camB) - camB).sqrMagnitude ? camA : camB;
        bool vertical = Mathf.Abs(dir.y) > 0.7f;
        float travel = profile != null ? profile.travelDuration : 3f;
        Vector3 lookA = vertical ? rest + Vector3.up * 3.5f : rest + dir * Mathf.Min(8f, from.magnitude * 0.6f) + Vector3.up * 0.8f;
        Vector3 lookB = vertical ? rest + Vector3.up * 0.6f : rest + dir * 2f + Vector3.up * 0.8f;
        yield return Move(travel + 0.8f, t =>
        {
            Persp(fov);
            Vector3 pos = Vector3.Lerp(camPos, camPos - dirH * 1.0f, t);
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(lookA, lookB, Mathf.SmoothStep(0f, 1f, t)) - pos);
        });
    }

    // 6) Hırsız sinsice depoya yaklaşıyor, köpek fark ediyor, yakalanınca kaçıyor
    IEnumerator Shot5_Thief()
    {
        var spawner = ThiefSpawner.Instance;
        if (spawner == null) yield break;
        foreach (var old in FindObjectsByType<Thief>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        typeof(ThiefSpawner).GetField("current", Any)?.SetValue(spawner, null);
        SetSun(new Color(1f, 0.93f, 0.8f), 1.1f, 40f);
        spawner.Spawn();
        Thief thief = FindAnyObjectByType<Thief>();
        if (thief == null) { Debug.LogWarning("[Fragman] Hırsız gelmedi (depo boş olabilir)."); yield break; }

        var store = FindAnyObjectByType<StorageUpgrade>();
        Vector3 storage = store != null ? store.transform.position : thief.transform.position;
        for (float w = 0f; w < 25f && thief != null; w += Time.deltaTime)
        {
            Vector3 d = storage - thief.transform.position; d.y = 0f;
            if (d.magnitude < 13f) break;
            yield return null;
        }
        if (thief == null) yield break;

        yield return FadeBlack(0f, 0.25f);
        float shot = 7f, start = Time.time;
        bool caught = false;
        // Kamera deponun hırsıza bakan tarafında, yüksekte: hırsız kameraya doğru sinsice gelir
        Vector3 app = thief.transform.position - storage; app.y = 0f; app.Normalize();
        Vector3 camPos = storage + app * 3f + Vector3.Cross(Vector3.up, app) * 5f + Vector3.up * 6.5f;
        Vector3 look = Vector3.Lerp(storage, thief.transform.position, 0.5f);
        while (Time.time - start < shot && thief != null)
        {
            float now = Time.time - start;
            if (!caught && now > 3.8f) { caught = true; thief.OnPrimaryClick(); }
            look = Vector3.Lerp(look, thief.transform.position, 1f - Mathf.Exp(-2.5f * Time.unscaledDeltaTime));
            Persp(42f);
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation(look + Vector3.up * 0.6f - camPos);
            yield return null;
        }
    }

    // 7) Final: kamera alçaktan yükselip bütün çiftliği gösteriyor
    IEnumerator Shot6_Finale()
    {
        Vector3 c = FarmCenter();
        SetSun(new Color(1f, 0.85f, 0.65f), 1.1f, 30f);
        yield return FadeBlack(0f, 0.25f);
        yield return Move(6f, t =>
        {
            float e = t * t * (3f - 2f * t);
            Orbit(c, Mathf.Lerp(80f, 40f, e), Mathf.Lerp(12f, 42f, e), Mathf.Lerp(10f, 30f, e), 40f);
            SetSun(Color.Lerp(new Color(1f, 0.85f, 0.65f), new Color(1f, 0.96f, 0.86f), t), 1.15f, Mathf.Lerp(30f, 50f, t));
        });
    }

    // ================= Yardımcılar =================
    IEnumerator Move(float seconds, System.Action<float> step)
    {
        float start = Time.time;
        while (Time.time - start < seconds)
        {
            step(Mathf.Clamp01((Time.time - start) / seconds));
            yield return null;
        }
        step(1f);
    }

    IEnumerator Gap() { yield return FadeBlack(1f, 0.15f); yield return new WaitForSeconds(BlackGap); }

    IEnumerator FadeBlack(float target, float seconds)
    {
        float from = black.color.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, target, t / seconds));
            yield return null;
        }
        black.color = new Color(0f, 0f, 0f, target);
    }

    // Hedefin etrafında küresel konum: yaw (yatay açı), pitch (yukarıdan bakış), uzaklık, görüş açısı
    void Orbit(Vector3 target, float yaw, float pitch, float distance, float fov)
    {
        Persp(fov);
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        cam.transform.position = target + rot * Vector3.back * distance;
        cam.transform.rotation = rot;
    }

    // Hedefle kamera arasında bina vs. varsa kamerayı onun önüne çeker (duvarın içine girmesin)
    static Vector3 Safe(Vector3 target, Vector3 want)
    {
        Vector3 d = want - target;
        float len = d.magnitude;
        if (len < 0.01f) return want;
        if (Physics.SphereCast(target, 0.35f, d / len, out RaycastHit hit, len, ~0, QueryTriggerInteraction.Ignore))
            return target + d / len * Mathf.Max(1.2f, hit.distance - 0.3f);
        return want;
    }

    void Place(Vector3 want, Vector3 look)
    {
        Vector3 pos = Safe(look, want);
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(look - pos);
    }

    void Persp(float fov)
    {
        cam.orthographic = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
    }

    void SetSun(Color color, float intensity, float elevation)
    {
        if (sun == null) return;
        sun.color = color;
        sun.intensity = intensity;
        sun.transform.rotation = Quaternion.Euler(elevation, oldSunRot.eulerAngles.y, 0f);
    }

    Vector3 FarmCenter()
    {
        var g = GridManager.Instance;
        return g != null ? g.CellToWorld(new Vector2Int(g.Width / 2, g.Height / 2)) : Vector3.zero;
    }

    static Vector3 Average(List<FarmPlot> plots)
    {
        Vector3 sum = Vector3.zero;
        foreach (var p in plots) sum += p.transform.position;
        return sum / plots.Count;
    }

    // ================= Başla / bitir =================
    void Begin()
    {
        IsRunning = true;
        cam = Camera.main;
        camController = FindAnyObjectByType<CameraController>();
        if (camController != null) camController.enabled = false;

        oldOrtho = cam.orthographic; oldSize = cam.orthographicSize; oldFov = cam.fieldOfView;
        oldPos = cam.transform.position; oldRot = cam.transform.rotation;
        oldClear = cam.clearFlags; oldBg = cam.backgroundColor;
        oldFog = RenderSettings.fog; oldFogMode = RenderSettings.fogMode; oldFogStart = RenderSettings.fogStartDistance;
        oldFogEnd = RenderSettings.fogEndDistance; oldFogColor = RenderSettings.fogColor; oldAmbient = RenderSettings.ambientLight;

        // Uzaklar sisle gökyüzü rengine karışsın (haritanın kenarı görünmesin)
        Color sky = new Color(0.62f, 0.80f, 0.95f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = sky;
        RenderSettings.fogStartDistance = 28f;
        RenderSettings.fogEndDistance = 75f;

        // Işığı hava sistemi değil biz yönetelim
        foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (b.GetType().Name == "WeatherVisuals") { weatherVisuals = b; b.enabled = false; }
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun != null) { oldSunColor = sun.color; oldSunIntensity = sun.intensity; oldSunRot = sun.transform.rotation; }

        // Zesna ve diğer rehberler araya girmesin
        foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (b.GetType().Name == "ZesnaGuide" && b.enabled) { pausedGuides.Add(b); b.enabled = false; }

        // Gün bitmesin: günün başına al
        if (TimeManager.Instance != null)
            typeof(TimeManager).GetField("dayTimer", Any)?.SetValue(TimeManager.Instance, TimeManager.Instance.DayLengthSeconds * 0.1f);

        // Bütün arayüzü gizle
        hiddenCanvases.Clear();
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.enabled) { hiddenCanvases.Add(c); c.enabled = false; }
        Cursor.visible = false;

        // Siyah perde (çekimler arası)
        var go = new GameObject("TrailerBlack");
        go.transform.SetParent(transform, false);
        blackCanvas = go.AddComponent<Canvas>();
        blackCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        blackCanvas.sortingOrder = 30000;
        black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        black.transform.SetParent(go.transform, false);
        var rt = black.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        black.color = Color.black;
        black.raycastTarget = true;
    }

    void Stop()
    {
        if (film != null) StopCoroutine(film);
        film = null;
        if (!IsRunning) return;
        IsRunning = false;

        if (cam != null)
        {
            cam.orthographic = oldOrtho; cam.orthographicSize = oldSize; cam.fieldOfView = oldFov;
            cam.transform.position = oldPos; cam.transform.rotation = oldRot;
            cam.clearFlags = oldClear; cam.backgroundColor = oldBg;
        }
        RenderSettings.fog = oldFog; RenderSettings.fogMode = oldFogMode; RenderSettings.fogStartDistance = oldFogStart;
        RenderSettings.fogEndDistance = oldFogEnd; RenderSettings.fogColor = oldFogColor; RenderSettings.ambientLight = oldAmbient;
        if (sun != null) { sun.color = oldSunColor; sun.intensity = oldSunIntensity; sun.transform.rotation = oldSunRot; }
        if (weatherVisuals != null) weatherVisuals.enabled = true;
        if (camController != null) camController.enabled = true;
        foreach (var b in pausedGuides) if (b != null) b.enabled = true;
        pausedGuides.Clear();
        foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        hiddenCanvases.Clear();
        foreach (var kv in plotBackup)                                   // tarla eski haline
        {
            if (kv.Key == null) continue;
            if (kv.Value.state == PlotState.Locked) { if (kv.Key.Growth != null) kv.Key.Growth.Clear(); kv.Key.SetState(PlotState.Locked); }
            else { kv.Key.SetState(PlotState.Empty); kv.Key.LoadSaveData(kv.Value); }
        }
        plotBackup.Clear();
        if (blackCanvas != null) Destroy(blackCanvas.gameObject);
        Cursor.visible = true;
    }
}
