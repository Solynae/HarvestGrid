using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Balıkçı Fatma Teyze'nin sahili (2. Kişi). BalanceSettings.fisherLevel'de açılır, köyün sol sahnesindeki "Sahil" yolundan gidilir.
// İki sahne var: solda Fatma'nın evi, sağda iskele. Aralarında sağa doğru yürüyormuş gibi kayılır (adım sesi, hafif sallanma).
// İskelede olta: "Olta at" → şamandıra suda bekler → batınca zamanında "Çek!" (Boşluk ya da tıklama). Geç kalırsan balık kaçar.
// Her 5 balıktan 2'si oyuncuya verilir, +40 itibar (sayılar BalanceSettings'te). Balık tezgâhta müşterilere satılır.
// VillagePanel bu bileşeni kendi objesine ekler ve resimleri/sesleri verir (Init).
public class FisherPanel : MonoBehaviour
{
    public static FisherPanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static bool IsUnlocked =>
        ProgressionManager.Instance != null && BalanceSettings.Instance != null &&
        ProgressionManager.Instance.Level >= BalanceSettings.Instance.fisherLevel;

    // VillagePanel'den gelen
    Sprite houseSprite, beachSprite, beachFadeSprite, boatSprite;
    AudioClip wavesClip, splashClip, stepsClip;

    // Ayarlar
    const float Overlap = 0.18f;                         // iki resim birbirine bu kadar biner (sahil resminin sol kenarı eriyerek)
    static readonly Vector2 BobberSpot = new Vector2(0.47f, 0.45f); // sahil resminde şamandıranın durduğu yer (0-1)
    const float WalkTime = 1.4f;
    const float WavesVolume = 0.25f;                     // dalga sesi (arkada hafifçe)
    const float BiteWindow = 0.9f;                       // şamandıra batınca çekmek için süre
    static readonly Vector2 WaitRange = new Vector2(1.5f, 4.5f);

    GameObject root;
    RectTransform view, strip, housePage, beachPage, beachFadePage;
    CanvasGroup beachGroup, beachFadeGroup, fishingGroup;
    float pos, target;            // 0 ev, 1 sahil
    bool walking, transitioning;
    AudioSource waves, sfx, steps;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        waves = gameObject.AddComponent<AudioSource>(); waves.loop = true; waves.playOnAwake = false;
        sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false;
        steps = gameObject.AddComponent<AudioSource>(); steps.playOnAwake = false; steps.loop = true;
    }

    void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; } }
    void OnEnable() => GameEvents.OnToast += ShowMessage;
    void OnDisable() => GameEvents.OnToast -= ShowMessage;

    public void Init(Sprite house, Sprite beach, Sprite beachFade, Sprite boat, AudioClip wavesSound, AudioClip splashSound, AudioClip stepsSound)
    {
        houseSprite = house; beachSprite = beach; beachFadeSprite = beachFade; boatSprite = boat;
        wavesClip = wavesSound; splashClip = splashSound; stepsClip = stepsSound;
        if (wavesClip != null) wavesClip.LoadAudioData();
    }

    // ---------- Aç / kapa ----------
    public void Open()
    {
        if (IsOpen || transitioning || UIRoot.Instance == null || houseSprite == null || beachSprite == null) return;
        StartCoroutine(Travel(true));
    }

    public void Close()
    {
        if (!IsOpen || transitioning || ZesnaGuide.IsShowing) return;
        StartCoroutine(Travel(false));
    }

    IEnumerator Travel(bool open)
    {
        transitioning = true;
        var curtain = UIFactory.CreatePanel("FisherCurtain", UIRoot.Instance.MenuLayer, new Color(0f, 0f, 0f, 0f));
        UIFactory.Stretch(curtain.rectTransform);
        curtain.transform.SetAsLastSibling();
        StartSteps();

        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { curtain.color = new Color(0f, 0f, 0f, t / 0.4f); yield return null; }
        curtain.color = Color.black;

        float vol = GameSettings.Current.sfxVolume;
        if (open)
        {
            IsOpen = true;
            Build();
            curtain.transform.SetAsLastSibling();
            VillagePanel.Instance?.SetAmbienceMuted(true);
            if (wavesClip != null) { waves.clip = wavesClip; waves.volume = 0f; waves.Play(); }
        }
        else
        {
            IsOpen = false;
            if (root != null) Destroy(root);
            root = null;
            waves.Stop();
            VillagePanel.Instance?.SetAmbienceMuted(false);
        }

        yield return new WaitForSecondsRealtime(0.5f);
        StopSteps();

        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            curtain.color = new Color(0f, 0f, 0f, 1f - t / 0.4f);
            if (open) waves.volume = Mathf.Lerp(0f, WavesVolume * vol, t / 0.4f);
            yield return null;
        }
        if (open) waves.volume = WavesVolume * vol;
        Destroy(curtain.gameObject);
        transitioning = false;
        if (open) ZesnaGuide.Instance?.OnFisherOpened(); // ilk gelişte Fatma Teyze kendini tanıtır
    }

    void StartSteps()
    {
        if (stepsClip == null) return;
        steps.clip = stepsClip;
        steps.volume = 0.6f * GameSettings.Current.sfxVolume;
        steps.time = Random.Range(0f, Mathf.Max(0f, stepsClip.length - 2f));
        steps.Play();
    }

    void StopSteps() => steps.Stop();

    // ---------- Sahne ----------
    void Build()
    {
        var black = UIFactory.CreatePanel("Fisher", UIRoot.Instance.MenuLayer, Color.black);
        UIFactory.Stretch(black.rectTransform);
        root = black.gameObject;

        view = UIFactory.CreateRect("View", black.transform);
        UIFactory.Stretch(view);
        strip = UIFactory.CreateRect("Strip", view);
        strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0.5f);
        strip.pivot = new Vector2(0.5f, 0.5f);

        housePage = Page("House", houseSprite, out _);
        beachFadePage = Page("BeachFade", beachFadeSprite != null ? beachFadeSprite : beachSprite, out beachFadeGroup);
        beachPage = Page("Beach", beachSprite, out beachGroup);

        // Ev: Fatma Teyze'nin kapısı, köye dönüş ve sahile giden yol
        var vp = VillagePanel.Instance;
        if (vp != null)
        {
            vp.AddHotspot(housePage, new Rect(0.24f, 0.33f, 0.10f, 0.34f), "Fatma Teyze", () => ZesnaGuide.Instance?.TalkToFatma());
            vp.AddHotspot(housePage, new Rect(0.00f, 0.25f, 0.07f, 0.25f), "Köye dön (V)", Close);
            vp.AddHotspot(housePage, new Rect(0.90f, 0.28f, 0.10f, 0.25f), "İskele", () => WalkTo(1f));
            vp.AddHotspot(beachPage, new Rect(0.00f, 0.25f, 0.08f, 0.25f), "Eve dön", () => WalkTo(0f));
        }

        BuildLife();
        BuildFishing();
        pos = target = 0f;
        Layout();
    }

    RectTransform Page(string name, Sprite sprite, out CanvasGroup group)
    {
        var img = UIFactory.CreatePanel(name, strip, Color.white);
        img.sprite = sprite;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        group = img.gameObject.AddComponent<CanvasGroup>();
        return rt;
    }

    // Resimler ekranı en-boy oranı bozulmadan kaplar; sahil, evin sağına (biraz binerek) dizilir
    void Layout()
    {
        if (view == null) return;
        float W = view.rect.width, H = view.rect.height;
        float aspect = houseSprite.rect.width / houseSprite.rect.height;
        float w = W / H > aspect ? H * aspect : W, h = w / aspect;
        float step = w * (1f - Overlap);

        foreach (var p in new[] { housePage, beachPage, beachFadePage }) p.sizeDelta = new Vector2(w, h);
        housePage.anchoredPosition = Vector2.zero;
        beachPage.anchoredPosition = beachFadePage.anchoredPosition = new Vector2(step, 0f);

        // Yürüyüş: adım adım hafif iniş çıkış ve çok hafif öne yakınlaşma
        float k = walking ? Mathf.Sin(pos * Mathf.PI) : 0f;
        float bob = walking ? Mathf.Abs(Mathf.Sin(pos * Mathf.PI * 5f)) * 7f * k : 0f;
        strip.anchoredPosition = new Vector2(-pos * step, -bob);
        strip.localScale = Vector3.one * (1f + 0.035f * k);

        // Geçişte sahilin kenarı eriyerek evin üstüne biner; vardığında tam resim görünür (ekran temiz kalır)
        beachFadeGroup.alpha = pos > 0.001f ? 1f : 0f;
        beachGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, pos));
        beachGroup.blocksRaycasts = pos > 0.99f;
        beachFadeGroup.blocksRaycasts = false;
        if (fishingGroup != null) { fishingGroup.alpha = beachGroup.alpha; fishingGroup.blocksRaycasts = pos > 0.99f; }
    }

    void WalkTo(float t)
    {
        if (walking || transitioning || Mathf.Approximately(t, target)) return;
        if (t < 0.5f && state != FishState.Idle) return;   // olta suyadayken yürünmez
        target = t;
        StartCoroutine(Walk());
    }

    // ZesnaGuide (Fatma'nın konuşması) çağırır: 0 ev, 1 iskele
    public void ShowScene(int scene) => WalkTo(scene == 0 ? 0f : 1f);

    IEnumerator Walk()
    {
        walking = true;
        float from = pos;
        StartSteps();
        for (float t = 0f; t < WalkTime; t += Time.unscaledDeltaTime)
        {
            pos = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / WalkTime));
            Layout();
            yield return null;
        }
        pos = target;
        walking = false;
        StopSteps();
        Layout();
    }

    void Update()
    {
        if (!IsOpen || root == null) return;
        if (!walking) Layout();   // ekran boyutu değişirse
        UpdateFishing();
        UpdateLife();

        if (transitioning || walking || ZesnaGuide.IsShowing || MenuPanel.IsOpen) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.vKey.wasPressedThisFrame && state == FishState.Idle) Close();
        if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) WalkTo(1f);
        if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) WalkTo(0f);
        if (kb.spaceKey.wasPressedThisFrame && pos > 0.99f) OnRodButton();
    }

    // ---------- Olta ----------
    enum FishState { Idle, Waiting, Bite, Reeling }
    FishState state = FishState.Idle;
    float stateTimer;
    int basket;                   // Fatma'nın sepetindeki balık (5 olunca 2'si oyuncuya)
    RectTransform bobber, ring, rod, reel, fishFly;
    RectTransform[] lineParts;
    const int LineParts = 14;
    Button rodButton;
    TMPro.TextMeshProUGUI basketText, alertText;

    void BuildFishing()
    {
        // Olta ve şamandıra sahil resminin üstünde (resimle birlikte kayar)
        var layer = UIFactory.CreateRect("Fishing", beachPage);
        UIFactory.Stretch(layer);
        layer.gameObject.AddComponent<RectMask2D>();   // olta resmin dışına taşmasın
        fishingGroup = layer.gameObject.AddComponent<CanvasGroup>();

        ring = MakeImage("Ring", layer, RingSprite(), new Color(1f, 1f, 1f, 0f));
        bobber = MakeImage("Bobber", layer, BobberSprite(), Color.white);
        bobber.pivot = new Vector2(0.5f, 0.33f);          // su çizgisi: şamandıranın beyaz-kırmızı birleşimi
        bobber.sizeDelta = new Vector2(30f, 45f);
        lineParts = new RectTransform[LineParts];
        for (int i = 0; i < LineParts; i++) lineParts[i] = MakeImage("Line" + i, layer, null, new Color(1f, 1f, 1f, 0.75f));
        rod = MakeImage("Rod", layer, RodSprite(), Color.white);
        reel = MakeImage("Reel", layer, ReelSprite(), Color.white);
        reel.sizeDelta = new Vector2(46f, 46f);
        fishFly = MakeImage("Fish", layer, FishIcon(), new Color(1f, 1f, 1f, 0f));
        fishFly.sizeDelta = new Vector2(90f, 90f);

        alertText = UIFactory.CreateText("Alert", layer, "!", 64f);
        alertText.color = new Color(1f, 0.85f, 0.2f);
        alertText.fontStyle = TMPro.FontStyles.Bold;
        alertText.rectTransform.anchorMin = alertText.rectTransform.anchorMax = BobberSpot;
        alertText.rectTransform.anchoredPosition = new Vector2(0f, 60f);
        alertText.rectTransform.sizeDelta = new Vector2(80f, 80f);
        alertText.alpha = 0f;

        // Ekranın altında: sepet ve olta düğmesi (kaymaz, sahilde görünür)
        var box = UIFactory.CreateStyledPanel("Basket", layer);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(420f, 54f));
        box.raycastTarget = false;
        basketText = UIFactory.CreateText("Text", box.transform, "", 24f);
        UIFactory.Stretch(basketText.rectTransform);

        rodButton = UIFactory.CreateButton("Rod", layer, "Olta at", 28f, OnRodButton);
        UIFactory.Place((RectTransform)rodButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(240f, 70f));

        // Suya tıklamak da düğme gibi çalışır
        var water = UIFactory.CreatePanel("Water", layer, new Color(1f, 1f, 1f, 0f));
        water.rectTransform.anchorMin = new Vector2(0.30f, 0.30f);
        water.rectTransform.anchorMax = new Vector2(0.95f, 0.62f);
        water.rectTransform.offsetMin = water.rectTransform.offsetMax = Vector2.zero;
        water.gameObject.AddComponent<Button>().onClick.AddListener(OnRodButton);
        water.transform.SetAsFirstSibling();

        state = FishState.Idle;
        RefreshFishingUI();
    }

    static RectTransform MakeImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var img = UIFactory.CreatePanel(name, parent, color);
        img.sprite = sprite;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return rt;
    }

    void OnRodButton()
    {
        if (walking || transitioning || pos < 0.99f || ZesnaGuide.IsShowing) return;
        switch (state)
        {
            case FishState.Idle:
                state = FishState.Waiting;
                stateTimer = Random.Range(WaitRange.x, WaitRange.y);
                Splash(0.6f);
                break;
            case FishState.Waiting:
                state = FishState.Idle;   // erken çekti: balık ürker
                GameEvents.RaiseToast("Çok erken çektin, balık ürktü! Şamandıra batınca çek.");
                break;
            case FishState.Bite:
                Catch();
                break;
        }
        RefreshFishingUI();
    }

    void UpdateFishing()
    {
        if (bobber == null) return;
        float dt = Time.unscaledDeltaTime;
        RectTransform layer = (RectTransform)bobber.parent;
        Vector2 size = layer.rect.size;
        Vector2 spot = new Vector2((BobberSpot.x - 0.5f) * size.x, (BobberSpot.y - 0.5f) * size.y);

        // Şamandıra: suda hafifçe sallanır; balık vurunca batıp çıkar
        bool inWater = state == FishState.Waiting || state == FishState.Bite;
        float dip = state == FishState.Bite ? -14f - Mathf.Abs(Mathf.Sin(Time.unscaledTime * 18f)) * 10f : 0f;
        bobber.gameObject.SetActive(inWater);
        bobber.anchoredPosition = spot + new Vector2(0f, Mathf.Sin(Time.unscaledTime * 2.2f) * 3f + dip);

        // Olta: sağ alttan uzanır, balık vurunca ucu titreyip eğilir
        float bend = state == FishState.Bite ? 10f + Mathf.Sin(Time.unscaledTime * 30f) * 4f : Mathf.Sin(Time.unscaledTime * 1.3f) * 2f;
        // Olta resmin sağ alt köşesinden (oyuncunun elinden) çıkar, resmin içinde kalır
        Vector2 rodBase = new Vector2(size.x * 0.40f, -size.y * 0.53f);
        Vector2 rodTip = new Vector2(size.x * 0.17f, -size.y * 0.12f - bend);
        SetSegment(rod, rodBase, rodTip, 24f);
        reel.anchoredPosition = Vector2.Lerp(rodBase, rodTip, 0.14f) + new Vector2(-6f, -16f);
        reel.localEulerAngles = new Vector3(0f, 0f, state == FishState.Bite ? -Time.unscaledTime * 900f : 0f);
        rod.gameObject.SetActive(pos > 0.5f);
        reel.gameObject.SetActive(pos > 0.5f);

        // İp: hafifçe sarkar; balık vurunca gerilir
        Vector2 end = bobber.anchoredPosition + new Vector2(0f, 26f);
        float sag = state == FishState.Bite ? 0f : Vector2.Distance(rodTip, end) * 0.12f;
        Vector2 prev = rodTip;
        for (int i = 0; i < LineParts; i++)
        {
            float t = (i + 1f) / LineParts;
            Vector2 pnt = Vector2.Lerp(rodTip, end, t) + Vector2.down * Mathf.Sin(t * Mathf.PI) * sag;
            lineParts[i].gameObject.SetActive(inWater);
            if (inWater) SetSegment(lineParts[i], prev, pnt, 2f);
            prev = pnt;
        }
        // Bekerken arada küçük halkalar
        if (state == FishState.Waiting && ringT > 2.2f) { ringT = 0f; ringScale = 0.35f; }

        // Halka (su dalgası)
        var ringImg = ring.GetComponent<Image>();
        ringT += dt;
        float r = Mathf.Clamp01(ringT / 0.8f);
        ring.anchoredPosition = spot;
        ring.sizeDelta = Vector2.one * Mathf.Lerp(20f, 120f * ringScale, r) * new Vector2(1f, 0.45f);
        ringImg.color = new Color(1f, 1f, 1f, (1f - r) * 0.8f);

        alertText.alpha = state == FishState.Bite ? 1f : 0f;

        // Uçan balık (tutulunca sudan sepete)
        if (flyT >= 0f)
        {
            flyT += dt;
            float f = Mathf.Clamp01(flyT / 0.9f);
            Vector2 to = new Vector2(0f, size.y * 0.5f - 60f);
            fishFly.anchoredPosition = Vector2.Lerp(spot, to, f) + Vector2.up * Mathf.Sin(f * Mathf.PI) * 160f;
            fishFly.localEulerAngles = new Vector3(0f, 0f, f * 360f);
            fishFly.GetComponent<Image>().color = new Color(1f, 1f, 1f, f < 0.85f ? 1f : (1f - f) / 0.15f);
            if (f >= 1f) flyT = -1f;
        }

        if (state == FishState.Waiting)
        {
            stateTimer -= dt;
            if (stateTimer <= 0f) { state = FishState.Bite; stateTimer = BiteWindow; Splash(1f); RefreshFishingUI(); }
        }
        else if (state == FishState.Bite)
        {
            stateTimer -= dt;
            if (stateTimer <= 0f)
            {
                state = FishState.Idle;
                GameEvents.RaiseToast("Balık kaçtı! Şamandıra batınca daha hızlı çek.");
                RefreshFishingUI();
            }
        }
    }

    float ringT = 10f, ringScale = 1f, flyT = -1f;

    void Splash(float scale)
    {
        ringT = 0f; ringScale = scale;
        if (splashClip != null) sfx.PlayOneShot(splashClip, 0.8f * GameSettings.Current.sfxVolume);
    }

    void Catch()
    {
        state = FishState.Idle;
        Splash(0.8f);
        flyT = 0f;
        basket++;
        var s = BalanceSettings.Instance;
        if (basket >= s.fishPerReward)
        {
            basket = 0;
            var inv = InventoryManager.Instance;
            bool added = inv != null && inv.TryAdd(ItemType.Fish, s.fishRewardAmount);
            ReputationManager.Instance?.Add(s.fishReputation);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.OrderComplete);
            GameEvents.RaiseToast(added
                ? $"Fatma Teyze: \"Ellerine sağlık {ZesnaGuide.PlayerName}! {s.fishRewardAmount} balık senin.\" +{s.fishReputation} itibar"
                : $"Fatma Teyze: \"Ellerine sağlık! Ambarın dolu, balıkları veremedim.\" +{s.fishReputation} itibar");
        }
        else GameEvents.RaiseToast($"Balık tuttun! Sepette {basket}/{s.fishPerReward}");
    }

    void RefreshFishingUI()
    {
        if (rodButton == null) return;
        var s = BalanceSettings.Instance;
        basketText.text = $"Fatma Teyze'nin sepeti: {basket}/{s.fishPerReward}  <size=80%>(her {s.fishPerReward} balıkta {s.fishRewardAmount}'si senin)</size>";
        string label = state == FishState.Idle ? "Olta at" : state == FishState.Bite ? "ÇEK!" : "Bekle...";
        UIFactory.SetButtonLabel(rodButton, label + "  <size=60%>(Boşluk)</size>");
        UIFactory.SetButtonSelected(rodButton, state == FishState.Bite);
    }

    // İki nokta arasına ince bir çubuk (olta ve ip)
    static void SetSegment(RectTransform rt, Vector2 a, Vector2 b, float thickness)
    {
        Vector2 d = b - a;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(d.magnitude, thickness);
        rt.anchoredPosition = (a + b) * 0.5f;
        rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    // ---------- Koddan çizilen küçük resimler ----------
    static Sprite bobberSprite, ringSprite;

    static Sprite BobberSprite()
    {
        if (bobberSprite != null) return bobberSprite;
        const int w = 64, h = 96;                     // gövde altta, üstte ince çubuk ve sarı uç
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        Vector2 c = new Vector2(w / 2f, 34f); float r = 26f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color col = Color.clear;
                float dx = x + 0.5f - c.x, dy = (y + 0.5f - c.y) * 0.92f, d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                if (d < 1f)
                {
                    // Küre gölgelendirmesi: sol üstten ışık
                    float light = Mathf.Clamp01(0.55f + 0.45f * (-(dx / r) * 0.5f + (dy / r) * 0.7f) - d * d * 0.35f);
                    Color baseCol = dy > 2f ? new Color(0.92f, 0.16f, 0.14f) : new Color(0.97f, 0.97f, 0.94f);
                    if (Mathf.Abs(dy - 2f) < 2.2f) baseCol = new Color(0.12f, 0.12f, 0.15f);      // ortadaki siyah şerit
                    col = baseCol * (0.55f + 0.6f * light);
                    float spec = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(-9f, 12f)) / 7f);
                    col = Color.Lerp(col, Color.white, spec * 0.85f);
                    if (d > 0.9f) col = Color.Lerp(col, new Color(0.2f, 0.08f, 0.06f), (d - 0.9f) * 6f); // kenar
                    col.a = Mathf.Clamp01((1f - d) * r);
                }
                // Çubuk (anten) ve sarı uç
                if (Mathf.Abs(x + 0.5f - c.x) < 2.2f && y > c.y + r * 0.8f && y < h - 10) col = new Color(0.15f, 0.12f, 0.1f);
                if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c.x, h - 8f)) < 5.5f) col = new Color(1f, 0.85f, 0.15f);
                px[y * w + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        return bobberSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, c.y / h));
    }

    static Sprite rodSprite, reelSprite, sparkSprite, gullSprite, flySprite;

    // Bambu olta: dipte mantar sap, uca doğru incelir, aralarda boğum
    static Sprite RodSprite()
    {
        if (rodSprite != null) return rodSprite;
        const int w = 512, h = 24;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)w;
            float half = Mathf.Lerp(11f, 2.2f, u);                     // kalından inceye
            bool handle = u < 0.22f;
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs(y + 0.5f - h / 2f);
                if (dy > half) { px[y * w + x] = Color.clear; continue; }
                float shade = 1f - (dy / half) * 0.45f + ((y > h / 2f) ? 0.12f : 0f);
                Color col = handle ? new Color(0.78f, 0.6f, 0.38f) : new Color(0.55f, 0.36f, 0.17f);
                if (handle && (x % 14) < 2) col *= 0.8f;                       // mantar dokusu
                if (!handle && Mathf.Abs(Mathf.Repeat(u, 0.16f) - 0.08f) < 0.004f) col *= 0.7f; // bambu boğumu
                col *= shade; col.a = Mathf.Clamp01(half - dy);
                px[y * w + x] = col;
            }
        }
        tex.SetPixels(px); tex.Apply();
        return rodSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    static Sprite ReelSprite()
    {
        if (reelSprite != null) return reelSprite;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                Color col = new Color(0.55f, 0.58f, 0.62f) * (0.8f + 0.3f * (dy / n + 0.5f));
                if (d < 0.35f) col = new Color(0.3f, 0.32f, 0.36f);
                if (Mathf.Abs(dx) < 3f && dy > 0 && d < 0.85f) col = new Color(0.25f, 0.26f, 0.3f);   // kol
                if (d > 0.88f) col *= 0.6f;
                col.a = Mathf.Clamp01((1f - d) * n / 2f);
                px[y * n + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        return reelSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // Yumuşak dört köşeli parıltı (suyun üstünde)
    static Sprite SparkSprite()
    {
        if (sparkSprite != null) return sparkSprite;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - n / 2f + 0.5f) / (n / 2f), dy = Mathf.Abs(y - n / 2f + 0.5f) / (n / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dy) * 4f - (dx + dy) * 0.6f) + Mathf.Clamp01(0.5f - Mathf.Sqrt(dx * dx + dy * dy)) * 1.4f;
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        tex.SetPixels(px); tex.Apply();
        return sparkSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // Martı: iki kanat (yukarı-aşağı çırpması kodda, dikey ölçekle)
    static Sprite GullSprite()
    {
        if (gullSprite != null) return gullSprite;
        const int w = 64, h = 24;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f;                       // -1..1
                float wingY = h * 0.35f + Mathf.Pow(Mathf.Abs(u), 0.8f) * h * 0.45f - (1f - Mathf.Abs(u)) * 3f;
                float d = Mathf.Abs(y + 0.5f - wingY);
                float thick = Mathf.Lerp(3.2f, 1.2f, Mathf.Abs(u));
                Color col = Mathf.Abs(u) > 0.8f ? new Color(0.25f, 0.25f, 0.28f) : new Color(1f, 1f, 1f);
                col.a = Mathf.Clamp01(thick - d);
                if (Mathf.Abs(u) < 0.12f && y > h * 0.2f && y < h * 0.45f) col = new Color(0.95f, 0.95f, 0.95f, 1f); // gövde
                px[y * w + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        return gullSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    // Kelebek (evin önünde, çiçeklerin üstünde)
    static Sprite FlySprite()
    {
        if (flySprite != null) return flySprite;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - n / 2f + 0.5f), dy = y - n / 2f + 0.5f;
                float up = new Vector2((dx - 7f) / 7f, (dy - 4f) / 8f).magnitude, low = new Vector2((dx - 5f) / 5f, (dy + 6f) / 5f).magnitude;
                Color col = Color.clear;
                if (up < 1f || low < 1f) col = Color.Lerp(new Color(1f, 0.6f, 0.15f), new Color(1f, 0.85f, 0.3f), dx / 14f);
                if (dx < 1.5f && Mathf.Abs(dy) < 9f) col = new Color(0.2f, 0.15f, 0.1f);
                px[y * n + x] = col;
            }
        tex.SetPixels(px); tex.Apply();
        return flySprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) * 14f);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px); tex.Apply();
        return ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    static Sprite FishIcon()
    {
        var d = InventoryManager.Instance != null ? InventoryManager.Instance.GetData(ItemType.Fish) : null;
        return d != null ? d.icon : null;
    }

    // ---------- Canlılık: su parıltısı, martılar, kayık, kelebekler, sıçrayan balık ----------
    class Mover { public RectTransform rt; public Image img; public float t, life, speed, phase; public Vector2 from, to; public int kind; }
    readonly System.Collections.Generic.List<Mover> movers = new System.Collections.Generic.List<Mover>();
    RectTransform boat;
    float jumpTimer = 5f;

    // Su olan yerler (resmin 0-1 koordinatları, sol alt 0,0)
    static readonly Rect[] BeachWater = { new Rect(0.14f, 0.43f, 0.84f, 0.18f), new Rect(0.62f, 0.02f, 0.36f, 0.17f), new Rect(0.84f, 0.20f, 0.14f, 0.22f), new Rect(0.30f, 0.30f, 0.24f, 0.12f) };
    static readonly Rect[] HouseWater = { new Rect(0.80f, 0.54f, 0.17f, 0.04f) };

    // Resimdeki balıkların yeri ve boyu (sahil resminde; resimden silindiler, kodda yüzüyorlar)
    static readonly Vector3[] FishSpots =
    {
        new Vector3(0.869f, 0.220f, 0.044f), new Vector3(0.898f, 0.176f, 0.047f), new Vector3(0.749f, 0.108f, 0.069f),
        new Vector3(0.879f, 0.096f, 0.060f), new Vector3(0.946f, 0.084f, 0.059f), new Vector3(0.788f, 0.051f, 0.069f),
        new Vector3(0.852f, 0.043f, 0.049f)
    };

    RectTransform beachLife, houseLife;
    readonly System.Collections.Generic.List<RawImage> caustics = new System.Collections.Generic.List<RawImage>();
    RectTransform beachTree, houseTree;

    void BuildLife()
    {
        movers.Clear();
        caustics.Clear();
        // Canlılık katmanı resmin hemen üstünde, tabelaların altında
        beachLife = UIFactory.CreateRect("Life", beachPage); UIFactory.Stretch(beachLife); beachLife.SetAsFirstSibling();
        houseLife = UIFactory.CreateRect("Life", housePage); UIFactory.Stretch(houseLife); houseLife.SetAsFirstSibling();

        // Suyun altında yüzen balık gölgeleri
        var shadow = Resources.Load<Sprite>("FisherLife/fish_shadow");
        if (shadow != null)
            foreach (var f in FishSpots)
            {
                var m = new Mover { kind = 4, rt = MakeImage("Fish", beachLife, shadow, new Color(1f, 1f, 1f, 0.38f)) };
                m.img = m.rt.GetComponent<Image>();
                m.from = new Vector2(f.x, f.y); m.speed = f.z; m.phase = Random.value * 10f;
                movers.Add(m);
            }

        // Su: maskenin içinde kayan ışık desenleri (iki kat, ters yönlere)
        AddCaustics(beachLife, "FisherLife/beach_water");
        AddCaustics(houseLife, "FisherLife/house_water");

        // Ağaç yaprakları rüzgârda hafifçe sallanır
        beachTree = AddTree(beachLife, "FisherLife/beach_tree", new Rect(0f, 0f, 370f, 300f), new Vector2(0f, 0.2f));
        houseTree = AddTree(houseLife, "FisherLife/house_tree", new Rect(600f, 0f, 840f, 335f), new Vector2(0.512f, 0.05f));

        // Kayık: resimden kesilen kayık asıl kayığın tam üstünde hafifçe iner kalkar
        if (boatSprite != null)
        {
            boat = MakeImage("Boat", beachLife, boatSprite, Color.white);
            boat.anchorMin = new Vector2(895f / 1672f, (941f - 760f) / 941f);
            boat.anchorMax = new Vector2(1395f / 1672f, (941f - 545f) / 941f);
            boat.offsetMin = boat.offsetMax = Vector2.zero;
            boat.pivot = new Vector2(0.5f, 0.3f);
        }
        for (int i = 0; i < 30; i++) AddSpark(beachLife, BeachWater, i % 3 == 0);
        for (int i = 0; i < 6; i++) AddSpark(houseLife, HouseWater, false);
        for (int i = 0; i < 3; i++) AddGull(beachLife, i);
        for (int i = 0; i < 2; i++) AddGull(houseLife, i + 3);
        for (int i = 0; i < 2; i++) AddFly(houseLife, i);
    }

    void AddCaustics(RectTransform parent, string maskName)
    {
        var maskSprite = Resources.Load<Sprite>(maskName);
        var tex = Resources.Load<Texture2D>("FisherLife/caustic");
        if (maskSprite == null || tex == null) return;
        tex.wrapMode = TextureWrapMode.Repeat;
        var maskImg = UIFactory.CreatePanel("Water", parent, Color.white);
        maskImg.sprite = maskSprite; maskImg.raycastTarget = false;
        UIFactory.Stretch(maskImg.rectTransform);
        maskImg.gameObject.AddComponent<Mask>().showMaskGraphic = false;   // desen sadece suyun üstünde görünür
        for (int i = 0; i < 2; i++)
        {
            var raw = new GameObject("Caustic" + i, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(maskImg.transform, false);
            UIFactory.Stretch(raw.rectTransform);
            raw.texture = tex; raw.raycastTarget = false;
            raw.color = new Color(1f, 1f, 1f, i == 0 ? 0.22f : 0.14f);
            caustics.Add(raw);
        }
    }

    RectTransform AddTree(RectTransform parent, string name, Rect px, Vector2 pivot)
    {
        var sprite = Resources.Load<Sprite>(name);
        if (sprite == null) return null;
        var rt = MakeImage("Tree", parent, sprite, Color.white);
        const float W = 1672f, H = 941f;                       // resimlerin piksel boyu
        rt.anchorMin = new Vector2(px.xMin / W, 1f - px.yMax / H);
        rt.anchorMax = new Vector2(px.xMax / W, 1f - px.yMin / H);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = pivot;
        return rt;
    }

    void AddSpark(RectTransform page, Rect[] areas, bool wavelet)
    {
        var m = new Mover { kind = wavelet ? 1 : 0, rt = MakeImage("Spark", page, SparkSprite(), Color.clear) };
        m.img = m.rt.GetComponent<Image>();
        m.from = new Vector2(Random.value, Random.value);   // hangi alan ve nerede: yeniden doğunca seçilir
        m.t = Random.value * 2f; m.life = 0f;
        m.phase = areas == BeachWater ? 0f : 1f;
        movers.Add(m);
    }

    void AddGull(RectTransform page, int i)
    {
        var m = new Mover { kind = 2, rt = MakeImage("Gull", page, GullSprite(), Color.white) };
        m.img = m.rt.GetComponent<Image>();
        m.speed = Random.Range(0.025f, 0.045f) * (i % 2 == 0 ? 1f : -1f);
        m.from = new Vector2(Random.value, Random.Range(0.72f, 0.9f));
        m.phase = Random.value * 10f;
        float s = Random.Range(0.7f, 1.1f); m.rt.sizeDelta = new Vector2(48f, 18f) * s;
        movers.Add(m);
    }

    void AddFly(RectTransform page, int i)
    {
        var m = new Mover { kind = 3, rt = MakeImage("Butterfly", page, FlySprite(), Color.white) };
        m.img = m.rt.GetComponent<Image>();
        m.from = i == 0 ? new Vector2(0.12f, 0.62f) : new Vector2(0.40f, 0.42f);   // begonvil ve saksıların üstü
        m.phase = Random.value * 10f;
        m.rt.sizeDelta = new Vector2(22f, 22f);
        if (i == 1) m.img.color = new Color(1f, 0.75f, 0.9f);
        movers.Add(m);
    }

    void UpdateLife()
    {
        if (movers.Count == 0) return;
        float dt = Time.unscaledDeltaTime, time = Time.unscaledTime;

        // Su desenleri: iki kat ters yönlere kayar, deniz dalgalanıyormuş gibi
        for (int i = 0; i < caustics.Count; i++)
        {
            var raw = caustics[i];
            Vector2 sz = ((RectTransform)raw.transform).rect.size;
            float tile = i % 2 == 0 ? 170f : 230f;
            float dir = i % 2 == 0 ? 1f : -1f;
            raw.uvRect = new Rect(time * 0.018f * dir + Mathf.Sin(time * 0.3f + i) * 0.02f, time * 0.011f + Mathf.Cos(time * 0.25f) * 0.015f,
                                  sz.x / tile, sz.y / tile);
            var c = raw.color; c.a = (i % 2 == 0 ? 0.22f : 0.14f) * (0.85f + 0.15f * Mathf.Sin(time * 1.3f + i));
            raw.color = c;
        }

        // Yapraklar
        if (beachTree != null) beachTree.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 0.9f) * 1.2f + Mathf.Sin(time * 2.3f) * 0.3f);
        if (houseTree != null) houseTree.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 0.7f + 1f) * 0.6f + Mathf.Sin(time * 1.9f) * 0.2f);

        if (boat != null)
        {
            boat.anchoredPosition = new Vector2(0f, Mathf.Sin(time * 1.1f) * 3f);
            boat.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 0.8f + 1f) * 1.3f);
        }

        foreach (var m in movers)
        {
            var parent = (RectTransform)m.rt.parent;
            Vector2 size = parent.rect.size;
            switch (m.kind)
            {
                case 0: case 1:   // parıltı / küçük dalgacık: yanıp söner, başka yerde yeniden doğar
                {
                    m.t += dt;
                    if (m.t >= m.life)
                    {
                        var areas = m.phase == 0f ? BeachWater : HouseWater;
                        Rect r = areas[Random.Range(0, areas.Length)];
                        m.from = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
                        m.life = Random.Range(0.8f, 2.2f); m.t = 0f;
                        float far = Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(0f, 0.6f, m.from.y));   // ufka yakın olan küçük
                        m.rt.sizeDelta = m.kind == 1 ? new Vector2(60f, 6f) * far : Vector2.one * Random.Range(10f, 22f) * far;
                    }
                    float k = Mathf.Sin(m.t / m.life * Mathf.PI);
                    m.rt.anchoredPosition = new Vector2((m.from.x - 0.5f) * size.x + (m.kind == 1 ? m.t * 8f : 0f), (m.from.y - 0.5f) * size.y);
                    m.img.color = new Color(1f, 1f, 1f, k * (m.kind == 1 ? 0.35f : 0.85f));
                    m.rt.localEulerAngles = new Vector3(0f, 0f, m.kind == 1 ? 0f : time * 40f);
                    break;
                }
                case 2:           // martı: gökyüzünde süzülür, arada kanat çırpar
                {
                    m.from.x += m.speed * dt;
                    if (m.from.x > 1.1f) m.from.x = -0.1f;
                    if (m.from.x < -0.1f) m.from.x = 1.1f;
                    float y = m.from.y + Mathf.Sin(time * 0.5f + m.phase) * 0.02f;
                    m.rt.anchoredPosition = new Vector2((m.from.x - 0.5f) * size.x, (y - 0.5f) * size.y);
                    float flap = Mathf.Sin(time * 2f + m.phase) > 0.3f ? Mathf.Sin(time * 14f + m.phase) : 0.6f;   // süzülme arası çırpış
                    m.rt.localScale = new Vector3(m.speed > 0 ? 1f : -1f, Mathf.Lerp(0.4f, 1.2f, (flap + 1f) * 0.5f), 1f);
                    break;
                }
                case 4:           // balık: yavaşça ileri geri yüzer, kuyruğunu sallar
                {
                    float sway = Mathf.Sin(time * 0.22f + m.phase);
                    float x = m.from.x + sway * 0.035f;
                    float y = m.from.y + Mathf.Sin(time * 0.5f + m.phase * 1.7f) * 0.006f;
                    float w = m.speed * size.x;
                    m.rt.sizeDelta = new Vector2(w, w * 0.4f);
                    m.rt.anchoredPosition = new Vector2((x - 0.5f) * size.x, (y - 0.5f) * size.y);
                    float facing = Mathf.Cos(time * 0.22f + m.phase) >= 0f ? 1f : -1f;   // gittiği yöne bakar
                    m.rt.localScale = new Vector3(facing * (1f + Mathf.Sin(time * 7f + m.phase) * 0.04f), 1f, 1f);
                    m.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 3.5f + m.phase) * 3f);
                    break;
                }
                case 3:           // kelebek: çiçeklerin etrafında dolanır
                {
                    float x = m.from.x + Mathf.Sin(time * 0.7f + m.phase) * 0.05f + Mathf.Sin(time * 1.9f + m.phase) * 0.015f;
                    float y = m.from.y + Mathf.Sin(time * 1.1f + m.phase * 2f) * 0.04f;
                    m.rt.anchoredPosition = new Vector2((x - 0.5f) * size.x, (y - 0.5f) * size.y);
                    m.rt.localScale = new Vector3(Mathf.Abs(Mathf.Sin(time * 16f + m.phase)) * 0.8f + 0.2f, 1f, 1f);
                    break;
                }
            }
        }

        // Arada uzakta bir balık sıçrar
        jumpTimer -= dt;
        if (jumpTimer <= 0f && pos > 0.99f && flyT < 0f)
        {
            jumpTimer = Random.Range(6f, 12f);
            StartCoroutine(FishJump());
        }
    }

    IEnumerator FishJump()
    {
        var fish = MakeImage("Jump", beachPage, FishIcon(), new Color(0.35f, 0.5f, 0.6f, 0.85f));
        var splash = MakeImage("JumpRing", beachPage, RingSprite(), new Color(1f, 1f, 1f, 0f));
        Vector2 size = beachPage.rect.size;
        Vector2 at = new Vector2((Random.Range(0.25f, 0.95f) - 0.5f) * size.x, (Random.Range(0.47f, 0.58f) - 0.5f) * size.y);
        fish.sizeDelta = new Vector2(34f, 34f);
        for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime)
        {
            if (fish == null || splash == null) yield break;   // ekran kapandıysa
            float f = Mathf.Clamp01(t / 0.8f);
            fish.anchoredPosition = at + new Vector2(f * 40f - 20f, Mathf.Sin(f * Mathf.PI) * 40f);
            fish.localEulerAngles = new Vector3(0f, 0f, 40f - f * 100f);
            fish.GetComponent<Image>().color = new Color(0.35f, 0.5f, 0.6f, f < 1f ? 0.85f : 0f);
            float r = Mathf.Clamp01((t - 0.75f) / 0.6f);
            splash.anchoredPosition = at + new Vector2(20f, 0f);
            splash.sizeDelta = new Vector2(Mathf.Lerp(10f, 50f, r), Mathf.Lerp(4f, 20f, r));
            splash.GetComponent<Image>().color = new Color(1f, 1f, 1f, t > 0.75f ? (1f - r) * 0.8f : 0f);
            yield return null;
        }
        if (fish != null) Destroy(fish.gameObject);
        if (splash != null) Destroy(splash.gameObject);
    }

    // ---------- Bildirimler (oyunun bildirimleri bu ekranın arkasında kalıyor) ----------
    Image messageBox;
    TMPro.TextMeshProUGUI messageText;
    Coroutine messageRoutine;

    void ShowMessage(string message)
    {
        if (!IsOpen || root == null) return;
        if (messageBox == null)
        {
            messageBox = UIFactory.CreateStyledPanel("Message", root.transform);
            messageBox.raycastTarget = false;
            UIFactory.Place(messageBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(760f, 60f));
            messageText = UIFactory.CreateText("Text", messageBox.transform, "", 22f);
            UIFactory.Stretch(messageText.rectTransform);
        }
        messageBox.transform.SetAsLastSibling();
        messageText.text = message;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(FadeMessage());
    }

    IEnumerator FadeMessage()
    {
        messageBox.color = new Color(messageBox.color.r, messageBox.color.g, messageBox.color.b, 1f);
        messageBox.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(2.5f);
        if (messageBox != null) messageBox.gameObject.SetActive(false);
    }
}
