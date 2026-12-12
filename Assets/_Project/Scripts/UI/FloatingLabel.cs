using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 3. Kişi – Dünyadaki bir nesnenin üstünde duran küçük kutu (baloncuk).
// RequestBubble (müşteri ve sipariş istekleri) ve WorldIcon (bina durumları) bunu kullanır.
// Kutu ekran üzerindeki UI'da çizilir; her karede nesnenin dünya konumu ekran konumuna çevrilir.
// MonoBehaviour değil, sıradan bir C# sınıfı: "new FloatingLabel(...)" ile oluşturulur.
// speechBubble = true: menüdeki ahşap çerçeveli parşömen panel gibi, altında sivri ucu olan konuşma balonu
// (müşteri ve sipariş istekleri). Açılırken "pop" diye büyür, hafifçe aşağı yukarı sallanır,
// süre azalınca titrer. Baloncuklar üst üste binerse sonradan oluşturulan yukarı kayar.
public class FloatingLabel
{
    private readonly RectTransform root;
    private readonly RectTransform layer;
    private readonly Image background;
    private readonly TextMeshProUGUI text;
    private readonly RectTransform barFill; // süre çubuğu (yoksa null)
    private readonly float barWidth;
    private readonly List<Image> icons = new List<Image>(); // satır başındaki ürün resimleri (gerekince oluşturulur)
    private const float IconSize = 24f;

    // Konuşma balonu görünümü
    private readonly bool speechBubble;
    private static readonly Color BubbleTextColor = new Color(0.33f, 0.19f, 0.08f);
    // Sivri ucun renkleri menü panelinin (Nazlı'nın menu_panel.png) ahşap çerçevesi ve parşömen içiyle aynı
    private static readonly Color BubbleOutline = new Color(0.36f, 0.2f, 0.09f);
    private static readonly Color BubbleFill = new Color(0.98f, 0.91f, 0.75f);   // menü panelinin parşömeninden biraz daha açık krem
    private static Sprite menuPanelSprite;   // Resources/MenuDecor/menu_panel (menüdeki ahşap çerçeveli panel)
    private const float TailHeight = 14f;
    private static Sprite bubbleSprite, tailSprite;   // kodla bir kez çizilir

    // Animasyon
    private float popStart = -10f;      // görünür olduğu an (pop büyümesi için)
    private float barRatio = 1f;        // süre çubuğunun doluluğu (titreme için)
    private readonly float bobPhase;    // baloncuklar aynı anda sallanmasın diye
    private Vector2 basePosition;       // animasyonsuz konum (üst üste binme kontrolü için)

    // false: bu kutu başkalarıyla çakışsa da yerinden kaymaz (müşteri balonu hep kendi başının üstünde kalsın)
    public bool AvoidOverlaps = true;

    // Üst üste binmeyi önlemek için açık olan bütün kutular (oluşturulma sırasıyla)
    private static readonly List<FloatingLabel> all = new List<FloatingLabel>();

    public FloatingLabel(RectTransform layer, Vector2 size, float fontSize, bool withBar, bool speechBubble = false)
    {
        this.layer = layer;
        this.speechBubble = speechBubble;
        bobPhase = all.Count * 1.7f;
        all.Add(this);

        background = UIFactory.CreatePanel("FloatingLabel", layer, UIFactory.PanelColor);
        background.raycastTarget = false; // baloncuk dünyaya tıklamayı engellemesin
        root = background.rectTransform;
        UIFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, size);

        // Balonda, menü panelinin kenarlara doğru koyulaşan iç kısmının üstüne panelin ORTASINDAKİ açık
        // parşömen rengi serilir: küçük balon da Nazlı'nın menüsündeki büyük panel kadar açık tonda görünür.
        if (speechBubble)
        {
            Image inner = UIFactory.CreatePanel("Inner", root, BubbleFill);
            inner.raycastTarget = false;
            UIFactory.Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(9f, 9f);
            inner.rectTransform.offsetMax = new Vector2(-9f, -9f);
        }

        text = UIFactory.CreateText("Text", root, "", fontSize);
        UIFactory.Stretch(text.rectTransform);
        // Balonda ahşap çerçeve kalın olduğu için yazı ve çubuk biraz daha içeride durur
        float frame = speechBubble ? 8f : 0f;
        text.margin = new Vector4(8f + frame, 4f + frame, 8f + frame, (withBar ? 12f : 4f) + frame);

        if (withBar)
        {
            barWidth = size.x - 16f - 2f * frame;
            Image back = UIFactory.CreatePanel("BarBack", root, new Color(0f, 0f, 0f, 0.6f));
            back.raycastTarget = false;
            UIFactory.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f + frame), new Vector2(barWidth, 6f));

            Image fill = UIFactory.CreatePanel("BarFill", back.transform, UIFactory.FreshColor);
            fill.raycastTarget = false;
            barFill = fill.rectTransform;
            UIFactory.Place(barFill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(barWidth, 6f));

            if (speechBubble) back.color = new Color(0.36f, 0.23f, 0.12f, 0.3f);   // kahverengi oluk
        }

        if (speechBubble) MakeSpeechBubble();
    }

    // Düz kutuyu konuşma balonuna çevirir: krem gövde + kahverengi çerçeve + altta sivri uç, koyu yazı
    private void MakeSpeechBubble()
    {
        // Menüdeki ahşap çerçeveli parşömen panelin aynısı; bulunamazsa kodla çizilen balon kullanılır
        if (menuPanelSprite == null) menuPanelSprite = Resources.Load<Sprite>("MenuDecor/menu_panel");
        if (menuPanelSprite != null)
        {
            background.sprite = menuPanelSprite;
            background.pixelsPerUnitMultiplier = 6f;    // 512 piksellik resmin 64 piksellik çerçevesi küçük balonda ~11 piksel olsun
        }
        else
        {
            background.sprite = GetBubbleSprite();
            background.pixelsPerUnitMultiplier = 1.6f;
        }
        background.type = Image.Type.Sliced;            // köşeler bozulmadan esner (9-slice)
        background.color = Color.white;

        // Hafif gölge: balon zeminden kalksın, oyundan ayrılsın
        Shadow shadow = background.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
        shadow.effectDistance = new Vector2(2f, -3f);

        Image tail = UIFactory.CreatePanel("Tail", root, Color.white);
        tail.sprite = GetTailSprite();
        tail.raycastTarget = false;
        // Ucun üst kenarı gövdenin alt çizgisinin üstüne biner, böylece ikisi birleşik görünür
        UIFactory.Place(tail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(24f, TailHeight + 4f));

        // Açık zeminde koyu yazı; kenar çizgisi gerekmez
        text.color = BubbleTextColor;
        text.textWrappingMode = TextWrappingModes.NoWrap;   // "Domates x1" alt satıra kaymasın
        text.fontStyle |= FontStyles.Bold;
        if (text.font != null) text.fontSharedMaterial = text.font.material;
    }

    public void SetText(string value) => text.text = value;

    // Her satırın başına bir ürün resmi koyar (satır sırasıyla). Resim yoksa yazı ortada kalır.
    // Örn. müşteri: [domates] "Domates x2"   tren: [buğday] "Buğday x6" / [mısır] "Mısır x4"
    public void SetIcons(IList<Sprite> sprites)
    {
        int count = sprites != null ? sprites.Count : 0;

        // Yeterli resim kutusu yoksa oluştur (bir kez oluşturulanlar tekrar kullanılır)
        while (icons.Count < count)
        {
            Image icon = UIFactory.CreatePanel("Icon", root, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(IconSize, IconSize));
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icons.Add(icon);
        }

        // Satırlar kutunun ortasında; çubuk varsa yazı alanı biraz yukarıda (alt boşluk 12, üst 4)
        float lineHeight = text.fontSize * 1.25f;
        float centerY = barFill != null ? 4f : 0f;   // (balon çerçevesi alt ve üstte eşit, merkez aynı kalır)
        bool anyIcon = false;
        for (int i = 0; i < icons.Count; i++)
        {
            bool show = i < count && sprites[i] != null;
            icons[i].gameObject.SetActive(show);
            if (!show) continue;

            anyIcon = true;
            icons[i].sprite = sprites[i];
            float y = centerY + ((count - 1) * 0.5f - i) * lineHeight;
            icons[i].rectTransform.anchoredPosition = new Vector2(8f + (speechBubble ? 8f : 0f), y);
        }

        // Resim varsa yazı sola yaslanıp resimlerin hemen sağından başlar
        // (Bu metod her karede çağrılıyor; yazı sadece değer gerçekten değişince yeniden çizilsin)
        TextAlignmentOptions alignment = anyIcon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        if (text.alignment != alignment) text.alignment = alignment;
        float frame = speechBubble ? 8f : 0f;
        float left = (anyIcon ? 8f + IconSize + 6f : 8f) + frame;
        if (!Mathf.Approximately(text.margin.x, left))
        {
            Vector4 margin = text.margin;
            margin.x = left;
            text.margin = margin;
        }
    }

    public void SetColor(Color color) => background.color = color;

    // 1 = dolu (yeşil), yarıda sarı, 0 = boş (kırmızı)
    public void SetBar(float ratio01)
    {
        if (barFill == null) return;
        ratio01 = Mathf.Clamp01(ratio01);
        barRatio = ratio01;
        barFill.sizeDelta = new Vector2(barWidth * ratio01, barFill.sizeDelta.y);

        Color red = new Color(0.9f, 0.3f, 0.25f);
        Color yellow = new Color(0.98f, 0.8f, 0.25f);
        barFill.GetComponent<Image>().color = ratio01 > 0.5f
            ? Color.Lerp(yellow, UIFactory.FreshColor, (ratio01 - 0.5f) * 2f)
            : Color.Lerp(red, yellow, ratio01 * 2f);
    }

    // Kutuyu dünya noktasının ekrandaki karşılığına taşır. Kamera arkasındaysa gizler.
    public void Follow(Vector3 worldPosition)
    {
        Camera cam = Camera.main;
        if (cam == null) { SetVisible(false); return; }

        Vector3 screen = cam.WorldToScreenPoint(worldPosition);
        if (screen.z < 0f) { SetVisible(false); return; }

        // Ekran pikselini Canvas içindeki konuma çevirir (Canvas ölçeklendiği için gerekli)
        RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
        if (speechBubble) local.y += TailHeight;   // sivri uç nesneyi göstersin, gövde onun üstünde

        basePosition = AvoidOverlaps ? AvoidOverlap(local) : local;
        SetVisible(true);
        Animate();
    }

    // Daha önce oluşturulmuş görünür bir kutuyla çakışıyorsa onun hemen üstüne kayar
    // (ör. değirmenin "Buğday koy" etiketi ile trenin sipariş balonu).
    private Vector2 AvoidOverlap(Vector2 position)
    {
        int myIndex = all.IndexOf(this);
        for (int pass = 0; pass < 3; pass++)
        {
            bool moved = false;
            for (int i = 0; i < myIndex; i++)
            {
                FloatingLabel other = all[i];
                if (other.root == null || !other.root.gameObject.activeSelf) continue;

                Rect mine = RectAt(position, root.sizeDelta, speechBubble);
                Rect theirs = RectAt(other.basePosition, other.root.sizeDelta, other.speechBubble);
                if (mine.Overlaps(theirs))
                {
                    position.y = theirs.yMax + 4f + (speechBubble ? TailHeight : 0f);
                    moved = true;
                }
            }
            if (!moved) break;
        }
        return position;
    }

    // Kutunun ekrandaki dikdörtgeni (konum alt orta noktası; balonsa sivri uç da dahil)
    private static Rect RectAt(Vector2 bottomCenter, Vector2 size, bool withTail)
    {
        float tail = withTail ? TailHeight : 0f;
        return new Rect(bottomCenter.x - size.x * 0.5f, bottomCenter.y - tail, size.x, size.y + tail);
    }

    // Balon animasyonları: açılışta "pop", hafif sallanma, süre azalınca titreme.
    // Menü açıkken de akıcı olsun diye unscaled zaman (bu oyun zamanlayıcısı değil, görüntü).
    private void Animate()
    {
        if (!speechBubble)
        {
            root.anchoredPosition = basePosition;
            return;
        }

        float time = Time.unscaledTime;
        float bob = Mathf.Sin(time * 2.2f + bobPhase) * 3f;
        float shake = barRatio < 0.25f && barFill != null ? Mathf.Sin(time * 45f) * 2f : 0f;
        root.anchoredPosition = basePosition + new Vector2(shake, bob);

        float popT = Mathf.Clamp01((time - popStart) / 0.18f);
        // Biraz fazla büyüyüp geri oturan "pop" eğrisi
        float scale = popT < 1f ? Mathf.LerpUnclamped(0.6f, 1f, 1f + 2.2f * Mathf.Pow(popT - 1f, 3f) + 1.2f * Mathf.Pow(popT - 1f, 2f)) : 1f;
        root.localScale = new Vector3(scale, scale, 1f);
    }

    public void SetVisible(bool visible)
    {
        if (root.gameObject.activeSelf == visible) return;
        root.gameObject.SetActive(visible);
        if (visible) popStart = Time.unscaledTime;   // yeniden görünürken tekrar "pop" etsin
    }

    public void Destroy()
    {
        all.Remove(this);
        if (root != null) Object.Destroy(root.gameObject);
    }

    // ---------- Kodla çizilen balon resimleri ----------

    // 64x64 yuvarlak köşeli kutu: kahverengi çerçeve, üstten alta hafif koyulaşan krem gövde.
    // Kenarlar 22 piksel olarak işaretlenir (9-slice): kutu büyüyünce köşeler bozulmaz.
    private static Sprite GetBubbleSprite()
    {
        if (bubbleSprite != null) return bubbleSprite;

        const int size = 64;
        const float radius = 18f, outline = 5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Yuvarlak köşeli dikdörtgenin kenarına uzaklık (içeride negatif)
                Vector2 p = new Vector2(Mathf.Abs(x + 0.5f - size * 0.5f), Mathf.Abs(y + 0.5f - size * 0.5f));
                Vector2 q = p - new Vector2(size * 0.5f - radius - 1f, size * 0.5f - radius - 1f);
                float distance = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;

                float alpha = Mathf.Clamp01(0.5f - distance);                 // dış kenar yumuşak
                float outlineMix = Mathf.Clamp01(distance + outline + 0.5f);  // kenara yakınsa kahverengi
                Color fill = Color.Lerp(BubbleFill * 0.97f, Color.Lerp(BubbleFill, Color.white, 0.4f), y / (float)size);
                fill.a = 1f;
                Color color = Color.Lerp(fill, BubbleOutline, outlineMix);
                color.a = alpha;
                texture.SetPixel(x, y, color);
            }
        }
        texture.Apply();
        bubbleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(22f, 22f, 22f, 22f));
        return bubbleSprite;
    }

    // Aşağıyı gösteren küçük üçgen uç: iki yanı kahverengi çizgili, üst kenarı açık (gövdeye eklenir)
    private static Sprite GetTailSprite()
    {
        if (tailSprite != null) return tailSprite;

        const int width = 32, height = 24;
        const float outline = 4f;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float halfWidth = (y + 0.5f) / height * (width * 0.5f);       // tepe (y=0) sivri, üst geniş
                float inside = halfWidth - Mathf.Abs(x + 0.5f - width * 0.5f);   // kenara yatay uzaklık
                float alpha = Mathf.Clamp01(inside + 0.5f);
                bool nearTop = y >= height - 6;                                 // üst kısım gövdeyle birleşir
                float outlineMix = nearTop ? 0f : Mathf.Clamp01(outline - inside * 0.8f);
                Color color = Color.Lerp(BubbleFill * 0.97f, BubbleOutline, outlineMix);
                color.a = alpha;
                texture.SetPixel(x, y, color);
            }
        }
        texture.Apply();
        tailSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        return tailSprite;
    }
}
