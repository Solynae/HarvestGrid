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
            }

            bool show = sprite != null && FollowWorld(icon.rectTransform, plot.transform.position + Vector3.up * plotIconHeight);
            if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show);
            if (show && icon.sprite != sprite) icon.sprite = sprite;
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
}
