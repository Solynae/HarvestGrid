using UnityEngine;
using UnityEngine.InputSystem;

// 3. Kişi – Fareyle dünyadaki nesnelere tıklama.
// Her karede farenin altına bir ışın (raycast) gönderir. Işın IInteractable olan bir nesneye
// çarparsa (parsel, kümes, müşteri, istasyon...) üzerine gelme ve tıklama olaylarını o nesneye iletir.
// Tıklanınca ne olacağına nesnenin kendisi karar verir; burası sadece "kime tıklandı" sorusunu çözer.
// Araç kuralı (Esma'nın notu): Tohum aracı + sürülmüş parsel = TryPlant, Gübre + büyüyen parsel = TryFertilize,
// diğer her durumda OnPrimaryClick (sür, hasat et, ürün topla, müşteriye sat).
public class InteractionManager : MonoBehaviour
{
    public static InteractionManager Instance { get; private set; }

    [SerializeField] private float maxRayDistance = 500f;

    private IInteractable hovered;

    // HUD farenin altındaki nesnenin yazısını buradan okur
    public string HoverLabel => IsAlive(hovered) ? hovered.GetLabel() : "";

    // Kamera, sürüklemeye başlamadan önce farenin altında tıklanabilir bir nesne var mı diye bakar
    public bool HasTarget => IsAlive(hovered);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Mouse.current == null) return;

        // Menü açıkken ya da fare bir UI butonunun üstündeyken dünyaya tıklanmaz
        if (MenuPanel.IsOpen || UIRoot.IsPointerOverUI)
        {
            SetHovered(null);
            return;
        }

        SetHovered(FindUnderMouse());

        if (IsAlive(hovered) && Mouse.current.leftButton.wasPressedThisFrame)
            Click(hovered);
    }

    // Farenin altındaki IInteractable'ı bulur (yoksa null)
    private IInteractable FindUnderMouse()
    {
        Camera cam = Camera.main; // kameranın Tag'i "MainCamera" olmalı
        if (cam == null) return null;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance)) return null;

        // Collider bir alt nesnede olabilir (örn. binanın içindeki küp), bu yüzden parent'lara da bakılır
        return hit.collider.GetComponentInParent<IInteractable>();
    }

    // Üzerine gelinen nesne değiştiyse eskisine "çıktın", yenisine "girdin" der
    private void SetHovered(IInteractable target)
    {
        if (ReferenceEquals(target, hovered)) return;

        if (IsAlive(hovered)) hovered.OnHoverExit();
        hovered = target;
        if (IsAlive(hovered)) hovered.OnHoverEnter();
    }

    private void Click(IInteractable target)
    {
        ToolModeController tool = ToolModeController.Instance;

        if (target is FarmPlot plot && tool != null)
        {
            if (tool.Mode == ToolMode.Seed && plot.State == PlotState.Plowed)
            {
                plot.TryPlant(tool.SelectedCrop);
                return;
            }
            if (tool.Mode == ToolMode.Fertilizer && plot.State == PlotState.Growing)
            {
                plot.TryFertilize();
                return;
            }
        }

        target.OnPrimaryClick();
    }

    // Nesne yok edildiyse (örn. ayrılan müşteri) Unity'de "== null" true döner.
    // Arayüz değişkeninde bu kontrol için önce Object'e çeviriyoruz.
    private static bool IsAlive(IInteractable target)
    {
        return target != null && (target as Object) != null;
    }
}
