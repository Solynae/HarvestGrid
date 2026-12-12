using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 3. Kişi – Bina üstü durum ikonları.
// Kümes, ahır ve kompostun (ProductionBuilding, 1. Kişi) üstünde küçük bir kutu gösterir:
//   Boşta  -> "Yem ver" (turuncu): hayvan aç / kompost boş, tıklayınca üretim başlar
//   Hazır  -> "Topla!" (yeşil): ürün hazır, tıklayınca envantere girer
//   Çalışıyor -> gizli
// Konseptte "aç hayvanların üstünde yem ikonu" denmişti; sadeleştirme gereği ikon binanın üstünde.
// Ayrıca büyüyen her parselin (FarmPlot, 1. Kişi) üstünde ekinin küçük resmi durur: uzaktan bakınca
// hangi tarlada ne büyüdüğü görülür. Hasada hazır, boş ve kilitli parsellerde resim yoktur.
// Gübre verilmiş parselin resminin arkasında parlak mor bir halka olur.
public class WorldIcon : MonoBehaviour
{
    [SerializeField] private float height = 2.5f;
    [SerializeField] private float rescanSeconds = 1f;

    private static readonly Color IdleColor = new Color(0.85f, 0.55f, 0.15f, 0.9f);
    private static readonly Color ReadyColor = new Color(0.25f, 0.6f, 0.25f, 0.9f);

    private readonly Dictionary<ProductionBuilding, FloatingLabel> icons = new Dictionary<ProductionBuilding, FloatingLabel>();
    private ProductionBuilding[] buildings = new ProductionBuilding[0];
    private float rescanTimer;

    [Header("Tarla ikonları")]
    [SerializeField] private float plotIconHeight = 0.6f;
    [SerializeField] private float plotIconSize = 26f;
    private readonly Dictionary<FarmPlot, Image> plotIcons = new Dictionary<FarmPlot, Image>();
    private readonly Dictionary<FarmPlot, Image> plotRings = new Dictionary<FarmPlot, Image>();  // gübreli parselin mor halkası
    private static readonly Color FertilizedRingColor = new Color(0.72f, 0.3f, 1f, 0.95f);   // mor: büyüyen parsellerin yeşil kenarından ayrılsın
    private static Sprite ringSprite;   // kodla çizilen yumuşak kenarlı daire (bir kez oluşturulur)
    private FarmPlot[] plots = new FarmPlot[0];

    private void LateUpdate()
    {
        if (UIRoot.Instance == null) return;

        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = rescanSeconds;
            buildings = FindObjectsByType<ProductionBuilding>(FindObjectsSortMode.None);
            plots = FindObjectsByType<FarmPlot>(FindObjectsSortMode.None);
        }

        UpdatePlotIcons();

        foreach (ProductionBuilding building in buildings)
        {
            if (building == null) continue;

            if (!icons.TryGetValue(building, out FloatingLabel icon))
            {
                icon = new FloatingLabel(UIRoot.Instance.WorldLayer, new Vector2(building is FlourMill ? 150f : 110f, 36f), 20f, false); // "Buğday koy" sığsın (2. Kişi)
                icons[building] = icon;
            }

            switch (building.State)
            {
                case ProductionState.Idle:
                    icon.SetText(building is CompostBin ? "Boş" : building is FlourMill ? "Buğday koy" : "Yem ver"); // değirmen (2. Kişi) eklendi
                    icon.SetColor(IdleColor);
                    icon.Follow(building.transform.position + Vector3.up * height);
                    break;

                case ProductionState.Ready:
                    icon.SetText("Topla!");
                    icon.SetColor(ReadyColor);
                    icon.Follow(building.transform.position + Vector3.up * height);
                    break;

                default: // Working: üretim sürüyor, ikon gizli (süre hover yazısında)
                    icon.SetVisible(false);
                    break;
            }
        }
    }

    // Büyüyen parsellerin üstünde ekinin resmi. Sadece okunur: FarmPlot.State ve Growth.Crop.
    private void UpdatePlotIcons()
    {
        foreach (FarmPlot plot in plots)
        {
            if (plot == null) continue;

            CropData crop = plot.Growth != null ? plot.Growth.Crop : null;
            bool growing = plot.State == PlotState.Growing && crop != null;
            Sprite sprite = growing ? UIFactory.ItemIcon(crop.itemType) : null;

            if (!plotIcons.TryGetValue(plot, out Image icon))
            {
                if (sprite == null) continue; // resim gerekene kadar oluşturma
                icon = UIFactory.CreatePanel("PlotIcon", UIRoot.Instance.WorldLayer, new Color(1f, 1f, 1f, 0.9f));
                icon.preserveAspect = true;
                icon.raycastTarget = false; // tıklama tarlaya gitsin
                UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(plotIconSize, plotIconSize));
                plotIcons[plot] = icon;

                // Halka resmin ARKASINDA olsun diye aynı katmanda resimden hemen önceye konur
                Image ring = UIFactory.CreatePanel("FertilizedRing", UIRoot.Instance.WorldLayer, FertilizedRingColor);
                ring.sprite = GetRingSprite();
                ring.raycastTarget = false;
                UIFactory.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(plotIconSize + 18f, plotIconSize + 18f));
                ring.transform.SetSiblingIndex(icon.transform.GetSiblingIndex());
                ring.gameObject.SetActive(false);
                plotRings[plot] = ring;
            }

            bool show = sprite != null && FollowWorld(icon.rectTransform, plot.transform.position + Vector3.up * plotIconHeight);
            if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show);
            if (show && icon.sprite != sprite) icon.sprite = sprite;

            // Gübreliyse halka resmin olduğu yerde görünür
            Image fertilizedRing = plotRings[plot];
            bool showRing = show && plot.Growth.IsFertilized;
            if (fertilizedRing.gameObject.activeSelf != showRing) fertilizedRing.gameObject.SetActive(showRing);
            if (showRing) fertilizedRing.rectTransform.anchoredPosition = icon.rectTransform.anchoredPosition;
        }
    }

    // Bir UI öğesini dünyadaki noktanın ekrandaki yerine taşır. Kameranın arkasındaysa false döner.
    private static bool FollowWorld(RectTransform rect, Vector3 worldPosition)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 screen = cam.WorldToScreenPoint(worldPosition);
        if (screen.z < 0f) return false;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(UIRoot.Instance.WorldLayer, screen, null, out Vector2 local);
        rect.anchoredPosition = local;
        return true;
    }

    // Ortası dolu, kenarı yumuşakça kaybolan beyaz bir daire çizer (boyaması Image.color ile yapılır).
    // Projede hazır daire resmi olmadığı için kodla 64x64 piksel olarak bir kez oluşturulur.
    private static Sprite GetRingSprite()
    {
        if (ringSprite != null) return ringSprite;

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
                // Merkezde yarı saydam, kenara doğru parlak bir halka, en dışta kaybolur
                float alpha = Mathf.Clamp01(1f - Mathf.Abs(distance - 0.75f) / 0.25f) + Mathf.Clamp01(0.75f - distance) * 0.35f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
            }
        }
        texture.Apply();
        ringSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ringSprite;
    }
}
