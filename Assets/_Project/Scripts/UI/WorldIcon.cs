using System.Collections.Generic;
using UnityEngine;

// 3. Kişi – Bina üstü durum ikonları.
// Kümes, ahır ve kompostun (ProductionBuilding, 1. Kişi) üstünde küçük bir kutu gösterir:
//   Boşta  -> "Yem ver" (turuncu): hayvan aç / kompost boş, tıklayınca üretim başlar
//   Hazır  -> "Topla!" (yeşil): ürün hazır, tıklayınca envantere girer
//   Çalışıyor -> gizli
// Konseptte "aç hayvanların üstünde yem ikonu" denmişti; sadeleştirme gereği ikon binanın üstünde.
public class WorldIcon : MonoBehaviour
{
    [SerializeField] private float height = 2.5f;
    [SerializeField] private float rescanSeconds = 1f;

    private static readonly Color IdleColor = new Color(0.85f, 0.55f, 0.15f, 0.9f);
    private static readonly Color ReadyColor = new Color(0.25f, 0.6f, 0.25f, 0.9f);

    private readonly Dictionary<ProductionBuilding, FloatingLabel> icons = new Dictionary<ProductionBuilding, FloatingLabel>();
    private ProductionBuilding[] buildings = new ProductionBuilding[0];
    private float rescanTimer;

    private void LateUpdate()
    {
        if (UIRoot.Instance == null) return;

        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = rescanSeconds;
            buildings = FindObjectsByType<ProductionBuilding>(FindObjectsSortMode.None);
        }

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
}
