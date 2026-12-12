using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 2. Kişi – "Yeni Oyun"a basınca çıkan kısa yükleme ekranı.
// Beyaz ekranda "Harvest Grid" ve "Yükleniyor..." yazar; çubuk 2-3 saniyede dolarken ucundaki güneş yuvarlanır.
// Dolunca beyaz perde ortadan ikiye ayrılır, iki yana açılarak çiftliği gösterir.
// MenuDecor "Yeni Oyun" düğmesine LoadingScreen.Show'u ekler. Sahne yeniden yüklense de (oyun içinden Yeni Oyun)
// ekran kaybolmasın diye DontDestroyOnLoad kullanılır. Açıkken oyun durur ve Zesna konuşmaya başlamaz.
public class LoadingScreen : MonoBehaviour
{
    public static bool IsShowing { get; private set; }

    const float FillSeconds = 2.4f;     // çubuğun dolma süresi
    const float OpenSeconds = 1.0f;     // perdenin açılma süresi
    const float TrackWidth = 608f;      // çubuğun iç genişliği
    const float SunSize = 70f;

    RectTransform root, fill, sun, left, right;
    GameObject cover;
    CanvasGroup content;
    TextMeshProUGUI label;

    // Cherry Bomb One yazı tipi. Aynı dosyadan iki ayrı TextMeshPro yazı tipi oluşturulunca harf dokuları
    // birbirine karışıp yazılar bozuluyordu; bu yüzden tek bir tane oluşturulur ve herkes onu kullanır.
    static TMP_FontAsset titleFont;
    public static TMP_FontAsset TitleFont
    {
        get
        {
            // Play modu kapanınca malzemesi silinmiş olabilir (statik değişken kalıyor); o zaman yeniden oluşturulur
            if (titleFont == null || titleFont.material == null || titleFont.atlasTexture == null)
            {
                var ttf = Resources.Load<Font>("MenuDecor/CherryBombOne");
                if (ttf != null)
                {
                    titleFont = TMP_FontAsset.CreateFontAsset(ttf);
                }
            }
            return titleFont;
        }
    }

    public static void Show()
    {
        if (IsShowing) return;
        var go = new GameObject("LoadingScreen", typeof(RectTransform));
        DontDestroyOnLoad(go);
        go.AddComponent<LoadingScreen>();
    }

    void Awake()
    {
        IsShowing = true;
        Build();
        StartCoroutine(Run());
    }

    void OnDestroy()
    {
        IsShowing = false;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;                       // her şeyin üstünde
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();      // yüklenirken tıklamalar oyuna geçmesin
        root = (RectTransform)transform;

        // Beyaz perde: iki yarım, ortadaki kenarları dalgalı. Açılırken iki yana kayarlar.
        var edge = Resources.Load<Sprite>("MenuDecor/loading_edge");
        left = MakeHalf("Left", new Vector2(0f, 0f), new Vector2(0.5f, 1f), edge);
        right = MakeHalf("Right", new Vector2(0.5f, 0f), new Vector2(1f, 1f), edge);
        right.localScale = new Vector3(-1f, 1f, 1f);      // aynalı: dalgalı kenar sola bakar
        // Yüklenirken ortadaki dalgalar görünmesin diye düz beyaz örtü; açılırken kalkar
        var coverImg = MakeImage(root, "Cover", null, true);
        Stretch(coverImg.rectTransform);
        cover = coverImg.gameObject;

        // Ortadaki yazı ve çubuk
        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(CanvasGroup));
        contentGo.transform.SetParent(root, false);
        content = contentGo.GetComponent<CanvasGroup>();
        var crt = (RectTransform)contentGo.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(760f, 260f);

        var font = TitleFont;
        var brown = new Color(0.45f, 0.26f, 0.14f);

        var title = MakeText(crt, "Title", "Harvest Grid", 78f, font);
        title.rectTransform.anchoredPosition = new Vector2(0f, 85f);
        title.rectTransform.sizeDelta = new Vector2(760f, 110f);
        title.color = new Color(1f, 0.62f, 0.20f);
        title.outlineWidth = 0.22f; title.outlineColor = new Color32(115, 66, 36, 255);

        var round = RoundedSprite();
        var frame = MakeImage(crt, "BarFrame", round, false);
        frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 2f; frame.color = brown;
        frame.rectTransform.anchoredPosition = new Vector2(0f, -15f);
        frame.rectTransform.sizeDelta = new Vector2(TrackWidth + 12f, 46f);

        var track = MakeImage(frame.rectTransform, "Track", round, false);
        track.type = Image.Type.Sliced; track.pixelsPerUnitMultiplier = 2f; track.color = new Color(1f, 0.94f, 0.84f);
        Stretch(track.rectTransform); track.rectTransform.offsetMin = new Vector2(6f, 6f); track.rectTransform.offsetMax = new Vector2(-6f, -6f);

        var fillImg = MakeImage(track.rectTransform, "Fill", round, false);
        fillImg.type = Image.Type.Sliced; fillImg.pixelsPerUnitMultiplier = 2f; fillImg.color = new Color(1f, 0.74f, 0.22f);
        fill = fillImg.rectTransform;
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.anchoredPosition = Vector2.zero;

        // Çubuğun ucunda yuvarlanan güneş
        sun = MakeImage(track.rectTransform, "Sun", Resources.Load<Sprite>("MenuDecor/loading_sun"), false).rectTransform;
        sun.anchorMin = sun.anchorMax = new Vector2(0f, 0.5f);
        sun.sizeDelta = new Vector2(SunSize, SunSize);

        label = MakeText(crt, "Label", "Yükleniyor", 32f, font);
        label.rectTransform.anchoredPosition = new Vector2(0f, -85f);
        label.rectTransform.sizeDelta = new Vector2(600f, 50f);
        label.color = brown;

        SetProgress(0f);
    }

    IEnumerator Run()
    {
        // Çubuk dolar (biraz takılıp hızlanan, gerçek yükleme gibi bir eğri)
        for (float t = 0f; t < FillSeconds; t += Time.unscaledDeltaTime)
        {
            Time.timeScale = 0f;                          // yüklenirken oyun beklesin
            float k = t / FillSeconds;
            float p = Mathf.Clamp01(k + 0.06f * Mathf.Sin(k * Mathf.PI * 3f) * (1f - k));
            SetProgress(Mathf.SmoothStep(0f, 1f, p));
            label.text = "Yükleniyor" + new string('.', (int)(Time.unscaledTime * 3f) % 4);
            yield return null;
        }
        SetProgress(1f);
        yield return Wait(0.2f);

        // Yazı söner, perde ortadan ikiye ayrılıp iki yana açılır
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            content.alpha = 1f - t / 0.25f;
            yield return null;
        }
        content.alpha = 0f;
        cover.SetActive(false);

        float distance = root.rect.width * 0.5f + 260f;   // yarım ekran + dalgalı kenar
        for (float t = 0f; t < OpenSeconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / OpenSeconds);
            k = k * k * (3f - 2f * k);                     // yavaş başla, hızlan, yumuşak bitir
            left.anchoredPosition = new Vector2(-distance * k, 0f);
            right.anchoredPosition = new Vector2(distance * k, 0f);
            if (t > 0.2f) Time.timeScale = MenuPanel.IsOpen ? 0f : 1f;   // açılırken çiftlik canlansın
            yield return null;
        }
        Time.timeScale = MenuPanel.IsOpen ? 0f : 1f;
        Destroy(gameObject);
    }

    static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
    }

    // Dolgu en az kendi yüksekliği kadar geniş başlar (yuvarlak uçlar bozulmasın); güneş ucunda yuvarlanır
    void SetProgress(float p)
    {
        const float MinWidth = 34f;
        float w = Mathf.Lerp(MinWidth, TrackWidth, p);
        fill.sizeDelta = new Vector2(w, 0f);
        float x = w - SunSize * 0.35f;
        sun.anchoredPosition = new Vector2(x, 0f);
        sun.localEulerAngles = new Vector3(0f, 0f, -x / (SunSize * 0.5f) * Mathf.Rad2Deg);   // yuvarlanma: yol / yarıçap
    }

    // Perdenin bir yarısı: düz beyaz alan ve ortaya bakan dalgalı kenar
    RectTransform MakeHalf(string name, Vector2 min, Vector2 max, Sprite edge)
    {
        var rt = MakeImage(root, name, null, true).rectTransform;
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (edge != null)
        {
            var e = MakeImage(rt, "Edge", edge, true).rectTransform;
            e.anchorMin = new Vector2(1f, 0f); e.anchorMax = new Vector2(1f, 1f);
            e.pivot = new Vector2(0f, 0.5f);
            e.anchoredPosition = new Vector2(-60f, 0f);   // kenar resminin düz kısmı perdeyle üst üste biner
            e.sizeDelta = new Vector2(220f, 0f);
        }
        return rt;
    }

    static Image MakeImage(RectTransform parent, string name, Sprite sprite, bool blocksClicks)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = sprite;
        img.color = Color.white;
        img.raycastTarget = blocksClicks;
        return img;
    }

    static TextMeshProUGUI MakeText(RectTransform parent, string name, string text, float size, TMP_FontAsset font)
    {
        var t = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Çubuk için yuvarlak köşeli küçük doku (koddan çizilir)
    static Sprite RoundedSprite()
    {
        const int S = 64; const float R = 30f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - S / 2f) - (S / 2f - R));
                float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - S / 2f) - (S / 2f - R));
                float a = Mathf.Clamp01(R - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(31f, 31f, 31f, 31f));
    }
}
