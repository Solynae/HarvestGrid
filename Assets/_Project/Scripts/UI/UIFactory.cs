using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 3. Kişi – UI yardımcıları.
// Arayüzü Unity editöründe elle kurmak yerine koddan oluşturuyoruz.
// Bu sınıf tekrar eden işleri (panel, yazı, buton oluşturma) tek yerde toplar.
// Hepsi "static": nesne oluşturmadan UIFactory.CreateText(...) diye çağrılır.
public static class UIFactory
{
    // Ortak renkler: tüm paneller aynı görünsün diye tek yerde
    public static readonly Color PanelColor = new Color(0.10f, 0.14f, 0.10f, 0.85f);
    public static readonly Color ButtonColor = new Color(0.27f, 0.42f, 0.22f, 1f);
    public static readonly Color ButtonSelectedColor = new Color(0.85f, 0.62f, 0.18f, 1f);
    public static readonly Color FreshColor = new Color(0.42f, 0.83f, 0.42f);
    public static readonly Color AgingColor = new Color(0.90f, 0.78f, 0.29f);
    public static readonly Color SpoiledColor = new Color(0.60f, 0.42f, 0.24f);

    // ---------- Tema (UIRoot Inspector'ından gelir) ----------
    // Boş bırakılırsa düz renkler ve TextMeshPro'nun varsayılan fontu kullanılır.
    public static TMP_FontAsset Font;     // tüm yazıların fontu
    public static Sprite PanelSprite;     // panellerin arka plan görseli (9-slice)
    public static Sprite ButtonSprite;    // butonların görseli (9-slice)
    public static Color TextColor = Color.white;

    // Okunabilirlik: tüm yazılara ince koyu kenar, harf arası biraz açık, çok küçük yazılar biraz büyük
    public static float TextOutlineWidth = 0.22f;
    public static Color32 TextOutlineColor = new Color32(20, 35, 20, 230);
    public static float TextCharacterSpacing = 1f;
    public static float MinFontSize = 17f;
    public static Color PanelTint = new Color(0.20f, 0.30f, 0.20f, 0.92f);

    // Boş bir UI nesnesi (RectTransform'lu) oluşturur ve parent'ın altına koyar
    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Bir nesneyi ekranda konumlandırır.
    // anchor: ekranın hangi noktasına bağlı (0,0 sol alt, 0.5,1 üst orta, 1,1 sağ üst)
    // pivot: nesnenin kendi hangi noktası o konuma gelsin
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    // Nesneyi parent'ını tamamen kaplayacak şekilde gerer
    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Arka planı renkli dikdörtgen panel
    public static Image CreatePanel(string name, Transform parent, Color color)
    {
        RectTransform rt = CreateRect(name, parent);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    // Temalı panel: tema görseli varsa onu kullanır (köşeleri bozulmadan esneyen 9-slice),
    // yoksa düz renkli panel. HUD şeridi, menü kutusu, depo paneli ve bildirim için.
    public static Image CreateStyledPanel(string name, Transform parent)
    {
        if (PanelSprite == null) return CreatePanel(name, parent, PanelColor);

        Image image = CreatePanel(name, parent, PanelTint);
        image.sprite = PanelSprite;
        image.type = Image.Type.Sliced;
        return image;
    }

    // Yazı (TextMeshPro). raycastTarget = false: yazı fare tıklamasını engellemesin
    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        RectTransform rt = CreateRect(name, parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = Mathf.Max(fontSize, MinFontSize);
        tmp.alignment = alignment;
        tmp.color = TextColor;
        if (Font != null) tmp.font = Font;

        // İnce koyu kenar: yazı hangi zeminin (çimen, panel, buton) üstünde olursa olsun seçilsin.
        // tmp.outlineWidth kullanmıyoruz: o her yazıya ayrı bir malzeme kopyası açıyor ve başka bir kod
        // sonradan yazının fontunu değiştirirse (ör. açılış menüsü) kopya eski fontun harf dokusunu
        // göstermeye devam edip yazıyı bozuyordu. Bunun yerine her font için TEK, paylaşılan bir
        // "kenarlı" malzeme kullanıyoruz; font değişince TextMeshPro malzemeyi kendisi yeni fontunkine çeviriyor.
        Material outline = GetOutlineMaterial(tmp.font);
        if (outline != null) tmp.fontSharedMaterial = outline;
        tmp.characterSpacing = TextCharacterSpacing;

        tmp.raycastTarget = false;
        return tmp;
    }

    // Üzerinde yazı olan buton. Tıklanınca onClick çalışır ve buton sesi çalar.
    public static Button CreateButton(string name, Transform parent, string label, float fontSize, UnityAction onClick)
    {
        Image image = CreatePanel(name, parent, ButtonColor);
        if (ButtonSprite != null)
        {
            image.sprite = ButtonSprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        TextMeshProUGUI text = CreateText("Label", image.transform, label, fontSize);
        Stretch(text.rectTransform);

        button.onClick.AddListener(onClick);
        button.onClick.AddListener(PlayClickSound);
        return button;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        GetLabelText(button).text = label;
    }

    // Butonun içindeki yazı nesnesi (yazısı sonradan değişecek butonlar için)
    public static TextMeshProUGUI GetLabelText(Button button)
    {
        return button.GetComponentInChildren<TextMeshProUGUI>();
    }

    // Seçili butonu turuncu, diğerlerini yeşil gösterir
    public static void SetButtonSelected(Button button, bool selected)
    {
        // Görselli butonlarda rengi değiştirmek yerine hafif sarı tonla vurgularız
        if (ButtonSprite != null)
            button.targetGraphic.color = selected ? new Color(1f, 0.85f, 0.45f) : Color.white;
        else
            button.targetGraphic.color = selected ? ButtonSelectedColor : ButtonColor;
    }

    // İçindekileri alt alta dizen düzen (menü butonları için)
    public static void AddVerticalLayout(GameObject target, float spacing, int padding)
    {
        VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    // Ürünün oyunda görünen adı (ItemData'dan). Veri yoksa enum adı.
    // Her font için bir kez oluşturulan, kenar çizgisi açık paylaşılan malzeme
    private static readonly System.Collections.Generic.Dictionary<TMP_FontAsset, Material> outlineMaterials =
        new System.Collections.Generic.Dictionary<TMP_FontAsset, Material>();

    private static Material GetOutlineMaterial(TMP_FontAsset font)
    {
        if (font == null || font.material == null) return null;
        if (outlineMaterials.TryGetValue(font, out Material cached) && cached != null) return cached;

        Material mat = new Material(font.material) { name = font.material.name + " (Outline)" };
        mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, TextOutlineWidth);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, TextOutlineColor);
        outlineMaterials[font] = mat;
        return mat;
    }

    // Hırsızla ilgili yazılar (bildirim, fare etiketi) kırmızı gösterilir: oyuncu hemen fark etsin.
    // "ırsız" hem "Hırsız" hem "hırsız" hem "Hırsızlar" kelimesini yakalar.
    public static readonly Color AlertColor = new Color(0.78f, 0.16f, 0.12f, 0.92f);
    public static bool IsThiefText(string text) => !string.IsNullOrEmpty(text) && text.Contains("ırsız");

    // Ürünün ikonu (ItemData'dan). Yoksa null.
    public static Sprite ItemIcon(ItemType type)
    {
        if (InventoryManager.Instance == null) return null;
        ItemData data = InventoryManager.Instance.GetData(type);
        return data != null ? data.icon : null;
    }

    // Bir yazının içinde geçen bütün ürün adlarının ikonlarını, yazıdaki sırayla verir (her ürün bir kez).
    // Örn. "Sandıktan: 3 Buğday, 2 Havuç" -> [buğday, havuç]. Bildirimlerde birden çok resim için.
    public static System.Collections.Generic.List<Sprite> FindItemIconsIn(string text)
    {
        var found = new System.Collections.Generic.List<(int index, Sprite icon)>();
        if (!string.IsNullOrEmpty(text))
        {
            foreach (ItemType type in System.Enum.GetValues(typeof(ItemType)))
            {
                int index = text.IndexOf(ItemName(type), System.StringComparison.Ordinal);
                Sprite icon = index >= 0 ? ItemIcon(type) : null;
                if (icon != null) found.Add((index, icon));
            }
            found.Sort((a, b) => a.index.CompareTo(b.index));
        }

        var icons = new System.Collections.Generic.List<Sprite>();
        foreach (var item in found) icons.Add(item.icon);
        return icons;
    }

    // Yazıda geçen İLK ürün adının ikonu ("Havuç büyüyor" -> havuç ikonu). Hiç ürün adı yoksa null.
    public static Sprite FindItemIconIn(string text)
    {
        var icons = FindItemIconsIn(text);
        return icons.Count > 0 ? icons[0] : null;
    }

    public static string ItemName(ItemType type)
    {
        if (InventoryManager.Instance != null)
        {
            ItemData data = InventoryManager.Instance.GetData(type);
            if (data != null && !string.IsNullOrEmpty(data.displayName)) return data.displayName;
        }
        return type.ToString();
    }

    public static string WeatherName(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.Rainy: return "Yağmurlu";
            case WeatherType.Dry:   return "Kurak";
            default:                return "Güneşli";
        }
    }

    private static void PlayClickSound()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.ButtonClick);
    }
}
