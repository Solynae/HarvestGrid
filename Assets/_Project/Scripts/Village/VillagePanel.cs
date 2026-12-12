using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Köy penceresi (2. Kişi). Ayrı sahne değil: menü katmanında tam ekran bir panel.
// Arka planda köy meydanı görseli; üç dükkanın üstüne tıklanabilir alanlar konur:
//   Koleksiyoncu (sol)  -> tamamlanan kartları satar (CollectionManager.Sell)
//   Tohumcu (orta)      -> tohum paketi ve gübre satar
//   Süs Dükkanı (sağ)   -> Level 50'ye kadar kilitli, şimdilik içi boş
// V tuşu ya da çiftlikteki "Köye git" tabelası (VillageSign) açar.
public class VillagePanel : MonoBehaviour
{
    public static VillagePanel Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Görsel")]
    [SerializeField] Sprite background;   // Art/Village/village_bg (orta: meydan)
    [SerializeField] Sprite leftBackground;  // Art/Village/village_left (sol: köy girişi, ilan panosu)
    [SerializeField] Sprite rightBackground; // Art/Village/village_right (sağ: fırın, kuyu)
    [Header("Balıkçı Fatma Teyze'nin sahili (FisherPanel)")]
    [SerializeField] Sprite fisherHouse;       // Art/Fisher/fisher_house
    [SerializeField] Sprite fisherBeach;       // Art/Fisher/fisher_beach
    [SerializeField] Sprite fisherBeachFade;   // Art/Fisher/fisher_beach_fade (sol kenarı eriyen kopya, yürürken)
    [SerializeField] Sprite fisherBoat;        // Art/Fisher/fisher_boat (sahildeki kayık, dalgada iner kalkar)
    [SerializeField] AudioClip fisherWaves;    // dalga sesi (döngü)
    [SerializeField] AudioClip fisherSplash;   // olta suya düşünce / balık vurunca
    [SerializeField] Sprite rightBackgroundOpen; // fırın açılınca (BalanceSettings.bakeryLevel): kepenkleri açık, ekmekli hali. Boşsa eski resim kalır
    [SerializeField] Sprite pinwheel;           // Art/Village/village_pinwheel (resimden kesilmiş fırıldak)
    [SerializeField] Sprite pinwheelBackground; // Art/Village/village_pinwheel_bg (fırıldağın arkasındaki duvar)
    [SerializeField] Sprite[] flags;            // Art/Village/village_flag0..4 (soldan sağa)

    [Header("Geçiş ve sesler")]
    [SerializeField] AudioClip[] footstepClips; // tek uzun yürüme kaydı YA DA tek tek adım sesleri (karışık sırayla çalar)
    [SerializeField] float stepInterval = 0.4f; // iki adım arası süre
    [SerializeField] AudioClip ambienceClip;    // köyde arkada hafif kalabalık uğultusu (döngü)
    [Range(0f, 1f)] [SerializeField] float footstepsVolume = 0.7f;
    [Range(0f, 1f)] [SerializeField] float ambienceVolume = 0.35f;
    [Range(0f, 1f)] [SerializeField] float distantStepsVolume = 0.12f; // köyde uzaktan gelen yürüme sesi (0 = kapalı)
    [SerializeField] float fadeTime = 0.5f;     // ekranın kararma / açılma süresi
    [SerializeField] float walkTime = 1.2f;     // karanlıkta yürüme süresi

    [Header("Tohumcu")]
    [SerializeField] int seedPackSize = 5;
    [Range(0f, 0.9f)] [SerializeField] float seedPackDiscount = 0.2f; // paket, tek tek almaktan ucuz
    [SerializeField] int fertilizerPrice = 20;

    [Header("Süs Dükkanı")]
    [SerializeField] int decorationUnlockLevel = 50;

    // Dükkanların görsel üzerindeki yerleri (0-1 arası, sol alt köşe 0,0)
    static readonly Rect CollectorArea = new Rect(0.02f, 0.38f, 0.31f, 0.52f);
    static readonly Rect SeedShopArea = new Rect(0.41f, 0.48f, 0.29f, 0.40f);
    static readonly Rect DecorArea = new Rect(0.75f, 0.38f, 0.25f, 0.52f);

    enum Shop { None, Collector, Seeds, Decor, Board, Bakery }

    GameObject root;
    RectTransform background_rt;
    RectTransform currentShopBox; // açık dükkan penceresi
    RectTransform shopLayer;
    TMPro.TextMeshProUGUI coinText;
    Shop openShop = Shop.None;

    AudioSource stepSource, ambienceSource, distantSource;
    Coroutine distantRoutine;
    bool transitioning;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (GetComponent<QuestBoard>() == null) gameObject.AddComponent<QuestBoard>(); // ilan panosunun görevleri
        if (GetComponent<KeyHints>() == null) gameObject.AddComponent<KeyHints>();     // sol alttaki kısayollar düğmesi
        // DayClock eklenmiyor: günün ilerleyişini 3. Kişi'nin HUD'ındaki gün çubuğu gösteriyor (ekranda iki tane olmasın).
        // Geri açmak için: if (GetComponent<DayClock>() == null) gameObject.AddComponent<DayClock>();
        if (GetComponent<MenuDecor>() == null) gameObject.AddComponent<MenuDecor>();   // ana menüde ahşap tabelalar ve ayçiçekleri
        var fisher = GetComponent<FisherPanel>();
        if (fisher == null) fisher = gameObject.AddComponent<FisherPanel>(); // Fatma Teyze'nin sahili
        AudioClip longSteps = footstepClips == null ? null : System.Array.Find(footstepClips, c => c != null && c.length > 1.5f);
        fisher.Init(fisherHouse, fisherBeach, fisherBeachFade, fisherBoat, fisherWaves, fisherSplash, longSteps);

        stepSource = gameObject.AddComponent<AudioSource>();
        stepSource.playOnAwake = false;
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.loop = true;

        // Uzaktan gelen adımlar: ayrı obje, çünkü boğuk duyulsun diye üstünde alçak geçiren filtre var
        var distant = new GameObject("DistantSteps");
        distant.transform.SetParent(transform, false);
        distantSource = distant.AddComponent<AudioSource>();
        distantSource.playOnAwake = false;
        distantSource.loop = true;
        distant.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1200f; // tizler kısılır: ses uzaktan geliyor gibi

        // Ses dosyaları "önceden yükleme" kapalı geliyor; yüklenmemiş bir sesin başlangıç saniyesi ayarlanamaz
        // ve ses hiç çalmaz. Bu yüzden köy seslerini oyun başında belleğe alıyoruz.
        if (footstepClips != null) foreach (var c in footstepClips) if (c != null) c.LoadAudioData();
        if (ambienceClip != null) ambienceClip.LoadAudioData();
    }

    void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; } }

    void OnEnable()
    {
        CollectionManager.OnChanged += RefreshShop;
        QuestBoard.OnChanged += RefreshShop;
        GameEvents.OnCoinsChanged += OnCoins;
        GameEvents.OnItemsChanged += RefreshShop;
        GameEvents.OnToast += ShowMessage;
    }

    void OnDisable()
    {
        CollectionManager.OnChanged -= RefreshShop;
        QuestBoard.OnChanged -= RefreshShop;
        GameEvents.OnCoinsChanged -= OnCoins;
        GameEvents.OnItemsChanged -= RefreshShop;
        GameEvents.OnToast -= ShowMessage;
    }

    void Update()
    {
        UpdateSceneInput();
        if (Keyboard.current == null || !Keyboard.current.vKey.wasPressedThisFrame) return;
        if (MenuPanel.IsOpen || transitioning || ZesnaGuide.IsShowing || FisherPanel.IsOpen) return; // sahildeyken V'yi FisherPanel kullanır
        if (IsOpen) Close(); else Open();
    }

    // ---------- Aç / kapat ----------
    // Köye gidiş: ekran kararır, ayak sesleri gelir, köy açılır ve arkada kalabalık uğultusu başlar.
    public void Open()
    {
        if (UIRoot.Instance == null || IsOpen || transitioning || RewardChoicePopup.IsOpen) return;

        // Çiftlikte kaybedilebilecek bir şey varsa önce sor; yoksa hemen git
        string warning = LeaveWarning();
        if (warning != null)
        {
            RewardChoicePopup.Show(warning, "Yine de git", StartTrip, "Çiftlikte kal", null, this);
            return;
        }
        StartTrip();
    }

    void StartTrip()
    {
        if (CollectionAlbum.IsOpen) FindAnyObjectByType<CollectionAlbum>()?.Close();
        StartCoroutine(Travel(true));
    }

    // Köydeyken çiftlikte zaman akar: bekleyen müşteri sabrı tükenince gider (itibar düşer),
    // helikopterin süresi kısadır. Böyle bir durum varsa uyarı yazısı döner, yoksa null.
    string LeaveWarning()
    {
        // İlk günler öğrenme dönemi: kaçan müşteri itibarı düşürmez (Customer.cs), o günlerde sormaya gerek yok
        int waiting = 0;
        if (!Customer.InGracePeriod)
            foreach (var c in FindObjectsByType<Customer>(FindObjectsSortMode.None)) if (c.IsWaiting) waiting++;

        bool helicopter = false;
        foreach (var s in FindObjectsByType<OrderStation>(FindObjectsSortMode.None))
            if (s.Feature == FeatureId.Helipad && s.CurrentOrder != null) helicopter = true;

        if (waiting == 0 && !helicopter) return null;
        string message = "";
        if (waiting > 0) message += $"Tezgâhta bekleyen {waiting} müşteri var!\nKöydeyken sabırları tükenirse itibarın düşer.\n";
        if (helicopter) message += "Helikopter seni bekliyor, süresi kısa!\n";
        return message + "Yine de köye gidilsin mi?";
    }

    // Çiftliğe dönüş: aynı geçiş tersine
    public void Close()
    {
        if (!IsOpen || transitioning) return;
        StartCoroutine(Travel(false));
    }

    float musicVolume = 1f;

    // 3. Kişi'nin AudioManager'ındaki müzik kaynağı (dosyasını değiştirmemek için müziği çalan kaynağı buluyoruz)
    static AudioSource FindMusicSource()
    {
        if (AudioManager.Instance == null) return null;
        // AudioManager müziği "musicSource" adlı gizli alanda tutuyor; dosyasına dokunmadan o alanı okuyoruz
        var field = typeof(AudioManager).GetField("musicSource",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var src = field != null ? field.GetValue(AudioManager.Instance) as AudioSource : null;
        if (src != null) return src;
        // Bulunamazsa: o objede çalan, döngülü ve en uzun klibe sahip kaynak
        AudioSource best = null;
        foreach (var s in AudioManager.Instance.GetComponents<AudioSource>())
            if (s.loop && s.isPlaying && s.clip != null && (best == null || s.clip.length > best.clip.length)) best = s;
        return best;
    }

    IEnumerator Travel(bool toVillage)
    {
        transitioning = true;
        foreach (var b in bubbles.Values) if (b != null) Destroy(b); // balonlar siyah perdenin önünde kalmasın
        bubbles.Clear();

        // Her şeyin üstünde siyah perde (geçiş sırasında tıklamaları da engeller)
        var curtain = UIFactory.CreatePanel("Curtain", UIRoot.Instance.MenuLayer, new Color(0f, 0f, 0f, 0f));
        UIFactory.Stretch(curtain.rectTransform);
        curtain.transform.SetAsLastSibling();

        float volume = GameSettings.Current.sfxVolume;
        Coroutine steps = StartCoroutine(Footsteps(volume));

        // Köyde çiftlik müziği susar, köyün kendi sesleri duyulur
        AudioSource music = FindMusicSource();
        if (music == null) Debug.LogWarning("[Köy] Müzik çalan ses kaynağı bulunamadı, köyde müzik kısılamadı.");
        if (toVillage && music != null) musicVolume = music.volume;

        // Kararma (köyden çıkarken uğultu da kısılır)
        float startAmbience = ambienceSource.volume;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeTime;
            curtain.color = new Color(0f, 0f, 0f, k);
            if (toVillage && music != null) music.volume = Mathf.Lerp(musicVolume, 0f, k);
            if (!toVillage)
            {
                ambienceSource.volume = Mathf.Lerp(startAmbience, 0f, k);
                distantSource.volume = Mathf.Lerp(distantSource.volume, 0f, k);
            }
            yield return null;
        }
        curtain.color = Color.black;

        // Karanlıkta sahne değişir
        if (toVillage)
        {
            IsOpen = true;
            Build();
            curtain.transform.SetAsLastSibling();
            if (ambienceClip != null)
            {
                ambienceSource.clip = ambienceClip;
                ambienceSource.volume = 0f;
                ambienceSource.Play();
            }
        }
        else
        {
            ambienceSource.Stop();
            if (distantRoutine != null) StopCoroutine(distantRoutine);
            distantSource.Stop();
            IsOpen = false;
            openShop = Shop.None;
            if (root != null) Destroy(root);
            root = null;
        }

        yield return new WaitForSecondsRealtime(walkTime);

        // Açılma (köye girerken uğultu yavaşça yükselir)
        float targetAmbience = ambienceVolume * volume;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeTime;
            curtain.color = new Color(0f, 0f, 0f, 1f - k);
            if (toVillage) ambienceSource.volume = Mathf.Lerp(0f, targetAmbience, k);
            else if (music != null) music.volume = Mathf.Lerp(0f, musicVolume, k);   // çiftliğe dönünce müzik geri gelir
            yield return null;
        }
        if (toVillage) ambienceSource.volume = targetAmbience;
        if (toVillage && music != null) music.volume = 0f;
        else if (music != null) music.volume = musicVolume;
        if (toVillage) ZesnaGuide.Instance?.OnVillageOpened(); // ilk gelişte Zesna köyü gezdirir

        Destroy(curtain.gameObject);
        if (steps != null) StopCoroutine(steps);   // perde açılınca adımlar durur (uzun kayıtta coroutine hemen biter, null olur)
        StartCoroutine(FadeOutSteps());
        if (toVillage) distantRoutine = StartCoroutine(DistantSteps(volume));
        transitioning = false;
    }

    // Perde kapalıyken adım sesleri: her seferinde rastgele bir adım, sesi ve perdesi hafifçe farklı
    IEnumerator Footsteps(float volume)
    {
        if (footstepClips == null || footstepClips.Length == 0) yield break;

        // Tek ve uzun bir yürüme kaydı verildiyse (örn. 10 saniyelik yürüyüş) onu baştan çal, perde açılınca kesilir
        AudioClip longClip = System.Array.Find(footstepClips, c => c != null && c.length > 1.5f);
        if (longClip != null)
        {
            stepSource.clip = longClip;
            stepSource.pitch = 1f;
            stepSource.volume = footstepsVolume * volume;
            stepSource.Play();
            yield break;
        }
        while (true)
        {
            AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
            if (clip != null)
            {
                stepSource.pitch = Random.Range(0.92f, 1.08f);
                stepSource.volume = 1f;
                stepSource.PlayOneShot(clip, footstepsVolume * volume * Random.Range(0.85f, 1f));
            }
            yield return new WaitForSecondsRealtime(stepInterval);
        }
    }

    // Sesin başlangıç saniyesini sadece ses belleğe yüklenmişse ayarlar (yoksa ses baştan çalar, hata vermez)
    static void SetTime(AudioSource source, float seconds)
    {
        if (source.clip != null && source.clip.loadState == AudioDataLoadState.Loaded)
            source.time = Mathf.Clamp(seconds, 0f, source.clip.length - 0.1f);
    }

    // Uzun yürüme kaydını birden kesmek yerine kısa sürede kısar
    IEnumerator FadeOutSteps()
    {
        float start = stepSource.volume;
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            stepSource.volume = Mathf.Lerp(start, 0f, t / 0.4f);
            yield return null;
        }
        stepSource.Stop();          // tek tek çalan adımlar dahil hepsi durur
        stepSource.clip = null;
        stepSource.volume = 1f;
    }

    // Köye vardıktan biraz sonra, meydanda yürüyen insanların sesi uzaktan ve kısık gelmeye başlar
    IEnumerator DistantSteps(float volume)
    {
        AudioClip clip = footstepClips == null ? null : System.Array.Find(footstepClips, c => c != null && c.length > 1.5f);
        if (clip == null || distantStepsVolume <= 0f) yield break;

        yield return new WaitForSecondsRealtime(1.5f); // önce kendi adımlarımız bitsin

        distantSource.clip = clip;
        distantSource.pitch = 0.95f;
        distantSource.volume = 0f;
        distantSource.Play();
        SetTime(distantSource, Random.Range(0f, clip.length * 0.5f));

        float target = distantStepsVolume * volume;
        for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
        {
            distantSource.volume = Mathf.Lerp(0f, target, t / 2f);
            yield return null;
        }
        distantSource.volume = target;
    }

    // Oyunun bildirimleri köy ekranının arkasında kalıyor; köy açıkken aynı mesajı köyün içinde gösteriyoruz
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
            UIFactory.Place(messageBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(640f, 60f));
            messageText = UIFactory.CreateText("Text", messageBox.transform, "", 24f);
            UIFactory.Stretch(messageText.rectTransform);
        }
        messageBox.transform.SetAsLastSibling();
        messageText.text = message;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(FadeMessage());
    }

    IEnumerator FadeMessage()
    {
        var group = messageBox.GetComponent<CanvasGroup>();
        if (group == null) group = messageBox.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.5f);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            if (group == null) yield break;
            group.alpha = 1f - t / 0.5f;
            yield return null;
        }
        if (group != null) group.alpha = 0f;
    }

    // ---------- Dükkan sahiplerinin konuşma balonları ----------
    // Balonun ucu bu noktayı gösterir (resim üzerinde 0-1 arası)
    static readonly Vector2 CollectorBubble = new Vector2(0.20f, 0.66f);
    static readonly Vector2 SeedBubble = new Vector2(0.555f, 0.66f);

    // {0} varsa kartın / ürünün adıyla değiştirilir
    static readonly string[] CollectorLines =
    {
        "\"{0}\" mı? Tam aradığım kart!",
        "Harika! Bunu vitrinimin en güzel yerine koyacağım.",
        "Ne güzel bir parça, koleksiyonumun yıldızı olacak!",
        "Teşekkürler {ad}, bunu yıllardır arıyordum!",
        "Yeni kartlar bulursan yine getir!"
    };
    static readonly string[] SeedLines =
    {
        "Bol bereketli hasatlar!",
        "En güzel {0} tohumları bunlar!",
        "Ek, sula, bekle... gerisi kendiliğinden gelir.",
        "Hasatta beni de unutma!"
    };
    static readonly string[] FertilizerLines =
    {
        "Gübre toprağa can verir!",
        "Ekinlerin hızla büyüyecek, göreceksin."
    };

    readonly System.Collections.Generic.Dictionary<Vector2, GameObject> bubbles = new System.Collections.Generic.Dictionary<Vector2, GameObject>();

    void Speak(Vector2 at, string[] lines, string name, bool aboveShopBox = false)
    {
        if (background_rt == null) return;
        string line = lines[Random.Range(0, lines.Length)];
        line = line.Replace("{ad}", ZesnaGuide.PlayerName); // oyuncunun adı
        line = name != null ? string.Format(line, name) : line.Replace("{0}", "");

        // Aynı dükkanın eski balonu hâlâ duruyorsa kaldır, üst üste binmesin
        if (bubbles.TryGetValue(at, out var old) && old != null) Destroy(old);
        if (bubbleSprite == null) CreateBubbleSprites();

        // Dükkan penceresi ekranın ortasında; ortadaki dükkanın balonu pencerenin üstüne biner.
        // Bu yüzden istenirse balon pencerenin üst kenarına, dışarıya yerleşir.
        bool onBox = aboveShopBox && currentShopBox != null;
        var bubble = new GameObject("SpeechBubble", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bubble.transform.SetParent(onBox ? currentShopBox : background_rt, false);
        bubble.sprite = bubbleSprite;
        bubble.type = Image.Type.Sliced;
        bubble.raycastTarget = false;
        if (!onBox)
        {
            // Köy resminin üstünde ama karartılmış dükkan ekranının da önünde görünsün
            var canvas = bubble.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 500;
        }
        var rt = bubble.rectTransform;
        rt.anchorMin = rt.anchorMax = onBox ? new Vector2(0.5f, 1f) : at;
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, onBox ? 28f : 26f);
        rt.sizeDelta = new Vector2(320f, 86f);

        // Alttaki sivri uç (balonun kenar çizgisinin üstüne biner, birleşim yeri görünmez)
        var tail = new GameObject("Tail", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tail.transform.SetParent(bubble.transform, false);
        tail.sprite = tailSprite;
        tail.raycastTarget = false;
        UIFactory.Place(tail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 6f), new Vector2(36f, 28f));

        var text = UIFactory.CreateText("Text", bubble.transform, line, 20f);
        text.color = new Color(0.3f, 0.2f, 0.1f);
        UIFactory.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(18f, 8f);
        text.rectTransform.offsetMax = new Vector2(-18f, -8f);

        bubbles[at] = bubble.gameObject;
        StartCoroutine(BubbleLife(bubble.gameObject));
    }

    // Yuvarlak köşeli, kenar çizgili balon ve sivri uç görselleri koddan çizilir
    static Sprite bubbleSprite, tailSprite;
    static readonly Color BubbleFill = new Color(1f, 0.98f, 0.92f);
    static readonly Color BubbleLine = new Color(0.45f, 0.3f, 0.15f);
    const float LineWidth = 3f;

    static void CreateBubbleSprites()
    {
        // Balon: 96x96 yuvarlak köşeli kare, köşeler bozulmadan esnesin diye 9-slice (kenar 40 piksel)
        const int n = 96; const float r = 38f;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Yuvarlak köşeli dikdörtgene uzaklık (içeride negatif)
                float qx = Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - 1f - r);
                float qy = Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - 1f - r);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                px[y * n + x] = Shade(d);
            }
        bubbleSprite = MakeSprite(px, n, n, new Vector4(40f, 40f, 40f, 40f));

        // Uç: aşağıyı gösteren üçgen; üst kenarı açık (balonun içine karışır)
        const int w = 36, h = 28;
        var tp = new Color[w * h];
        Vector2 a = new Vector2(0f, h), b = new Vector2(w, h), c = new Vector2(w / 2f, 0f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Max(EdgeDistance(p, a, c), EdgeDistance(p, c, b)); // iki eğik kenar
                Color col = Shade(d);
                if (y >= h - 7) { col.r = BubbleFill.r; col.g = BubbleFill.g; col.b = BubbleFill.b; } // balonun içine giren kısımda çizgi olmasın
                tp[y * w + x] = col;
            }
        tailSprite = MakeSprite(tp, w, h, Vector4.zero);
    }

    // Kenara uzaklığa göre renk: içi krem, kenarda kahverengi çizgi, dışı saydam (kenarlar yumuşatılmış)
    static Color Shade(float d)
    {
        float alpha = Mathf.Clamp01(0.5f - d);
        Color c = Color.Lerp(BubbleFill, BubbleLine, Mathf.Clamp01(d + LineWidth + 0.5f));
        c.a = alpha;
        return c;
    }

    // p noktasının a→b kenarına işaretli uzaklığı (üçgenin dışında pozitif)
    static float EdgeDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 e = (b - a).normalized;
        Vector2 normal = new Vector2(e.y, -e.x);
        return Vector2.Dot(p - a, normal);
    }

    static Sprite MakeSprite(Color[] px, int w, int h, Vector4 border)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    IEnumerator BubbleLife(GameObject bubble)
    {
        var group = bubble.AddComponent<CanvasGroup>();
        var t = bubble.transform;
        // Pıt diye büyüyerek açılır
        for (float k = 0f; k < 0.25f; k += Time.unscaledDeltaTime)
        {
            if (bubble == null) yield break;
            float x = k / 0.25f;
            t.localScale = Vector3.one * (x < 0.7f ? Mathf.Lerp(0f, 1.1f, x / 0.7f) : Mathf.Lerp(1.1f, 1f, (x - 0.7f) / 0.3f));
            yield return null;
        }
        if (bubble == null) yield break;
        t.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(3f);
        for (float k = 0f; k < 0.4f; k += Time.unscaledDeltaTime)
        {
            if (bubble == null) yield break;
            group.alpha = 1f - k / 0.4f;
            yield return null;
        }
        if (bubble != null) Destroy(bubble);
    }

    // ---------- Köyün üç sahnesi: sol (giriş) – orta (meydan) – sağ (fırın) ----------
    static readonly Rect BoardArea = new Rect(0.22f, 0.40f, 0.27f, 0.40f);     // sol sahnede ilan panosu
    static readonly Rect SeaPathArea = new Rect(0.00f, 0.33f, 0.13f, 0.13f);   // sol sahnede soldan çıkan toprak yol (sahile iner)
    static readonly Rect SignpostArea = new Rect(0.03f, 0.50f, 0.08f, 0.23f);  // sol sahnede yön tabelası
    static readonly Rect BakeryArea = new Rect(0.0f, 0.38f, 0.43f, 0.60f);     // sağ sahnede fırın

    RectTransform strip;                 // üç sahne yan yana bunun içinde, kaydırınca bu hareket eder
    readonly VillageLife[] lives = new VillageLife[3];
    readonly RectTransform[] pages = new RectTransform[3];
    readonly CanvasGroup[] pageGroups = new CanvasGroup[3];
    int scene = 1;                       // 0 sol, 1 orta, 2 sağ
    float scenePos = 1f;                 // kayarken ara değer alır
    Button leftArrow, rightArrow;
    float edgeTimer;

    void Build()
    {
        // Siyah zemin
        var black = UIFactory.CreatePanel("Village", UIRoot.Instance.MenuLayer, Color.black);
        UIFactory.Stretch(black.rectTransform);
        root = black.gameObject;

        strip = UIFactory.CreateRect("Strip", black.transform);
        UIFactory.Stretch(strip);
        scene = 1; scenePos = 1f;

        // Orta: meydan
        var center = CreatePage(1, background, VillageLife.Center);
        background_rt = center;
        lives[1].Init(VillageLife.Center, pinwheel, pinwheelBackground, flags);
        CreateHotspot(center, CollectorArea, "Koleksiyoncu", () => OpenShop(Shop.Collector));
        CreateHotspot(center, SeedShopArea, "Tohumcu", () => OpenShop(Shop.Seeds));
        bool decorLocked = CurrentLevel() < decorationUnlockLevel;
        CreateHotspot(center, DecorArea, decorLocked ? "Süs Dükkanı (Kilitli)" : "Süs Dükkanı", () => OpenShop(Shop.Decor));
        lives[1].BringPropsToFront(); // fıskiye, çiçek ve kuş evi tıklamaları dükkanların önünde olsun

        // Sol: köy girişi ve ilan panosu
        if (leftBackground != null)
        {
            var left = CreatePage(0, leftBackground, VillageLife.Left);
            lives[0].Init(VillageLife.Left, null, null, null);
            CreateHotspot(left, BoardArea, "İlan Panosu", () =>
            {
                if (QuestBoard.IsUnlocked) OpenShop(Shop.Board);
                else GameEvents.RaiseToast($"Hasan Amca panoya henüz bir şey asmadı. Level {QuestBoard.UnlockLevel}'de gel!");
            });
            CreateHotspot(left, SignpostArea, "Çiftliğe dön (V)", Close);
            // Sahile inen yol: Fatma Teyze (BalanceSettings.fisherLevel'de açılır)
            CreateHotspot(left, SeaPathArea, FisherPanel.IsUnlocked ? "Sahil (Fatma Teyze)" : "Sahil (Kapalı)", () =>
            {
                if (FisherPanel.IsUnlocked) FisherPanel.Instance?.Open();
                else GameEvents.RaiseToast($"Sahil yolu Level {BalanceSettings.Instance.fisherLevel}'de açılacak.");
            });
            lives[0].BringPropsToFront();
        }

        // Sağ: fırın, bank ve kuyu
        if (rightBackground != null)
        {
            bool bakeryOpenNow = CurrentLevel() >= BalanceSettings.Instance.bakeryLevel && rightBackgroundOpen != null;
            var right = CreatePage(2, bakeryOpenNow ? rightBackgroundOpen : rightBackground, VillageLife.Right);
            lives[2].Init(VillageLife.Right, null, null, null);
            bool bakeryOpen = CurrentLevel() >= BalanceSettings.Instance.bakeryLevel;
            CreateHotspot(right, BakeryArea, bakeryOpen ? "Zesna'nın Fırını" : "Fırın (Yakında)", () =>
            {
                if (CurrentLevel() >= BalanceSettings.Instance.bakeryLevel) OpenShop(Shop.Bakery);   // fırın açılınca un alır
                else GameEvents.RaiseToast($"Fırın Level {BalanceSettings.Instance.bakeryLevel}'de açılacak, mis gibi kokular geliyor!");
            });
            lives[2].BringPropsToFront();
        }

        // Sahneler arası oklar (ekranın kenarlarında)
        leftArrow = CreateArrow(black.transform, true);
        rightArrow = CreateArrow(black.transform, false);
        UpdateArrows();

        // Üst bilgi ve geri dönüş butonu (ekrana bağlı, görsele değil)
        var top = UIFactory.CreateStyledPanel("TopBar", black.transform);
        UIFactory.Place(top.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(300f, 54f));
        coinText = UIFactory.CreateText("Coins", top.transform, "", 24f);
        UIFactory.Stretch(coinText.rectTransform);
        OnCoins(0);

        // Dükkan pencereleri bunun içine çizilir
        shopLayer = UIFactory.CreateRect("ShopLayer", black.transform);
        UIFactory.Stretch(shopLayer);

        // Çiftlikten yürüyerek geldiğimiz için köye girişten (sol sahne) başlarız; o yoksa meydandan
        scene = lives[0] != null && pages[0] != null && pages[0].parent == strip ? 0 : 1;
        scenePos = scene;
        pages[scene].SetAsLastSibling();
        UpdateArrows();
        UpdateStrip();
    }

    // Bir sahne: ekran genişliğinde bir sayfa. İçinde karartılmış dolgu, köy resmi ve efektler var.
    RectTransform CreatePage(int index, Sprite sprite, VillageLife.Layout layout)
    {
        // Sahneler üst üste durur; geçişte yeni sahne hafifçe kayarak eskisinin üstünde belirir (birleşim yeri görünmez)
        var page = UIFactory.CreateRect("Scene" + index, strip);
        UIFactory.Stretch(page);
        pages[index] = page;
        pageGroups[index] = page.gameObject.AddComponent<CanvasGroup>();

        float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 16f / 9f;

        // Ekran oranı resimle aynı değilse boşluklar siyah kalmasın: arkaya resmin büyütülmüş, karartılmış kopyası
        var fill = UIFactory.CreatePanel("BackgroundFill", page, new Color(0.35f, 0.35f, 0.35f, 1f));
        fill.sprite = sprite;
        UIFactory.Stretch(fill.rectTransform);
        var fillFit = fill.gameObject.AddComponent<AspectRatioFitter>();
        fillFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fillFit.aspectRatio = aspect;

        // Köy resmi: en-boy oranı korunur, tıklama alanları resmin çocuğu olduğu için hep doğru yerde kalır
        var bg = UIFactory.CreatePanel("Background", page, Color.white);
        bg.sprite = sprite;
        UIFactory.Stretch(bg.rectTransform);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; // dükkanlar hiç kesilmesin
        fit.aspectRatio = aspect;

        lives[index] = bg.gameObject.AddComponent<VillageLife>();
        return bg.rectTransform;
    }

    // ---------- Sahneler arası kayma ----------
    void GoToScene(int target)
    {
        if (target < 0 || target > 2 || lives[target] == null || target == scene) return;
        if (openShop != Shop.None || transitioning) return;
        scene = target;
        pages[target].SetAsLastSibling(); // gidilen sahne en üstte belirsin
        UpdateArrows();
        StartCoroutine(ShortSteps());
    }

    // Zesna'nın köy turu çağırır
    public void ShowScene(int target)
    {
        if (target < 0 || target > 2 || lives[target] == null || target == scene) return;
        scene = target;
        pages[target].SetAsLastSibling();
        UpdateArrows();
        StartCoroutine(ShortSteps());
    }

    static readonly string[] SceneNames = { "Köy girişi", "Meydan", "Fırın" };

    void UpdateArrows()
    {
        bool hasLeft = scene > 0 && lives[scene - 1] != null;
        bool hasRight = scene < 2 && lives[scene + 1] != null;
        leftArrow.gameObject.SetActive(hasLeft);
        rightArrow.gameObject.SetActive(hasRight);
        if (hasLeft) SetArrowLabel(leftArrow, "<  " + SceneNames[scene - 1]);
        if (hasRight) SetArrowLabel(rightArrow, SceneNames[scene + 1] + "  >");
    }

    // Kenar okları: etiketlerle aynı ahşap görünüm, yarı saydam; üstüne gelince belirginleşir
    Button CreateArrow(Transform parent, bool left)
    {
        var tag = CreateLabel(parent, "");
        var rt = tag.rectTransform;
        UIFactory.Place(rt, new Vector2(left ? 0f : 1f, 0.5f), new Vector2(left ? 0f : 1f, 0.5f), new Vector2(left ? 16f : -16f, 0f), new Vector2(160f, 42f));
        tag.raycastTarget = true;
        var btn = tag.gameObject.AddComponent<Button>();
        btn.targetGraphic = tag;
        var colors = btn.colors;
        colors.normalColor = new Color(1f, 1f, 1f, 0.6f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = colors.normalColor;
        btn.colors = colors;
        btn.onClick.AddListener(() => GoToScene(scene + (left ? -1 : 1)));
        return btn;
    }

    static void SetArrowLabel(Button arrow, string label)
    {
        var text = arrow.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        text.text = label;
        var rt = (RectTransform)arrow.transform;
        rt.sizeDelta = new Vector2(Mathf.Max(120f, text.preferredWidth + 36f), rt.sizeDelta.y);
    }

    void UpdateStrip()
    {
        if (strip == null) return;
        float width = strip.rect.width;
        float k = Mathf.Clamp01(1f - Mathf.Abs(scenePos - scene)); // gidilen sahnenin görünürlüğü (0 → 1)
        for (int i = 0; i < 3; i++)
        {
            if (pages[i] == null) continue;
            // Yeni sahne yandan biraz kayarak gelir (ekran genişliğinin %15'i kadar); eski sahne yerinde durur
            float offset = i == scene ? (scene - scenePos) * 0.15f * width : 0f;
            pages[i].anchoredPosition = new Vector2(offset, 0f);

            float alpha;
            if (i == scene) alpha = k;                                   // yeni sahne yavaşça belirir
            else alpha = Mathf.Abs(scenePos - i) < 1f ? 1f : 0f;          // eski sahne altında olduğu gibi durur
            pageGroups[i].alpha = alpha;
            pageGroups[i].blocksRaycasts = i == scene;                   // sadece gidilen sahneye tıklanır
            if (lives[i] != null) lives[i].SetActiveScene(alpha > 0f);   // görünmeyenler çalışmasın
        }
    }

    // Kayarken kısa bir yürüme sesi
    IEnumerator ShortSteps()
    {
        AudioClip clip = footstepClips == null ? null : System.Array.Find(footstepClips, c => c != null && c.length > 1.5f);
        if (clip == null || stepSource.isPlaying) yield break;
        stepSource.clip = clip;
        stepSource.pitch = 1f;
        stepSource.volume = footstepsVolume * GameSettings.Current.sfxVolume;
        stepSource.Play();
        SetTime(stepSource, Random.Range(0f, clip.length - 1.5f));
        yield return new WaitForSecondsRealtime(0.6f);
        yield return FadeOutSteps();
    }

    // Klavye (A/D, ok tuşları) ve fareyi ekranın kenarında bekletme ile kayma
    void UpdateSceneInput()
    {
        if (!IsOpen || transitioning || strip == null) return;

        float dt = Time.unscaledDeltaTime;
        scenePos = Mathf.Lerp(scenePos, scene, 1f - Mathf.Exp(-6f * dt));
        if (Mathf.Abs(scenePos - scene) < 0.001f) scenePos = scene;
        UpdateStrip();

        if (openShop != Shop.None || ZesnaGuide.IsShowing || FisherPanel.IsOpen) { edgeTimer = 0f; return; } // Zesna anlatırken sahneleri o değiştirir

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) GoToScene(scene - 1);
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) GoToScene(scene + 1);
        }

        var mouse = Mouse.current;
        if (mouse == null || Mathf.Abs(scenePos - scene) > 0.01f) { edgeTimer = 0f; return; }
        float x = mouse.position.ReadValue().x / Mathf.Max(1f, Screen.width);
        int dir = x < 0.02f ? -1 : x > 0.98f ? 1 : 0;
        if (dir == 0) { edgeTimer = 0f; return; }
        edgeTimer += dt;
        if (edgeTimer > 0.5f) { edgeTimer = 0f; GoToScene(scene + dir); }
    }

    // FisherPanel da aynı ahşap tabelalı tıklama alanlarını kullanır
    public void AddHotspot(RectTransform parent, Rect area, string title, UnityEngine.Events.UnityAction onClick) => CreateHotspot(parent, area, title, onClick);

    // Sahile inince köyün uğultusu susar, dönünce geri gelir
    public void SetAmbienceMuted(bool muted)
    {
        float v = GameSettings.Current.sfxVolume;
        ambienceSource.volume = muted ? 0f : ambienceVolume * v;
        distantSource.volume = muted ? 0f : distantStepsVolume * v;
    }

    void CreateHotspot(RectTransform parent, Rect area, string title, UnityEngine.Events.UnityAction onClick)
    {
        // Görünmez tıklama alanı (kutusu hiç görünmez, sahnenin bütünlüğü bozulmasın)
        var img = UIFactory.CreatePanel("Shop_" + title, parent, new Color(1f, 1f, 1f, 0f));
        var rt = img.rectTransform;
        rt.anchorMin = area.min;
        rt.anchorMax = area.max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var btn = img.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);

        // İsim tabelası: iki iple asılı küçük ahşap tabela, rüzgârda hafifçe sallanır; fare üstüne gelince büyür
        var tag = CreateLabel(img.transform, title);
        tag.rectTransform.pivot = new Vector2(0.5f, 1f); // ipler üstte, tabela üstünden sallanır
        UIFactory.Place(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 8f), tag.rectTransform.sizeDelta);
        AddRopes(tag.rectTransform);
        var hover = img.gameObject.AddComponent<VillageHoverLabel>();
        hover.sign = tag.rectTransform;
        hover.phase = Random.value * 10f;
    }

    // Ahşap tabela: koddan çizilmiş tahta dokusu, koyu kenar çizgisi ve köşelerde çiviler; yazı koyu kahve
    Image CreateLabel(Transform parent, string title)
    {
        if (woodSprite == null) woodSprite = MakeWoodSign();
        var tag = new GameObject("Sign", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tag.transform.SetParent(parent, false);
        tag.sprite = woodSprite;
        tag.type = Image.Type.Sliced;
        tag.color = Color.white;
        tag.raycastTarget = false;
        var text = UIFactory.CreateText("Title", tag.transform, title, 22f);
        text.color = new Color(0.27f, 0.14f, 0.05f);
        text.fontStyle = TMPro.FontStyles.Bold;
        UIFactory.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(14f, 2f);
        text.rectTransform.offsetMax = new Vector2(-14f, -2f);
        tag.rectTransform.sizeDelta = new Vector2(Mathf.Max(120f, text.preferredWidth + 44f), 46f);
        return tag;
    }

    // Tabelanın üstündeki iki ip
    static void AddRopes(RectTransform sign)
    {
        for (int i = 0; i < 2; i++)
        {
            var rope = UIFactory.CreatePanel("Rope", sign, new Color(0.3f, 0.2f, 0.12f, 1f));
            rope.raycastTarget = false;
            float x = i == 0 ? 0.22f : 0.78f;
            UIFactory.Place(rope.rectTransform, new Vector2(x, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -3f), new Vector2(3f, 16f));
            rope.transform.SetAsFirstSibling(); // tabelanın arkasında kalsın
        }
    }

    static Sprite woodSprite;

    static Sprite MakeWoodSign()
    {
        const int n = 64; const float r = 10f;
        Color light = new Color(0.86f, 0.64f, 0.38f), dark = new Color(0.72f, 0.5f, 0.28f), line = new Color(0.32f, 0.18f, 0.08f);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - 1f - r);
                float qy = Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - 1f - r);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;

                // Tahta damarları: yatay dalgalı çizgiler
                float grain = Mathf.Sin(y * 0.9f + Mathf.Sin(x * 0.15f) * 1.5f) * 0.5f + 0.5f;
                Color c = Color.Lerp(light, dark, grain * 0.45f);
                // Kenara yakın yerler biraz koyu (kabartma etkisi), en dışta kalın kahve çizgi
                c = Color.Lerp(c, dark * 0.85f, Mathf.Clamp01((d + 7f) / 5f));
                c = Color.Lerp(c, line, Mathf.Clamp01(d + 3.5f));
                // Köşelerde çiviler
                foreach (var nail in new[] { new Vector2(10, 10), new Vector2(n - 10, 10), new Vector2(10, n - 10), new Vector2(n - 10, n - 10) })
                {
                    float nd = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), nail);
                    c = Color.Lerp(c, new Color(0.35f, 0.33f, 0.3f), Mathf.Clamp01(2.6f - nd));
                }
                c.a = Mathf.Clamp01(0.5f - d);
                px[y * n + x] = c;
            }
        return MakeSprite(px, n, n, new Vector4(18f, 18f, 18f, 18f));
    }

    void OnCoins(int _)
    {
        if (coinText == null) return;
        coinText.text = EconomyManager.Instance != null ? $"Coin: {EconomyManager.Instance.Coins}" : "Coin: -";
    }

    // ---------- Dükkanlar ----------
    void OpenShop(Shop shop)
    {
        openShop = shop;
        RefreshShop();
    }

    void CloseShop()
    {
        openShop = Shop.None;
        RefreshShop();
    }

    void RefreshShop()
    {
        if (!IsOpen || shopLayer == null) return;
        foreach (Transform child in shopLayer) Destroy(child.gameObject);
        if (openShop == Shop.None) return;

        // Arkadaki köye tıklanmasın diye yarı saydam örtü
        var dim = UIFactory.CreatePanel("Dim", shopLayer, new Color(0f, 0f, 0f, 0.45f));
        UIFactory.Stretch(dim.rectTransform);

        switch (openShop)
        {
            case Shop.Collector: BuildCollector(dim.transform); break;
            case Shop.Seeds: BuildSeeds(dim.transform); break;
            case Shop.Decor: BuildDecor(dim.transform); break;
            case Shop.Board: BuildBoard(dim.transform); break;
            case Shop.Bakery: BuildBakery(dim.transform); break;
        }
    }

    // Ortak dükkan kutusu: başlık + alt alta satırlar + "Geri" butonu
    RectTransform CreateShopBox(Transform parent, string title, string subtitle, int rows)
    {
        float height = 170f + rows * 58f;
        var box = UIFactory.CreateStyledPanel("Box", parent);
        currentShopBox = box.rectTransform;
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, height));

        var t = UIFactory.CreateText("Title", box.transform, title, 32f);
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(580f, 44f));
        var s = UIFactory.CreateText("Subtitle", box.transform, subtitle, 18f);
        UIFactory.Place(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(580f, 30f));

        var back = UIFactory.CreateButton("Back", box.transform, "Geri", 22f, CloseShop);
        UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(160f, 44f));
        return box.rectTransform;
    }

    // Bir satır: solda yazı, sağda buton (buton yoksa sadece yazı)
    void CreateRow(RectTransform box, int index, string text, string buttonLabel, bool interactable, UnityEngine.Events.UnityAction onClick)
    {
        float y = -100f - index * 58f;
        var label = UIFactory.CreateText("Row" + index, box, text, 22f, TMPro.TextAlignmentOptions.Left);
        UIFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(400f, 48f));

        if (buttonLabel == null) return;
        var btn = UIFactory.CreateButton("Buy" + index, box, buttonLabel, 20f, onClick);
        UIFactory.Place((RectTransform)btn.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, y), new Vector2(150f, 48f));
        btn.interactable = interactable;
    }

    void BuildCollector(Transform parent)
    {
        var cm = CollectionManager.Instance;
        int n = cm != null && cm.cards != null ? cm.cards.Length : 0;
        int price = cm != null ? cm.sellPrice : 0;
        var box = CreateShopBox(parent, "Koleksiyoncu", $"Tamamlanan kartlarını {price} coin'e alırım!", Mathf.Max(n, 1));

        if (n == 0) { CreateRow(box, 0, "Koleksiyon bulunamadı.", null, false, null); return; }

        for (int i = 0; i < n; i++)
        {
            int card = i;
            bool owned = cm.IsOwned(i);
            string status = owned ? "<color=#8FE08F>Tamamlandı</color>" : $"{cm.GetPieces(i)}/{cm.piecesPerCard} parça";
            CreateRow(box, i, $"{cm.cards[i].title}  <size=80%>{status}</size>",
                owned ? $"Sat ({price})" : "Eksik", owned, () =>
                {
                    if (cm.Sell(card)) Speak(CollectorBubble, CollectorLines, cm.cards[card].title);
                });
        }
    }

    void BuildSeeds(Transform parent)
    {
        var si = SeedInventory.Instance;
        int n = si != null ? si.Crops.Count : 0;
        var thief = ThiefSpawner.Instance;
        int extraRows = thief != null ? 3 : 2;   // gübre, değirmen (+ depo kilidi)
        var box = CreateShopBox(parent, "Tohumcu", $"{seedPackSize}'li paketler tek tek almaktan %{Mathf.RoundToInt(seedPackDiscount * 100)} ucuz", Mathf.Max(n, 1) + extraRows);

        for (int i = 0; i < n; i++)
        {
            CropData crop = si.Crops[i];
            if (crop == null) continue;
            int price = SeedPackPrice(crop);
            CreateRow(box, i, $"{UIFactory.ItemName(crop.itemType)} tohumu x{seedPackSize}  <size=80%>(elinde {si.GetSeedCount(crop)})</size>",
                $"Al ({price})", CanAfford(price), () => BuySeeds(crop));
        }

        if (n == 0) { CreateRow(box, 0, "<size=80%>Sahnede tohum listesi (SeedInventory) yok.</size>", null, false, null); n = 1; }

        int fert = InventoryManager.Instance != null ? InventoryManager.Instance.GetCount(ItemType.Fertilizer) : 0;
        CreateRow(box, n, $"{UIFactory.ItemName(ItemType.Fertilizer)} x1  <size=80%>(depoda {fert})</size>",
            $"Al ({fertilizerPrice})", CanAfford(fertilizerPrice), BuyFertilizer);

        // Un değirmeni: seviyesi gelmeden görünür ama alınamaz; alınınca çiftlikte kendiliğinden kurulur
        int millRow = n + (thief != null ? 2 : 1);
        int millLevel = BalanceSettings.Instance.millLevel, millPrice = BalanceSettings.Instance.millPrice;
        if (FlourMill.Owned) CreateRow(box, millRow, "Un değirmeni  <size=80%><color=#8FE08F>kuruldu</color></size>", null, false, null);
        else if (CurrentLevel() < millLevel) CreateRow(box, millRow, "Un değirmeni  <size=80%>(buğdayı una çevirir)</size>", $"Level {millLevel}", false, () => { });
        else CreateRow(box, millRow, "Un değirmeni  <size=80%>(buğdayı una çevirir)</size>", $"Al ({millPrice})", CanAfford(millPrice), BuyMill);

        // Depo kilidi: bir kez alınır, hırsız daha seyrek gelir
        if (thief != null)
        {
            if (thief.HasLock) CreateRow(box, n + 1, "Depo kilidi  <size=80%><color=#8FE08F>takılı</color></size>", "Sök", true,
                () => { thief.RemoveLock(); RefreshShop(); });   // hırsız gelsin isteyen oyuncu çıkarabilir
            else CreateRow(box, n + 1, "Depo kilidi  <size=80%>(hırsız daha seyrek gelir)</size>",
                $"Al ({thief.LockPrice})", CanAfford(thief.LockPrice), () =>
                {
                    if (thief.TryBuyLock()) { Speak(SeedBubble, LockLines, null, true); RefreshShop(); }
                });
        }
    }

    void BuyMill()
    {
        int price = BalanceSettings.Instance.millPrice;
        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpend(price)) { GameEvents.RaiseToast("Yeterli coin yok."); return; }
        FlourMill.SetOwned(true);
        GameEvents.RaiseToast(FlourMill.Instance != null ? "Değirmen çiftliğine kuruldu!" : "Değirmeni aldın (bu sahnede değirmen yok)");
        Speak(SeedBubble, MillLines, null, true);
        ZesnaGuide.Instance?.OnMillBought();   // çiftliğe dönünce Zesna değirmeni anlatır
        RefreshShop();
    }

    static readonly string[] MillLines =
    {
        "Hayırlı olsun, değirmenin çiftliğine kuruldu bile!",
        "Bol unlu günler! Unlarını biriktir, Zesna'nın fırını yakında açılıyor."
    };

    // Zesna'nın fırını: un alır
    void BuildBakery(Transform parent)
    {
        int price = BalanceSettings.Instance.flourPrice;
        int have = Count(ItemType.Flour);
        var box = CreateShopBox(parent, "Zesna'nın Fırını", $"Unun çuvalını {price} coin'e alırım!", 2);
        CreateRow(box, 0, $"{UIFactory.ItemName(ItemType.Flour)} x1  <size=80%>(depoda {have})</size>", $"Sat ({price})", have >= 1, () => SellFlour(1));
        CreateRow(box, 1, $"Hepsini sat  <size=80%>({have} çuval)</size>", $"Sat ({have * price})", have >= 1, () => SellFlour(Count(ItemType.Flour)));
    }

    void SellFlour(int amount)
    {
        var inv = InventoryManager.Instance;
        if (inv == null || amount <= 0 || !inv.TryRemove(ItemType.Flour, amount)) { GameEvents.RaiseToast("Depoda un yok."); return; }
        int coins = amount * BalanceSettings.Instance.flourPrice;
        EconomyManager.Instance?.AddCoins(coins);
        DaySummary.AddCoins(coins);
        ProgressionManager.Instance?.AddXP(5 * amount);
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.CashRegister);
        GameEvents.RaiseToast($"Zesna {amount} çuval unu {coins} coin'e aldı. \"Senin unundan ekmek yapacağım {ZesnaGuide.PlayerName}!\"");
        RefreshShop();
    }

    static readonly string[] LockLines =
    {
        "Sağlam kilittir, hiçbir hırsız açamaz!",
        "Artık geceleri rahat uyursun."
    };

    // İlan panosu: Hasan Amca'nın bugünkü görevleri (QuestBoard)
    void BuildBoard(Transform parent)
    {
        var qb = QuestBoard.Instance;
        int n = qb != null ? qb.Quests.Count : 0;
        // Her görev iki satır (görev + ödül), bu yüzden kutu biraz daha uzun
        var box = CreateShopBox(parent, "İlan Panosu", "Hasan Amca'nın bugünkü işleri. Yarın yenileri asılır!", Mathf.Max(1, Mathf.CeilToInt(n * 1.45f)));
        if (n == 0) { CreateRow(box, 0, "Bugün panoda iş yok, yarın tekrar bak.", null, false, null); return; }

        for (int i = 0; i < n; i++)
        {
            var q = qb.Quests[i];
            float y = -96f - i * 84f;
            string status = q.claimed ? "  <color=#8FE08F>✔ Alındı</color>"
                          : q.kind == QuestBoard.Kind.Deliver ? $"  <size=85%>(depoda {Count(q.item)})</size>"
                          : $"  <size=85%>({q.progress}/{q.target})</size>";
            var label = UIFactory.CreateText("Quest" + i, box, $"{QuestBoard.Describe(q)}{status}\n<size=80%><color=#F2D27A>Ödül: {QuestBoard.RewardText(q)}</color></size>", 21f, TMPro.TextAlignmentOptions.Left);
            UIFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(410f, 76f));

            if (q.claimed) continue;
            string btnLabel; bool can; UnityEngine.Events.UnityAction act;
            if (q.kind == QuestBoard.Kind.Deliver && !q.Done) { btnLabel = "Teslim et"; can = qb.CanDeliver(q); act = () => qb.Deliver(q); }
            else if (q.Done) { btnLabel = "Ödülü al"; can = true; act = () => qb.Claim(q); }
            else { btnLabel = "Devam ediyor"; can = false; act = () => { }; }
            var btn = UIFactory.CreateButton("Do" + i, box, btnLabel, 19f, act);
            UIFactory.Place((RectTransform)btn.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, y - 12f), new Vector2(150f, 48f));
            btn.interactable = can;
        }
    }

    static int Count(ItemType t) => InventoryManager.Instance != null ? InventoryManager.Instance.GetCount(t) : 0;

    void BuildDecor(Transform parent)
    {
        bool locked = CurrentLevel() < decorationUnlockLevel;
        var box = CreateShopBox(parent, "Süs Dükkanı",
            locked ? $"Level {decorationUnlockLevel}'de açılır" : "Yeni süsler yolda!", 1);
        CreateRow(box, 0, locked ? $"Şu anki level: {CurrentLevel()}" : "Dükkan şimdilik boş, yakında gel!", null, false, null);
    }

    // ---------- Satın alma ----------
    int SeedPackPrice(CropData crop) =>
        Mathf.Max(1, Mathf.RoundToInt(crop.seedCost * seedPackSize * (1f - seedPackDiscount)));

    static bool CanAfford(int price) => EconomyManager.Instance == null || EconomyManager.Instance.CanAfford(price);

    static int CurrentLevel() => ProgressionManager.Instance != null ? ProgressionManager.Instance.Level : 1;

    void BuySeeds(CropData crop)
    {
        int price = SeedPackPrice(crop);
        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpend(price))
        {
            GameEvents.RaiseToast("Yeterli coin yok.");
            return;
        }
        SeedInventory.Instance.AddSeeds(crop, seedPackSize);
        GameEvents.RaiseToast($"{seedPackSize} {UIFactory.ItemName(crop.itemType)} tohumu aldın");
        GameEvents.RaiseItemsChanged(); // hotbar ve dükkan yenilensin
        Speak(SeedBubble, SeedLines, UIFactory.ItemName(crop.itemType), true);
    }

    void BuyFertilizer()
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return;
        if (!CanAfford(fertilizerPrice)) { GameEvents.RaiseToast("Yeterli coin yok."); return; }
        if (!inv.TryAdd(ItemType.Fertilizer, 1)) { GameEvents.RaiseToast("Ambarda yer yok."); return; }
        EconomyManager.Instance?.TrySpend(fertilizerPrice);
        GameEvents.RaiseToast("1 gübre aldın");
        Speak(SeedBubble, FertilizerLines, null, true);
    }
}

// Köy tabelaları: rüzgârda hafifçe sallanır, fare tıklama alanının üstüne gelince büyüyüp öne eğilir (köy penceresi kullanır)
public class VillageHoverLabel : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    public RectTransform sign;
    public float phase;
    bool hover;
    float k;   // 0 normal, 1 fare üstünde

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => hover = true;
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => hover = false;
    void OnDisable() => hover = false;

    void Update()
    {
        if (sign == null) return;
        float t = Time.unscaledTime;
        k = Mathf.MoveTowards(k, hover ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        float sway = Mathf.Sin(t * 1.6f + phase) * (1.5f + 2.5f * k);
        sign.localEulerAngles = new Vector3(0f, 0f, sway);
        float s = 1f + 0.12f * k;
        sign.localScale = new Vector3(s, s, 1f);
    }
}
