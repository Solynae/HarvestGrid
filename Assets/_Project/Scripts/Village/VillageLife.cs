using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Köy görselini canlandırır (2. Kişi). Konumlar görsel üzerinde 0-1 arası (sol alt 0,0).
// Kendiliğinden olanlar: fıskiye damlaları ve halkaları, titreyen fenerler, kelebekler, düşen yapraklar,
// ışık tozları, kuşlar, bacadan duman, dönen fırıldak, sallanan bayraklar, kayan bulut gölgeleri.
// Tıklanınca olanlar: fıskiyeye dilek parası, çiçeklerden kaçan kelebekler, kuş evinden çıkan kuş.
// Çiftlikle bağlantılı: yağmurlu günde yağmur ve karartı, kurak günde sıcak ton, gün sonunda akşam rengi.
// VillagePanel bunu arka plan görseline ekler ve Init ile resimden kesilmiş parçaları (fırıldak, bayraklar) verir.
public class VillageLife : MonoBehaviour
{
    static Sprite soft, hard, ring;

    RectTransform area;
    RectTransform back, mid, tintLayer, lights, front, props; // çizim sırası: arkadan öne
    float t;

    class P
    {
        public RectTransform rt; public Image img;
        public Vector2 pos, vel; public float life, maxLife, size, spin, phase; public bool on;
    }

    class Fly { public RectTransform root; public Image wl, wr; public Vector2 pos, target, vel; public float phase, scatter; public Rect zone; }
    class Bird { public RectTransform root, wl, wr; public Vector2 pos, vel; public float phase; public bool on; }
    class Glow { public RectTransform rt; public Image img; public Vector2 pos; public float phase, size; }
    class Flag { public RectTransform rt; public Vector2 top, size; public float phase; }

    readonly List<P> sparks = new List<P>(), ripples = new List<P>(), leaves = new List<P>(), motes = new List<P>(),
                     smoke = new List<P>(), shadows = new List<P>(), rain = new List<P>();
    readonly List<Fly> flies = new List<Fly>();
    readonly List<Bird> birds = new List<Bird>();
    readonly List<Glow> glows = new List<Glow>();
    readonly List<Flag> flags = new List<Flag>();
    float sparkAcc, leafAcc, smokeAcc, birdTimer = 2f, birdHouseCooldown;
    RectTransform pinwheel, pinwheelPatch;
    float pinwheelAngle;
    Image tint;

    // ---------- Sahne düzenleri: her köy resmindeki yerler ----------
    public class Layout
    {
        public Vector2[] lanterns = new Vector2[0];
        public Vector2[] chimneys = new Vector2[0];
        public Rect[] flowerZones = new Rect[0];     // kelebeklerin dolaştığı yerler
        public Rect[] flowerClicks = new Rect[0];    // tıklanınca kelebekleri ürküten çiçekler
        public Rect[] leafTrees = new Rect[0];       // yaprak düşen ağaç tepeleri
        public bool fountain, pinwheelAndFlags, birdHouse;
        public Rect wellClick;                        // genişliği 0 ise kuyu yok
    }

    // Orta: meydan (fıskiye, Koleksiyoncu, Tohumcu, Süs Dükkanı)
    public static readonly Layout Center = new Layout
    {
        lanterns = new[] { new Vector2(0.075f, 0.60f), new Vector2(0.045f, 0.34f), new Vector2(0.41f, 0.65f), new Vector2(0.615f, 0.65f), new Vector2(0.76f, 0.60f) },
        chimneys = new[] { new Vector2(0.625f, 0.905f) },
        flowerZones = new[] { new Rect(0.10f, 0.42f, 0.23f, 0.14f), new Rect(0.38f, 0.48f, 0.27f, 0.12f), new Rect(0.72f, 0.36f, 0.26f, 0.16f) },
        flowerClicks = new[] { new Rect(0.10f, 0.42f, 0.11f, 0.07f), new Rect(0.38f, 0.49f, 0.07f, 0.07f), new Rect(0.555f, 0.47f, 0.10f, 0.09f), new Rect(0.72f, 0.40f, 0.09f, 0.11f), new Rect(0.86f, 0.36f, 0.12f, 0.13f) },
        leafTrees = new[] { new Rect(0f, 0.83f, 0.2f, 0.12f) },
        fountain = true, pinwheelAndFlags = true, birdHouse = true
    };

    // Sol: köy girişi ve ilan panosu
    public static readonly Layout Left = new Layout
    {
        lanterns = new[] { new Vector2(0.845f, 0.42f), new Vector2(0.877f, 0.67f), new Vector2(0.685f, 0.72f) },
        chimneys = new[] { new Vector2(0.615f, 0.93f) },
        flowerZones = new[] { new Rect(0.0f, 0.08f, 0.2f, 0.16f), new Rect(0.46f, 0.50f, 0.18f, 0.10f), new Rect(0.72f, 0.45f, 0.2f, 0.1f) },
        flowerClicks = new[] { new Rect(0.0f, 0.08f, 0.17f, 0.15f), new Rect(0.47f, 0.52f, 0.15f, 0.07f), new Rect(0.2f, 0.37f, 0.08f, 0.08f) },
        leafTrees = new[] { new Rect(0f, 0.8f, 0.25f, 0.18f), new Rect(0.8f, 0.9f, 0.15f, 0.1f) }
    };

    // Sağ: fırın, bank ve kuyu
    public static readonly Layout Right = new Layout
    {
        lanterns = new[] { new Vector2(0.145f, 0.62f), new Vector2(0.44f, 0.62f) },
        chimneys = new[] { new Vector2(0.14f, 0.97f) },
        flowerZones = new[] { new Rect(0.03f, 0.38f, 0.25f, 0.14f), new Rect(0.40f, 0.40f, 0.25f, 0.12f), new Rect(0.66f, 0.30f, 0.3f, 0.12f) },
        flowerClicks = new[] { new Rect(0.04f, 0.40f, 0.1f, 0.08f), new Rect(0.15f, 0.36f, 0.13f, 0.07f), new Rect(0.38f, 0.38f, 0.07f, 0.08f), new Rect(0.68f, 0.30f, 0.07f, 0.08f), new Rect(0.86f, 0.28f, 0.08f, 0.08f) },
        leafTrees = new[] { new Rect(0.38f, 0.72f, 0.42f, 0.26f) },
        wellClick = new Rect(0.71f, 0.33f, 0.23f, 0.40f)
    };

    Layout L = Center;

    static readonly Vector2 FountainTop = new Vector2(0.485f, 0.545f);
    const float BasinY = 0.38f;
    static readonly Vector2 PinwheelCenter = new Vector2(0.9492f, 0.5685f);
    const float PinwheelSize = 0.119f, PinwheelPatchSize = 0.1573f; // görsel yüksekliğine oranla
    static readonly Vector2 BirdHole = new Vector2(0.835f, 0.555f);

    // Bayrakların üst orta noktası ve boyu (görsel genişliği / yüksekliğine oranla)
    static readonly Vector2[] FlagTops =
    {
        new Vector2(0.8092f, 0.6876f), new Vector2(0.8328f, 0.6780f), new Vector2(0.8565f, 0.6759f),
        new Vector2(0.8911f, 0.6854f), new Vector2(0.9285f, 0.7056f)
    };
    static readonly Vector2[] FlagSizes =
    {
        new Vector2(0.0239f, 0.0627f), new Vector2(0.0221f, 0.0574f), new Vector2(0.0251f, 0.0595f),
        new Vector2(0.0275f, 0.0648f), new Vector2(0.0293f, 0.0691f)
    };
    static readonly Rect FountainClick = new Rect(0.37f, 0.33f, 0.23f, 0.23f);
    static readonly Rect BirdHouseClick = new Rect(0.812f, 0.50f, 0.048f, 0.10f);

    static readonly string[] WellLines =
    {
        "Kuyudan buz gibi su çektin. Oh be!",
        "Kovayı salladın... içinden bir kurbağa baktı!",
        "Kuyuya seslendin, yankı cevap verdi."
    };

    static readonly string[] Wishes =
    {
        "Dilek tuttun: bereketli bir hasat!",
        "Dilek tuttun: bugün bütün müşteriler gülümsesin!",
        "Dilek tuttun: yağmur tam zamanında gelsin.",
        "Dilek tuttun: kartların tamamlansın!",
        "Dilek tuttun: ambarın hep dolu olsun.",
        "Dilek tuttun: tren dolu dolu gitsin!"
    };

    // VillagePanel çağırır: hangi sahnenin efektlerinin kurulacağı ve resimden kesilmiş parçalar
    public void Init(Layout layout, Sprite pinwheelSprite, Sprite pinwheelBackground, Sprite[] flagSprites)
    {
        L = layout;
        Build();
        if (L.pinwheelAndFlags) AddPinwheelAndFlags(pinwheelSprite, pinwheelBackground, flagSprites);
    }

    void Build()
    {
        if (soft == null) CreateSprites();
        area = (RectTransform)transform;

        // Efekt katmanları (en altta, dükkan tabelalarının arkasında)
        var root = Layer("Life", area);
        root.SetAsFirstSibling();
        back = Layer("Back", root);        // bulut gölgeleri, fırıldak, bayraklar
        mid = Layer("Mid", root);          // fıskiye, duman, yapraklar, kelebekler, kuşlar
        tintLayer = Layer("Tint", root);   // yağmur / akşam rengi
        lights = Layer("Lights", root);    // fener ışıkları (karanlıkta da parlasın)
        front = Layer("Front", root);      // yağmur damlaları

        tint = MakeImage(null, Color.clear, tintLayer);
        Stretch(tint.rectTransform);

        foreach (var l in L.lanterns)
        {
            var img = MakeImage(soft, new Color(1f, 0.78f, 0.4f, 0f), lights);
            glows.Add(new Glow { rt = img.rectTransform, img = img, pos = l, phase = Random.value * 100f, size = 0.12f });
        }

        for (int i = 0; i < 3; i++)
        {
            var s = MakeParticle(soft, back);
            s.on = true; s.img.enabled = true;
            s.pos = new Vector2(Random.Range(-0.2f, 1.2f), Random.Range(0.05f, 0.35f));
            s.vel = new Vector2(Random.Range(0.008f, 0.014f), 0f);
            shadows.Add(s);
        }

        for (int i = 0; i < 70; i++) sparks.Add(MakeParticle(hard, mid));
        for (int i = 0; i < 12; i++) ripples.Add(MakeParticle(ring, mid));
        for (int i = 0; i < 10; i++) leaves.Add(MakeParticle(hard, mid));
        for (int i = 0; i < 20; i++) smoke.Add(MakeParticle(soft, mid));
        for (int i = 0; i < 24; i++)
        {
            var m = MakeParticle(soft, mid);
            m.on = true; m.img.enabled = true;
            m.pos = new Vector2(Random.value, Random.Range(0.15f, 0.95f));
            m.phase = Random.value * 10f;
            m.size = Random.Range(0.006f, 0.012f);
            motes.Add(m);
        }
        for (int i = 0; i < 120; i++) rain.Add(MakeParticle(hard, front));

        Color[] wingColors = { new Color(1f, 0.85f, 0.3f), new Color(1f, 1f, 1f), new Color(0.55f, 0.75f, 1f), new Color(1f, 0.6f, 0.75f) };
        for (int i = 0; i < 6; i++)
        {
            var r = NewRect("Butterfly", mid);
            var c = wingColors[i % wingColors.Length];
            var wl = MakeImage(hard, c, r); var wr = MakeImage(hard, c, r);
            if (L.flowerZones.Length == 0) break;
            Rect z = L.flowerZones[i % L.flowerZones.Length];
            var f = new Fly { root = r, wl = wl, wr = wr, zone = z, phase = Random.value * 10f };
            f.pos = RandomIn(z); f.target = RandomIn(z);
            flies.Add(f);
        }

        for (int i = 0; i < 4; i++)
        {
            var r = NewRect("Bird", mid);
            var col = new Color(0.25f, 0.2f, 0.18f, 0.85f);
            var wl = MakeImage(hard, col, r).rectTransform; wl.pivot = new Vector2(1f, 0.5f);
            var wr = MakeImage(hard, col, r).rectTransform; wr.pivot = new Vector2(0f, 0.5f);
            r.gameObject.SetActive(false);
            birds.Add(new Bird { root = r, wl = wl, wr = wr });
        }

        // Tıklanabilir yerler: VillagePanel dükkanları ekledikten sonra BringPropsToFront ile en üste alınır
        props = Layer("Props", area);
        if (L.fountain) AddClick("Fountain", FountainClick, MakeWish);
        if (L.birdHouse) AddClick("BirdHouse", BirdHouseClick, BirdFromHouse);
        if (L.wellClick.width > 0f) AddClick("Well", L.wellClick, () => GameEvents.RaiseToast(WellLines[Random.Range(0, WellLines.Length)]));
        foreach (var r in L.flowerClicks)
        {
            Rect rect = r;
            AddClick("Flowers", rect, () => ScareButterflies(rect.center));
        }
    }

    // Resimden kesilmiş parçalar (VillagePanel'in Inspector'ından gelir). Boş bırakılırsa o efekt atlanır.
    void AddPinwheelAndFlags(Sprite pinwheelSprite, Sprite pinwheelBackground, Sprite[] flagSprites)
    {
        if (pinwheelSprite != null)
        {
            if (pinwheelBackground != null) pinwheelPatch = MakeImage(pinwheelBackground, Color.white, back).rectTransform;
            pinwheel = MakeImage(pinwheelSprite, Color.white, back).rectTransform;
        }
        if (flagSprites != null)
            for (int i = 0; i < flagSprites.Length && i < FlagTops.Length; i++)
            {
                if (flagSprites[i] == null) continue;
                var img = MakeImage(flagSprites[i], Color.white, back);
                img.rectTransform.pivot = new Vector2(0.5f, 1f); // üstten asılı
                flags.Add(new Flag { rt = img.rectTransform, top = FlagTops[i], size = FlagSizes[i], phase = i * 0.8f });
            }
    }

    public void BringPropsToFront() => props.SetAsLastSibling();

    // Kaydırma sırasında sadece görünen sahneler çalışsın
    public void SetActiveScene(bool active) => enabled = active;

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        t += dt;
        if (area == null) return;
        float W = area.rect.width, H = area.rect.height;
        if (H <= 1f) return;

        bool rainy = WeatherSystem.Instance != null && WeatherSystem.Instance.Today == WeatherType.Rainy;
        bool dry = WeatherSystem.Instance != null && WeatherSystem.Instance.Today == WeatherType.Dry;
        float evening = TimeManager.Instance != null ? Mathf.InverseLerp(0.7f, 1f, TimeManager.Instance.DayProgress) : 0f;

        UpdateTint(rainy, dry, evening, dt);
        UpdateGlows(H, rainy, evening);
        UpdateShadows(dt, W, H, rainy);
        UpdatePinwheel(dt, H);
        UpdateFlags(W, H);
        if (L.fountain) UpdateFountain(dt, H);
        UpdateSmoke(dt, H);
        UpdateLeaves(dt, H);
        UpdateMotes(dt, H, rainy);
        UpdateButterflies(dt, H, rainy);
        UpdateBirds(dt, H, rainy);
        UpdateRain(dt, H, rainy);
    }

    // ---------- Renk: yağmur, kuraklık, akşam ----------
    void UpdateTint(bool rainy, bool dry, float evening, float dt)
    {
        Color target = Color.clear;
        if (rainy) target = new Color(0.18f, 0.22f, 0.32f, 0.32f);
        else if (dry) target = new Color(1f, 0.75f, 0.4f, 0.08f);
        if (evening > 0f)
        {
            var dusk = new Color(0.95f, 0.45f, 0.2f, 0.2f * evening);
            target = target.a > 0f ? Color.Lerp(target, dusk, evening * 0.5f) : dusk;
        }
        tint.color = Color.Lerp(tint.color, target, dt * 2f);
    }

    void UpdateGlows(float H, bool rainy, float evening)
    {
        float strength = 0.4f + (rainy ? 0.2f : 0f) + 0.35f * evening; // karanlıkta fenerler daha parlak
        foreach (var g in glows)
        {
            float flicker = 0.75f + 0.25f * Mathf.PerlinNoise(t * 3f, g.phase);
            var c = g.img.color; c.a = strength * flicker; g.img.color = c;
            float s = g.size * H * (0.95f + 0.1f * flicker) * (1f + 0.3f * evening);
            Put(g.rt, g.pos, s, s);
        }
    }

    // ---------- Bulut gölgeleri ----------
    void UpdateShadows(float dt, float W, float H, bool rainy)
    {
        foreach (var s in shadows)
        {
            s.pos += s.vel * dt;
            if (s.pos.x > 1.35f) s.pos = new Vector2(-0.35f, Random.Range(0.05f, 0.35f));
            s.img.color = new Color(0.1f, 0.08f, 0.15f, rainy ? 0f : 0.13f);
            Put(s.rt, s.pos, W * 0.5f, H * 0.22f);
        }
    }

    // ---------- Fırıldak ----------
    void UpdatePinwheel(float dt, float H)
    {
        if (pinwheel == null) return;
        float speed = 70f + 110f * Mathf.PerlinNoise(t * 0.3f, 3.7f); // rüzgâr bazen artar
        pinwheelAngle -= speed * dt;
        Put(pinwheel, PinwheelCenter, PinwheelSize * H, PinwheelSize * H);
        pinwheel.localEulerAngles = new Vector3(0f, 0f, pinwheelAngle);
        if (pinwheelPatch != null) Put(pinwheelPatch, PinwheelCenter, PinwheelPatchSize * H, PinwheelPatchSize * H);
    }

    // ---------- Bayraklar ----------
    void UpdateFlags(float W, float H)
    {
        float gust = Mathf.PerlinNoise(t * 0.4f, 1.3f);
        foreach (var f in flags)
        {
            Put(f.rt, f.top, f.size.x * W, f.size.y * H);
            float angle = Mathf.Sin(t * 2.2f + f.phase) * (2f + 3f * gust);
            f.rt.localEulerAngles = new Vector3(0f, 0f, angle);
        }
    }

    // ---------- Fıskiye ----------
    void UpdateFountain(float dt, float H)
    {
        sparkAcc += dt * 40f;
        while (sparkAcc >= 1f)
        {
            sparkAcc -= 1f;
            SpawnSpark(new Vector2(Random.Range(-0.07f, 0.07f), Random.Range(0.02f, 0.09f)));
        }

        foreach (var s in sparks)
        {
            if (!s.on) continue;
            s.vel.y -= 0.38f * dt;
            s.pos += s.vel * dt;
            s.life -= dt;
            if (s.pos.y < BasinY || s.life <= 0f)
            {
                Off(s);
                if (Random.value < 0.25f) SpawnRipple(s.pos.x);
                continue;
            }
            s.img.color = new Color(0.85f, 0.95f, 1f, 0.85f * Mathf.Clamp01(s.life * 3f));
            Put(s.rt, s.pos, s.size * H, s.size * H);
        }

        foreach (var r in ripples)
        {
            if (!r.on) continue;
            r.life -= dt;
            if (r.life <= 0f) { Off(r); continue; }
            float k = 1f - r.life / r.maxLife;
            float w = Mathf.Lerp(0.01f, 0.07f, k) * H;
            r.img.color = new Color(1f, 1f, 1f, 0.55f * (1f - k));
            Put(r.rt, r.pos, w, w * 0.3f);
        }
    }

    void SpawnSpark(Vector2 vel)
    {
        var s = Take(sparks);
        if (s == null) return;
        s.pos = FountainTop + new Vector2(Random.Range(-0.012f, 0.012f), Random.Range(0f, 0.012f));
        s.vel = vel;
        s.size = Random.Range(0.004f, 0.009f);
        s.life = s.maxLife = 1.6f;
    }

    void SpawnRipple(float x)
    {
        var r = Take(ripples);
        if (r == null) return;
        r.pos = new Vector2(Mathf.Clamp(x, 0.39f, 0.58f), BasinY + Random.Range(-0.008f, 0.012f));
        r.life = r.maxLife = 1.2f;
    }

    // ---------- Bacadan duman ----------
    void UpdateSmoke(float dt, float H)
    {
        smokeAcc += dt;
        if (smokeAcc > 0.35f && L.chimneys.Length > 0)
        {
            smokeAcc = 0f;
            var s = Take(smoke);
            if (s != null)
            {
                s.pos = L.chimneys[Random.Range(0, L.chimneys.Length)] + new Vector2(Random.Range(-0.005f, 0.005f), 0f);
                s.vel = new Vector2(Random.Range(0.008f, 0.02f), Random.Range(0.035f, 0.05f));
                s.life = s.maxLife = Random.Range(3.5f, 5f);
                s.phase = Random.value * 10f;
            }
        }

        foreach (var s in smoke)
        {
            if (!s.on) continue;
            s.life -= dt;
            if (s.life <= 0f) { Off(s); continue; }
            float k = 1f - s.life / s.maxLife;            // 0 = yeni çıktı, 1 = kayboldu
            s.pos += (s.vel + new Vector2(Mathf.Sin(t + s.phase) * 0.004f, 0f)) * dt;
            float size = Mathf.Lerp(0.025f, 0.09f, k) * H;
            s.img.color = new Color(0.88f, 0.88f, 0.9f, 0.4f * Mathf.Clamp01(k * 5f) * (1f - k));
            Put(s.rt, s.pos, size, size);
        }
    }

    // ---------- Yapraklar (sol üstteki ağaçtan) ----------
    void UpdateLeaves(float dt, float H)
    {
        leafAcc += dt * 0.5f;
        if (leafAcc >= 1f && L.leafTrees.Length > 0)
        {
            leafAcc = 0f;
            var l = Take(leaves);
            if (l != null)
            {
                l.pos = RandomIn(L.leafTrees[Random.Range(0, L.leafTrees.Length)]);
                l.vel = new Vector2(Random.Range(0.006f, 0.02f), -Random.Range(0.03f, 0.05f));
                l.spin = Random.Range(-120f, 120f);
                l.phase = Random.value * 10f;
                l.size = Random.Range(0.012f, 0.018f);
                l.life = l.maxLife = 14f;
                l.img.color = Color.Lerp(new Color(0.55f, 0.75f, 0.25f), new Color(0.95f, 0.75f, 0.25f), Random.value);
            }
        }

        foreach (var l in leaves)
        {
            if (!l.on) continue;
            l.life -= dt;
            l.pos += l.vel * dt + new Vector2(Mathf.Sin(t * 2f + l.phase) * 0.02f * dt, 0f);
            if (l.pos.y < 0.12f || l.life <= 0f) { Off(l); continue; }
            var c = l.img.color; c.a = Mathf.Clamp01(l.life); l.img.color = c;
            Put(l.rt, l.pos, l.size * H, l.size * H * 0.55f);
            l.rt.localEulerAngles = new Vector3(0f, 0f, t * l.spin + l.phase * 30f);
        }
    }

    // ---------- Havada süzülen ışık tozları ----------
    void UpdateMotes(float dt, float H, bool rainy)
    {
        foreach (var m in motes)
        {
            m.pos.y += 0.006f * dt;
            m.pos.x += Mathf.Sin(t * 0.3f + m.phase) * 0.004f * dt;
            if (m.pos.y > 0.95f) m.pos = new Vector2(Random.value, 0.15f);
            float a = rainy ? 0f : 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 1.5f + m.phase));
            m.img.color = new Color(1f, 0.92f, 0.6f, a);
            Put(m.rt, m.pos, m.size * H, m.size * H);
        }
    }

    // ---------- Kelebekler ----------
    void UpdateButterflies(float dt, float H, bool rainy)
    {
        foreach (var f in flies)
        {
            f.root.gameObject.SetActive(!rainy); // yağmurda saklanırlar
            if (rainy) continue;
            f.phase += dt;

            Vector2 d = f.target - f.pos;
            if (f.scatter > 0f)
            {
                // Ürktü: hızla uzaklaşır, sonra çiçeklerine geri döner
                f.scatter -= dt;
                f.pos += f.vel * dt;
                f.vel *= 1f - dt * 0.6f;
                if (f.scatter <= 0f) f.target = RandomIn(f.zone);
            }
            else
            {
                if (d.magnitude < 0.01f) f.target = RandomIn(f.zone);
                f.pos += d.normalized * (f.zone.Contains(f.pos) ? 0.05f : 0.12f) * dt;
            }

            Vector2 p = f.pos + new Vector2(0f, Mathf.Sin(f.phase * 4f) * 0.01f);
            float s = 0.014f * H;
            Put(f.root, p, s * 2f, s * 1.4f);
            f.wl.rectTransform.anchoredPosition = new Vector2(-s * 0.45f, 0f);
            f.wr.rectTransform.anchoredPosition = new Vector2(s * 0.45f, 0f);
            f.wl.rectTransform.sizeDelta = f.wr.rectTransform.sizeDelta = new Vector2(s, s * 1.3f);

            float flapSpeed = f.scatter > 0f ? 28f : 16f;
            float flap = 0.2f + 0.8f * Mathf.Abs(Mathf.Sin(f.phase * flapSpeed));
            float dir = f.scatter > 0f ? Mathf.Sign(f.vel.x) : Mathf.Sign(d.x);
            f.root.localScale = new Vector3(flap * (dir < 0f ? -1f : 1f), 1f, 1f);
        }
    }

    void ScareButterflies(Vector2 from)
    {
        foreach (var f in flies)
        {
            if (Vector2.Distance(f.pos, from) > 0.25f) continue;
            Vector2 away = (f.pos - from);
            if (away.sqrMagnitude < 0.0001f) away = Random.insideUnitCircle;
            f.vel = (away.normalized + Vector2.up * 1.2f).normalized * Random.Range(0.25f, 0.35f);
            f.scatter = Random.Range(1.5f, 2.5f);
        }
    }

    // ---------- Kuşlar ----------
    void UpdateBirds(float dt, float H, bool rainy)
    {
        birdTimer -= dt;
        birdHouseCooldown -= dt;
        if (birdTimer <= 0f)
        {
            birdTimer = Random.Range(6f, 12f);
            if (!rainy)
            {
                float y = Random.Range(0.86f, 0.95f);
                int count = Random.Range(1, 4);
                for (int i = 0; i < count; i++)
                    LaunchBird(new Vector2(-0.05f - i * 0.04f, y + Random.Range(-0.02f, 0.02f)),
                               new Vector2(Random.Range(0.06f, 0.09f), 0f));
            }
        }

        foreach (var b in birds)
        {
            if (!b.on) continue;
            b.phase += dt;
            b.pos += b.vel * dt + new Vector2(0f, Mathf.Sin(b.phase * 1.5f) * 0.004f * dt);
            if (b.pos.x > 1.05f || b.pos.y > 1.05f) { b.on = false; b.root.gameObject.SetActive(false); continue; }

            float s = 0.014f * H;
            Put(b.root, b.pos, s, s);
            b.wl.sizeDelta = b.wr.sizeDelta = new Vector2(s * 1.3f, s * 0.28f);
            b.wl.anchoredPosition = b.wr.anchoredPosition = Vector2.zero;
            float flap = 22f + 18f * Mathf.Sin(b.phase * 9f);
            b.wl.localEulerAngles = new Vector3(0f, 0f, -flap);
            b.wr.localEulerAngles = new Vector3(0f, 0f, flap);
        }
    }

    bool LaunchBird(Vector2 from, Vector2 vel)
    {
        foreach (var b in birds)
        {
            if (b.on) continue;
            b.on = true;
            b.root.gameObject.SetActive(true);
            b.pos = from; b.vel = vel; b.phase = Random.value * 10f;
            return true;
        }
        return false;
    }

    void BirdFromHouse()
    {
        if (birdHouseCooldown > 0f) return;
        if (LaunchBird(BirdHole, new Vector2(Random.Range(0.06f, 0.1f), Random.Range(0.1f, 0.14f))))
            birdHouseCooldown = 2f;
    }

    // ---------- Fıskiyeye dilek ----------
    void MakeWish()
    {
        var eco = EconomyManager.Instance;
        if (eco != null && !eco.TrySpend(1))
        {
            GameEvents.RaiseToast("Dilek tutmak için 1 coin gerekli.");
            return;
        }
        for (int i = 0; i < 25; i++) SpawnSpark(new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(0.12f, 0.22f)));
        for (int i = 0; i < 3; i++) SpawnRipple(Random.Range(0.42f, 0.55f));
        GameEvents.RaiseToast(Wishes[Random.Range(0, Wishes.Length)] + " (-1 coin)");
    }

    // ---------- Yağmur ----------
    void UpdateRain(float dt, float H, bool rainy)
    {
        foreach (var r in rain)
        {
            if (!rainy)
            {
                if (r.on) Off(r);
                continue;
            }
            if (!r.on)
            {
                r.on = true; r.img.enabled = true;
                r.pos = new Vector2(Random.Range(-0.1f, 1.1f), Random.Range(0f, 1.2f));
                r.vel = new Vector2(-0.12f, -Random.Range(1.1f, 1.5f));
            }
            r.pos += r.vel * dt;
            if (r.pos.y < -0.05f) r.pos = new Vector2(Random.Range(-0.1f, 1.1f), 1.05f);
            r.img.color = new Color(0.8f, 0.85f, 1f, 0.35f);
            Put(r.rt, r.pos, 0.0025f * H, 0.045f * H);
            r.rt.localEulerAngles = new Vector3(0f, 0f, -6f);
        }
    }

    // ---------- Yardımcılar ----------
    static RectTransform Layer(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Stretch(rt);
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static Image MakeImage(Sprite sprite, Color color, Transform parent)
    {
        var go = new GameObject("fx", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false; // tıklamaları engellemesin
        return img;
    }

    static P MakeParticle(Sprite sprite, Transform parent)
    {
        var img = MakeImage(sprite, Color.clear, parent);
        img.enabled = false;
        return new P { rt = img.rectTransform, img = img };
    }

    // Görünmez tıklama alanı
    void AddClick(string name, Rect r, UnityEngine.Events.UnityAction onClick)
    {
        var img = MakeImage(null, new Color(1f, 1f, 1f, 0f), props);
        img.name = name;
        img.raycastTarget = true;
        img.rectTransform.anchorMin = r.min;
        img.rectTransform.anchorMax = r.max;
        img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
        img.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
    }

    static P Take(List<P> pool)
    {
        foreach (var p in pool)
            if (!p.on) { p.on = true; p.img.enabled = true; return p; }
        return null;
    }

    static void Off(P p) { p.on = false; p.img.enabled = false; }

    static void Put(RectTransform rt, Vector2 normalized, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = normalized;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(w, h);
    }

    static Vector2 RandomIn(Rect r) => new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));

    // Yumuşak nokta, keskin daire ve halka şekilleri koddan üretilir
    static void CreateSprites()
    {
        soft = MakeSprite(64, d => d < 1f ? (1f - d) * (1f - d) : 0f);
        hard = MakeSprite(64, d => Mathf.Clamp01((1f - d) * 32f));
        ring = MakeSprite(64, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.12f));
    }

    static Sprite MakeSprite(int n, System.Func<float, float> alpha)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(alpha(Mathf.Sqrt(dx * dx + dy * dy)));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }
}
