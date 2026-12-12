using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ana menüyü canlandırır (2. Kişi, 3. Kişi'nin isteğiyle; MenuPanel'in dosyasına dokunmadan dışarıdan ekler):
//  - Menüdeki düğmeler ahşap tabela olur. Fareyle üstüne gelince hafifçe büyüyüp sallanır, tıklayınca ahşap "tak" sesi çıkar.
//  - Oyun başlamadan önce açılış ekranı: tam ekran çiftlik resmi, dönen değirmen pervanesi, başlık ve yazı düğmeler.
// Resimler ve ses Resources/MenuDecor klasöründen yüklenir. VillagePanel bu bileşeni kendi objesine ekler.
public class MenuDecor : MonoBehaviour
{
    Transform menuRoot;
    bool decorated;
    Sprite sign;
    AudioClip click;
    AudioSource source;

    // Açılış ekranı (oyun başlamadan önceki menü): tam ekran çiftlik resmi, sağda başlık ve yazı düğmeler
    Sprite titleBg;
    Image dim, boxImg, bgImg, shade, sunGlow;
    RectTransform box, bgRect, mainView, sparkLayer;
    TMPro.TextMeshProUGUI title;
    GameObject resume;
    bool? titleMode;                                    // şu an hangi görünümde (null: henüz uygulanmadı)
    Color dimColor; Vector2 boxAnchor, boxPivot, boxPos, titleRectSize; float titleSize; Color titleColor;
    readonly List<Button> mainButtons = new List<Button>();
    readonly List<RectTransform> sparks = new List<RectTransform>();
    // Açılış ekranının alt satırı (örnekteki gibi): solda telif, sağda sürüm. İstediğin gibi değiştir.
    const string FooterText = "© 2026 ZESNA · Tüm hakları saklıdır.";
    const string VersionText = "Sürüm 1.0";
    TMPro.TextMeshProUGUI footer, version;
    RectTransform sails;
    Vector2 titlePos;
    TMPro.TMP_FontAsset titleFont;                     // açılış ekranının yazı tipi (Cherry Bomb One)
    readonly Dictionary<TMPro.TextMeshProUGUI, TMPro.TMP_FontAsset> oldFonts = new Dictionary<TMPro.TextMeshProUGUI, TMPro.TMP_FontAsset>();
    readonly Dictionary<TMPro.TextMeshProUGUI, Material> oldMaterials = new Dictionary<TMPro.TextMeshProUGUI, Material>();

    void Awake()
    {
        sign = Resources.Load<Sprite>("MenuDecor/wood_sign");
        click = Resources.Load<AudioClip>("MenuDecor/wood_click");
        titleBg = Resources.Load<Sprite>("MenuDecor/title_bg");
        // Yazı tipi dosyasından çalışırken TextMeshPro yazı tipi oluşturulur (harfler gerektikçe eklenir; Türkçe harfler var)
        titleFont = LoadingScreen.TitleFont;              // yükleme ekranıyla aynı yazı tipi (tek kopya)
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
    }

    void Update()
    {
        // MenuPanel menüsünü kendi Start'ında kurar; hazır olunca bir kez süsleriz
        if (!decorated)
        {
            if (UIRoot.Instance == null) return;
            menuRoot = UIRoot.Instance.MenuLayer.Find("Menu");
            if (menuRoot == null || menuRoot.Find("Box") == null) return;
            Decorate();
            decorated = true;
        }
        if (menuRoot == null || !menuRoot.gameObject.activeInHierarchy) return;
        UpdateTitleScreen();
        UpdatePanel();
    }

    void Decorate()
    {
        // Düğmeler (Ayarlar ve Nasıl Oynanır sayfalarındakiler dahil)
        if (sign != null)
            foreach (var button in menuRoot.GetComponentsInChildren<Button>(true))
            {
                var img = button.GetComponent<Image>();
                if (img == null) continue;
                img.sprite = sign;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                float h = ((RectTransform)button.transform).rect.height;
                img.pixelsPerUnitMultiplier = sign.rect.height / Mathf.Max(30f, h > 1f ? h : 62f);   // çiviler küçülsün, tahta düğmeye otursun
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 0.95f, 0.85f);
                colors.pressedColor = new Color(0.85f, 0.75f, 0.6f);
                colors.selectedColor = Color.white;
                button.colors = colors;
                foreach (var t in button.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                {
                    t.color = new Color(0.33f, 0.18f, 0.07f);   // koyu kahve, tahtanın üstünde okunur
                    t.fontStyle |= TMPro.FontStyles.Bold;
                }
                button.gameObject.AddComponent<SignWobble>();
                button.onClick.AddListener(PlayClick);
            }

        // "Yeni Oyun": kayıt varsa önce onay sorulur, sonra kısa yükleme ekranı
        foreach (var b in menuRoot.GetComponentsInChildren<Button>(true))
            if (b.name == "Yeni Oyun") HookNewGame(b);

        PrepareTitleScreen();
        PreparePanel();
    }

    static Image MakeImg(RectTransform parent, string name, Sprite sprite)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        return img;
    }

    // ---------- Açılış ekranı ----------
    void PrepareTitleScreen()
    {
        dim = menuRoot.GetComponent<Image>();
        box = menuRoot.Find("Box") as RectTransform;
        boxImg = box != null ? box.GetComponent<Image>() : null;
        var t = box != null ? box.Find("Title") : null;
        title = t != null ? t.GetComponent<TMPro.TextMeshProUGUI>() : null;
        var devam = menuRoot.GetComponentsInChildren<Button>(true);
        foreach (var b in devam) if (b.name == "Devam") { resume = b.gameObject; mainView = b.transform.parent as RectTransform; }
        if (mainView != null) foreach (Transform c in mainView) { var b = c.GetComponent<Button>(); if (b != null) mainButtons.Add(b); }
        if (dim == null || box == null || title == null || mainView == null || titleBg == null) return;

        dimColor = dim.color; boxAnchor = box.anchorMin; boxPivot = box.pivot; boxPos = box.anchoredPosition;
        titleSize = title.fontSize; titleColor = title.color; titleRectSize = title.rectTransform.sizeDelta; titlePos = title.rectTransform.anchoredPosition;

        // Tam ekran resim (ekranı en-boy oranını bozmadan kaplar), menünün en arkasında
        var bgGo = new GameObject("TitleBackground", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
        bgGo.transform.SetParent(menuRoot, false);
        bgGo.transform.SetSiblingIndex(0);
        bgImg = bgGo.GetComponent<Image>(); bgImg.sprite = titleBg; bgImg.raycastTarget = false;
        bgRect = bgImg.rectTransform;
        var fit = bgGo.GetComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = titleBg.rect.width / titleBg.rect.height;

        // Değirmenin pervanesi: resimden ayrı, göbeğinin etrafında usul usul döner (resimde pervane yok)
        var sailSprite = Resources.Load<Sprite>("MenuDecor/title_sails");
        if (sailSprite != null)
        {
            var sl = MakeImg(bgRect, "Sails", sailSprite);
            sl.preserveAspect = false;
            sails = sl.rectTransform;
            const float W = 1672f, H = 941f, S = 224f;        // resmin piksel boyu; pervane göbeği (662, 168). Kanatlar evin çatısına değmesin diye küçük, kare resim
            sails.anchorMin = new Vector2((662f - S / 2f) / W, 1f - (168f + S / 2f) / H);
            sails.anchorMax = new Vector2((662f + S / 2f) / W, 1f - (168f - S / 2f) / H);
            sails.offsetMin = sails.offsetMax = Vector2.zero;
            sails.pivot = new Vector2(0.5f, 0.5f);            // göbek tam ortada

            // Evin çatısı değirmenin önünde: çatının kesilmiş kopyası kanatların üstüne konur,
            // böylece kanatlar evin arkasından geçer
            var frontSprite = Resources.Load<Sprite>("MenuDecor/title_front");
            if (frontSprite != null)
            {
                var front = MakeImg(bgRect, "HouseFront", frontSprite).rectTransform;   // resimde 380-800, 205-560 arası
                front.anchorMin = new Vector2(380f / W, 1f - 560f / H);
                front.anchorMax = new Vector2(800f / W, 1f - 205f / H);
                front.offsetMin = front.offsetMax = Vector2.zero;
            }

            // Göbek ayrı resim ve dönmez; sadece kanatlar döner
            var hubSprite = Resources.Load<Sprite>("MenuDecor/title_hub");
            if (hubSprite != null)
            {
                const float HS = 24f;
                var hub = MakeImg(bgRect, "Hub", hubSprite).rectTransform;
                hub.anchorMin = new Vector2((662f - HS / 2f) / W, 1f - (168f + HS / 2f) / H);
                hub.anchorMax = new Vector2((662f + HS / 2f) / W, 1f - (168f - HS / 2f) / H);
                hub.offsetMin = hub.offsetMax = Vector2.zero;
            }
        }

        // Güneşin parıltısı (resimdeki güneşin üstünde nefes alır gibi)
        sunGlow = MakeImg(bgRect, "SunGlow", GlowSprite());
        sunGlow.rectTransform.anchorMin = sunGlow.rectTransform.anchorMax = new Vector2(0.85f, 0.485f);
        sunGlow.preserveAspect = false;

        // Uçuşan polen ışıkları
        sparkLayer = UIFactory.CreateRect("Pollen", bgRect); UIFactory.Stretch(sparkLayer);
        for (int i = 0; i < 28; i++)
        {
            var p = MakeImg(sparkLayer, "Pollen", GlowSprite());
            p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(Random.value, Random.value);
            p.color = new Color(1f, 0.9f, 0.55f, 0f);
            sparks.Add(p.rectTransform);
        }

        // Sağ tarafı hafifçe koyulaştıran geçiş: yazılar açık gökyüzünde okunsun
        shade = UIFactory.CreatePanel("Shade", menuRoot, Color.white);
        shade.sprite = ShadeSprite(); shade.raycastTarget = false;
        UIFactory.Stretch(shade.rectTransform);
        shade.transform.SetSiblingIndex(1);

        // Alt satır: telif ve sürüm
        footer = UIFactory.CreateText("Footer", menuRoot, FooterText, 28f, TMPro.TextAlignmentOptions.Left);
        UIFactory.Place(footer.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 18f), new Vector2(1100f, 40f));
        version = UIFactory.CreateText("Version", menuRoot, VersionText, 28f, TMPro.TextAlignmentOptions.Right);
        UIFactory.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 18f), new Vector2(400f, 40f));
        foreach (var ft in new[] { footer, version })
        {
            if (titleFont != null) ft.font = titleFont;
            ft.raycastTarget = false;
            ft.color = new Color(1f, 0.95f, 0.85f, 0.85f);
            if (ft.fontSharedMaterial != null) { ft.outlineWidth = 0.2f; ft.outlineColor = new Color32(70, 35, 15, 255); }
        }
    }

    void UpdateTitleScreen()
    {
        if (bgImg == null || resume == null) return;
        bool start = !resume.activeSelf;          // "Devam" yoksa oyun henüz başlamamış: açılış ekranı
        if (titleMode != start) ApplyTitleMode(start);
        if (!start) return;

        float time = Time.unscaledTime;
        bgRect.localScale = Vector3.one * (1.02f + Mathf.Sin(time * 0.12f) * 0.02f);   // çok yavaş nefes alan resim
        if (sails != null) sails.localEulerAngles = new Vector3(0f, 0f, time * 14f);     // pervane usul usul döner
        float g = 0.5f + 0.5f * Mathf.Sin(time * 0.9f);
        sunGlow.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(260f, 320f, g);
        sunGlow.color = new Color(1f, 0.85f, 0.5f, Mathf.Lerp(0.35f, 0.55f, g));
        for (int i = 0; i < sparks.Count; i++)
        {
            var s = sparks[i];
            float k = (time * 0.025f + i * 0.137f) % 1f;                                    // aşağıdan yukarı süzülür
            float x = Mathf.Repeat(i * 0.317f + Mathf.Sin(time * 0.3f + i) * 0.03f, 1f);
            s.anchorMin = s.anchorMax = new Vector2(x, k);
            s.sizeDelta = Vector2.one * (6f + (i % 4) * 3f);
            s.GetComponent<Image>().color = new Color(1f, 0.9f, 0.55f, Mathf.Sin(k * Mathf.PI) * (0.4f + 0.4f * Mathf.Sin(time * 3f + i)));
        }
    }

    void ApplyTitleMode(bool start)
    {
        titleMode = start;
        bgImg.gameObject.SetActive(start);
        shade.gameObject.SetActive(start);
        footer.gameObject.SetActive(start);
        version.gameObject.SetActive(start);
        dim.color = start ? new Color(0f, 0f, 0f, 1f) : dimColor;    // resmin kenarında oyun görünmesin
        boxImg.enabled = !start;
        if (start)
        {
            box.anchorMin = box.anchorMax = new Vector2(0.77f, 0.55f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            SetFont(title, true);
            title.fontSize = 86f;
            title.rectTransform.sizeDelta = new Vector2(820f, 110f);
            title.rectTransform.anchoredPosition = titlePos + new Vector2(0f, 70f);   // başlık düğmelerden biraz yukarıda
            title.color = new Color(1f, 0.96f, 0.82f);
            title.outlineWidth = 0.22f; title.outlineColor = new Color32(90, 45, 20, 255);
        }
        else
        {
            box.anchorMin = box.anchorMax = boxAnchor; box.pivot = boxPivot; box.anchoredPosition = boxPos;
            SetFont(title, false);
            title.fontSize = titleSize; title.color = titleColor; title.rectTransform.sizeDelta = titleRectSize; title.rectTransform.anchoredPosition = titlePos;
        }
        // "Devam" açılışta gizli; ona dokunulmaz (gizliyken yazı tipi değişince oyunda yazısı bozuk çıkıyordu)
        foreach (var b in mainButtons) if (b.gameObject != resume) StyleMainButton(b, start);
    }

    // Açılışta düğmeler tabelasız, sadece yazı: fareyle üstüne gelince sarıya döner (TitleHover)
    void StyleMainButton(Button b, bool start)
    {
        var img = b.GetComponent<Image>();
        var text = b.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        var hover = b.GetComponent<TitleHover>();
        if (hover == null) hover = b.gameObject.AddComponent<TitleHover>();
        hover.enabled = start;
        if (start)
        {
            img.color = new Color(1f, 1f, 1f, 0f);        // tıklama alanı kalsın, tahta görünmesin
            if (text != null)
            {
                SetFont(text, true);
                text.fontSize = 38f;
                text.color = new Color(1f, 0.97f, 0.9f);
                text.outlineWidth = 0.25f; text.outlineColor = new Color32(80, 40, 15, 255);
                hover.text = text;
            }
        }
        else
        {
            img.color = Color.white;
            if (text != null) { SetFont(text, false); text.fontSize = 28f; text.color = new Color(0.33f, 0.18f, 0.07f); }
        }
    }

    // Açılışta Cherry Bomb One, oyun içinde eski yazı tipi
    void SetFont(TMPro.TextMeshProUGUI t, bool title)
    {
        if (titleFont == null || t == null) return;
        if (!oldFonts.ContainsKey(t)) { oldFonts[t] = t.font; oldMaterials[t] = t.fontSharedMaterial; }
        t.font = title ? titleFont : oldFonts[t];
        // Malzeme de yazı tipiyle birlikte değişmeli. Yoksa kenar çizgisi için oluşan malzeme eski yazı tipinin
        // harf dokusunu göstermeye devam ediyor ve oyun içindeki menü yazıları bozuk görünüyordu.
        var mat = title ? titleFont.material : oldMaterials[t];
        if (mat != null) t.fontSharedMaterial = mat;
        if (title) t.fontStyle &= ~TMPro.FontStyles.Bold;   // yazı tipi zaten kalın
        else t.fontStyle |= TMPro.FontStyles.Bold;
    }

    static Sprite glowSprite, shadeSprite;

    static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
            }
        tex.SetPixels(px); tex.Apply();
        return glowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // Soldan sağa: saydamdan hafif koyuya (sağdaki yazıların arkası)
    static Sprite ShadeSprite()
    {
        if (shadeSprite != null) return shadeSprite;
        const int w = 128, h = 4;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1);
            float a = Mathf.SmoothStep(0f, 0.32f, Mathf.InverseLerp(0.45f, 0.8f, u));
            for (int y = 0; y < h; y++) px[y * w + x] = new Color(0.12f, 0.05f, 0.08f, a);
        }
        tex.SetPixels(px); tex.wrapMode = TextureWrapMode.Clamp; tex.Apply();
        return shadeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    // ---------- Menü kutusu: ahşap çerçeveli kâğıt ----------
    // Eski yeşil kutunun yerine ahşap çerçeve içinde krem kâğıt. Başlık üstte tahta bir tabelada yazar
    // (sayfaya göre "Harvest Grid", "Ayarlar", "Nasıl Oynanır"). Açılış ekranında ana menü sağda yazı olarak kalır,
    // Ayarlar ve Nasıl Oynanır ekranın ortasında bu kutuyla açılır. Oyun içindeki Esc menüsü de bu kutuyu kullanır.
    Sprite panelSprite;
    GameObject header;
    TMPro.TextMeshProUGUI headerText;
    RectTransform settingsView, howToView;

    void PreparePanel()
    {
        if (box == null || boxImg == null || mainView == null) return;
        var views = new List<RectTransform>();
        foreach (Transform c in box) if (c.name == "View") views.Add((RectTransform)c);
        if (views.Count >= 3) { settingsView = views[1]; howToView = views[2]; }

        panelSprite = Resources.Load<Sprite>("MenuDecor/menu_panel");
        if (panelSprite != null)
        {
            boxImg.sprite = panelSprite;
            boxImg.type = Image.Type.Sliced;
            boxImg.color = Color.white;
            boxImg.pixelsPerUnitMultiplier = 1.8f;     // çerçeve ince kalsın
        }

        // Kâğıdın üstündeki yazılar koyu kahve (düğme yazıları zaten kahve; açılır liste kendi rengini korur)
        var brown = new Color(0.33f, 0.18f, 0.07f);
        foreach (var v in new[] { settingsView, howToView })
        {
            if (v == null) continue;
            foreach (var t in v.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                if (t.GetComponentInParent<Button>(true) == null && t.GetComponentInParent<TMPro.TMP_Dropdown>(true) == null)
                    t.color = brown;
        }
        // Kamera artık sağ tıkla sürükleniyor
        if (howToView != null)
            foreach (var t in howToView.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                t.text = t.text.Replace("WASD / fareyle sürükle: kamera", "WASD / sağ tıkla sürükle: kamera");

        // Üstte tahta başlık tabelası
        var plate = UIFactory.CreatePanel("Header", box, Color.white);
        if (sign != null)
        {
            plate.sprite = sign; plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = sign.rect.height / 96f;
        }
        else plate.color = new Color(0.85f, 0.6f, 0.3f);
        plate.raycastTarget = false;
        UIFactory.Place(plate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(470f, 96f));
        header = plate.gameObject;
        headerText = UIFactory.CreateText("Text", plate.transform, "Harvest Grid", 52f, TMPro.TextAlignmentOptions.Center);
        UIFactory.Stretch(headerText.rectTransform);
        headerText.rectTransform.offsetMin = new Vector2(20f, 4f); headerText.rectTransform.offsetMax = new Vector2(-20f, -4f);
        if (titleFont != null) headerText.font = titleFont;
        headerText.color = new Color(0.36f, 0.19f, 0.07f);
        headerText.raycastTarget = false;
    }

    void UpdatePanel()
    {
        if (header == null || box == null || mainView == null) return;
        bool start = titleMode == true;
        bool onMain = mainView.gameObject.activeSelf;
        bool panelVisible = !(start && onMain);        // açılışın ana sayfasında kutu yok, sadece yazılar

        boxImg.enabled = panelVisible;
        header.SetActive(panelVisible);
        if (title != null) title.enabled = !panelVisible;   // kutu görünürken başlık tabelada yazar
        headerText.text = settingsView != null && settingsView.gameObject.activeSelf ? "Ayarlar"
                        : howToView != null && howToView.gameObject.activeSelf ? "Nasıl Oynanır"
                        : "Harvest Grid";

        // Başlık artık tabelada; sayfayı tabelanın hemen altından başlat, kutuyu da ona göre kısalt.
        // (MenuPanel sayfayı başlık için 110 birim aşağıdan başlatıyor; açılışın ana sayfasında öyle kalır.)
        float top = panelVisible ? 66f : 110f;
        foreach (Transform c in box)
        {
            if (c.name != "View") continue;
            var v = (RectTransform)c;
            if (v.anchoredPosition.y != -top) v.anchoredPosition = new Vector2(v.anchoredPosition.x, -top);
            if (c.gameObject.activeSelf) box.sizeDelta = new Vector2(box.sizeDelta.x, top + v.sizeDelta.y + (panelVisible ? 30f : 20f));
        }

        // Açılışta ana menü sağda, Ayarlar ve Nasıl Oynanır ekranın ortasında
        if (start)
        {
            Vector2 anchor = onMain ? new Vector2(0.77f, 0.55f) : new Vector2(0.5f, 0.5f);
            if (box.anchorMin != anchor) { box.anchorMin = box.anchorMax = anchor; box.anchoredPosition = Vector2.zero; }
        }
    }

    // ---------- Yeni Oyun onayı ----------
    // MenuPanel'in dinleyicisi kaldırılır; kayıt yoksa doğrudan, varsa "Evet" denince MenuPanel'in kendi
    // OnNewGame'i (private, yansımayla) çağrılır. Böylece kayıtlı ilerleme yanlışlıkla silinmez.
    GameObject confirm;

    void HookNewGame(Button b)
    {
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(PlayClick);
        b.onClick.AddListener(() =>
        {
            if (SaveSystem.HasSave) ShowConfirm();
            else StartNewGame();
        });
    }

    void StartNewGame()
    {
        var panel = FindFirstObjectByType<MenuPanel>();
        var method = typeof(MenuPanel).GetMethod("OnNewGame", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (panel == null || method == null)
        {
            Debug.LogWarning("MenuDecor: MenuPanel.OnNewGame bulunamadı, yeni oyun başlatılamadı.");
            return;
        }
        method.Invoke(panel, null);
        LoadingScreen.Show();
    }

    void ShowConfirm()
    {
        if (confirm == null) BuildConfirm();
        confirm.transform.SetAsLastSibling();
        confirm.SetActive(true);
    }

    void BuildConfirm()
    {
        var dimPanel = UIFactory.CreatePanel("NewGameConfirm", menuRoot, new Color(0f, 0f, 0f, 0.55f));
        UIFactory.Stretch(dimPanel.rectTransform);
        confirm = dimPanel.gameObject;

        var card = UIFactory.CreatePanel("Card", confirm.transform, Color.white);
        if (panelSprite != null)
        {
            card.sprite = panelSprite; card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1.8f;
        }
        else if (sign != null)
        {
            card.sprite = sign; card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = sign.rect.height / 150f;
        }
        else card.color = new Color(0.85f, 0.68f, 0.45f);
        UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 320f));

        var msg = UIFactory.CreateText("Message", card.transform,
            "Yeni oyuna başlarsan kayıtlı ilerlemen silinecek.\nEmin misin?", 32f, TMPro.TextAlignmentOptions.Center);
        UIFactory.Place(msg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(640f, 140f));
        msg.color = new Color(0.33f, 0.18f, 0.07f);
        msg.fontStyle |= TMPro.FontStyles.Bold;

        var yes = UIFactory.CreateButton("Evet", card.transform, "Evet, yeni oyun", 28f, () => { confirm.SetActive(false); StartNewGame(); });
        UIFactory.Place((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 45f), new Vector2(270f, 70f));
        var no = UIFactory.CreateButton("Vazgec", card.transform, "Vazgeç", 28f, () => confirm.SetActive(false));
        UIFactory.Place((RectTransform)no.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(150f, 45f), new Vector2(270f, 70f));

        foreach (var btn in new[] { yes, no })
        {
            var img = btn.GetComponent<Image>();
            if (img != null && sign != null)
            {
                img.sprite = sign; img.type = Image.Type.Sliced; img.color = Color.white;
                img.pixelsPerUnitMultiplier = sign.rect.height / 70f;
            }
            foreach (var label in btn.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
            {
                label.color = new Color(0.33f, 0.18f, 0.07f);
                label.fontStyle |= TMPro.FontStyles.Bold;
            }
            btn.gameObject.AddComponent<SignWobble>();
            btn.onClick.AddListener(PlayClick);
        }
    }

    void PlayClick()
    {
        if (click != null) source.PlayOneShot(click, 0.9f * GameSettings.Current.sfxVolume);
    }
}

// Ahşap tabela düğmesi: fare üstüne gelince hafifçe büyür ve sallanır, çıkınca yerine döner
public class SignWobble : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    bool hover;
    float wobbleT = 10f;

    public void OnPointerEnter(PointerEventData e) { hover = true; wobbleT = 0f; }
    public void OnPointerExit(PointerEventData e) { hover = false; }

    void OnDisable() { hover = false; transform.localScale = Vector3.one; transform.localEulerAngles = Vector3.zero; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;   // menüde oyun durmuş olur (timeScale 0)
        float target = hover ? 1.06f : 1f;
        float s = Mathf.Lerp(transform.localScale.x, target, dt * 12f);
        transform.localScale = new Vector3(s, s, 1f);
        wobbleT += dt;
        float angle = Mathf.Sin(wobbleT * 18f) * 3f * Mathf.Exp(-wobbleT * 4f);   // sönümlü sallanma
        transform.localEulerAngles = new Vector3(0f, 0f, angle);
    }
}

// Açılış ekranındaki yazı düğmeleri: fare üstüne gelince sarıya döner ve biraz büyür
public class TitleHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TMPro.TextMeshProUGUI text;
    bool hover;
    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e) => hover = false;
    void OnDisable() => hover = false;

    void Update()
    {
        if (text == null) return;
        Color target = hover ? new Color(1f, 0.82f, 0.3f) : new Color(1f, 0.97f, 0.9f);
        text.color = Color.Lerp(text.color, target, Time.unscaledDeltaTime * 12f);
    }
}
