using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 3. Kişi – Dünyadaki bir nesnenin üstünde duran küçük kutu (baloncuk).
// RequestBubble (müşteri ve sipariş istekleri) ve WorldIcon (bina durumları) bunu kullanır.
// Kutu ekran üzerindeki UI'da çizilir; her karede nesnenin dünya konumu ekran konumuna çevrilir.
// MonoBehaviour değil, sıradan bir C# sınıfı: "new FloatingLabel(...)" ile oluşturulur.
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

    public FloatingLabel(RectTransform layer, Vector2 size, float fontSize, bool withBar)
    {
        this.layer = layer;

        background = UIFactory.CreatePanel("FloatingLabel", layer, UIFactory.PanelColor);
        background.raycastTarget = false; // baloncuk dünyaya tıklamayı engellemesin
        root = background.rectTransform;
        UIFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, size);

        text = UIFactory.CreateText("Text", root, "", fontSize);
        UIFactory.Stretch(text.rectTransform);
        text.margin = new Vector4(8f, 4f, 8f, withBar ? 12f : 4f);

        if (withBar)
        {
            barWidth = size.x - 16f;
            Image back = UIFactory.CreatePanel("BarBack", root, new Color(0f, 0f, 0f, 0.6f));
            back.raycastTarget = false;
            UIFactory.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(barWidth, 6f));

            Image fill = UIFactory.CreatePanel("BarFill", back.transform, UIFactory.FreshColor);
            fill.raycastTarget = false;
            barFill = fill.rectTransform;
            UIFactory.Place(barFill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(barWidth, 6f));
        }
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
        float centerY = barFill != null ? 4f : 0f;
        bool anyIcon = false;
        for (int i = 0; i < icons.Count; i++)
        {
            bool show = i < count && sprites[i] != null;
            icons[i].gameObject.SetActive(show);
            if (!show) continue;

            anyIcon = true;
            icons[i].sprite = sprites[i];
            float y = centerY + ((count - 1) * 0.5f - i) * lineHeight;
            icons[i].rectTransform.anchoredPosition = new Vector2(8f, y);
        }

        // Resim varsa yazı sola yaslanıp resimlerin hemen sağından başlar
        // (Bu metod her karede çağrılıyor; yazı sadece değer gerçekten değişince yeniden çizilsin)
        TextAlignmentOptions alignment = anyIcon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        if (text.alignment != alignment) text.alignment = alignment;
        float left = anyIcon ? 8f + IconSize + 6f : 8f;
        if (!Mathf.Approximately(text.margin.x, left))
        {
            Vector4 margin = text.margin;
            margin.x = left;
            text.margin = margin;
        }
    }

    public void SetColor(Color color) => background.color = color;

    // 1 = dolu (yeşil), 0 = boş (kırmızıya döner)
    public void SetBar(float ratio01)
    {
        if (barFill == null) return;
        ratio01 = Mathf.Clamp01(ratio01);
        barFill.sizeDelta = new Vector2(barWidth * ratio01, barFill.sizeDelta.y);
        barFill.GetComponent<Image>().color = Color.Lerp(new Color(0.9f, 0.3f, 0.25f), UIFactory.FreshColor, ratio01);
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
        root.anchoredPosition = local;
        SetVisible(true);
    }

    public void SetVisible(bool visible)
    {
        if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
    }

    public void Destroy()
    {
        if (root != null) Object.Destroy(root.gameObject);
    }
}
