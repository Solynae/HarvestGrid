using UnityEngine;
using UnityEngine.InputSystem;

// GEÇİCİ TEST ARACI – 3. Kişi'nin hotbar'ı ve InteractionManager'ı gelince silinir.
// Tuşlar: 1–5 tohum (SeedInventory sırası), 6 gübre, 0 araç yok. Sol tık: parsele uygula.
// Hotbar da aynı şeyi yapacak: araca göre FarmPlot.TryPlant / TryFertilize / OnPrimaryClick.
public class FarmTestTool : MonoBehaviour
{
    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private ToolMode tool = ToolMode.None;
    [SerializeField] private CropData selectedCrop;

    [Header("Görünüm")]
    [Tooltip("Sol üstteki test kutusunun büyütme oranı.")]
    [Range(1f, 5f)] [SerializeField] private float guiScale = 3f;

    private FarmPlot hoveredPlot;

    // Toast'ı 3. Kişi'nin Toast paneli gelene kadar burada gösteririz
    private string toastText = "";
    private float toastUntil;
    private const float ToastSeconds = 3f;

    private void OnEnable()  => GameEvents.OnToast += ShowToast;
    private void OnDisable() => GameEvents.OnToast -= ShowToast;

    private void ShowToast(string message)
    {
        toastText = message;
        toastUntil = Time.unscaledTime + ToastSeconds; // pause'da da süre işlesin
    }
    private ProductionBuilding hoveredBuilding; // kümes, ahır, kompost

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;

        ReadToolKeys();
        UpdateHover();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (hoveredPlot != null) UseTool(hoveredPlot);
            else if (hoveredBuilding != null) hoveredBuilding.OnPrimaryClick();
        }
    }

    // 1–5 tohum, 6 gübre, 0 araç yok
    private void ReadToolKeys()
    {
        Key[] seedKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };

        for (int i = 0; i < seedKeys.Length; i++)
        {
            if (Keyboard.current[seedKeys[i]].wasPressedThisFrame && SeedInventory.Instance != null
                && i < SeedInventory.Instance.Crops.Count)
            {
                tool = ToolMode.Seed;
                selectedCrop = SeedInventory.Instance.Crops[i];
            }
        }

        if (Keyboard.current.digit6Key.wasPressedThisFrame) tool = ToolMode.Fertilizer;
        if (Keyboard.current.digit0Key.wasPressedThisFrame) tool = ToolMode.None;
    }

    // Farenin altındaki parseli veya üretim binasını bulur ve hover olaylarını çağırır
    private void UpdateHover()
    {
        if (Camera.main == null) return; // kameranın tag'i "MainCamera" olmalı

        FarmPlot plot = null;
        hoveredBuilding = null;
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            plot = hit.collider.GetComponentInParent<FarmPlot>();
            hoveredBuilding = hit.collider.GetComponentInParent<ProductionBuilding>();
        }

        if (plot == hoveredPlot) return;

        if (hoveredPlot != null) hoveredPlot.OnHoverExit();
        hoveredPlot = plot;
        if (hoveredPlot != null) hoveredPlot.OnHoverEnter();
    }

    // Araç parselin durumuna uymuyorsa normal tıklama yapılır
    // (örnek: tohum seçiliyken hazır parsele tıklamak hasat eder).
    private void UseTool(FarmPlot plot)
    {
        if (tool == ToolMode.Seed && plot.State == PlotState.Plowed)
            plot.TryPlant(selectedCrop);
        else if (tool == ToolMode.Fertilizer && plot.State == PlotState.Growing)
            plot.TryFertilize();
        else
            plot.OnPrimaryClick();
    }

    // Ekranın sol üstünde seçili araç ve parsel etiketi (HUD gelene kadar)
    private void OnGUI()
    {
        string toolText = "Araç yok (0)";
        if (tool == ToolMode.Seed && selectedCrop != null)
            toolText = $"Tohum: {selectedCrop.itemType} ({SeedInventory.Instance.GetSeedCount(selectedCrop)} ücretsiz)";
        else if (tool == ToolMode.Fertilizer)
            toolText = "Gübre (6)";

        // Coin ve gübre sayısı (sahnede yöneticiler yoksa "-")
        string coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins.ToString() : "-";
        string fertilizer = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetCount(ItemType.Fertilizer).ToString() : "-";

        string label = hoveredPlot != null ? hoveredPlot.GetLabel()
                     : hoveredBuilding != null ? hoveredBuilding.GetLabel() : "";

        // GUI.matrix ile kutu ve yazı 2 kat büyük çizilir
        Matrix4x4 oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(guiScale, guiScale, 1f));

        // Sol alt köşe: sol üstte DebugPanel (F1), sağ üstte DEPO paneli var, üst üste binmesinler.
        // Matris büyüttüğü için ekran ölçüleri de aynı orana bölünür.
        float boxWidth = 420f;
        float boxHeight = 65f;
        float y = Screen.height / guiScale - boxHeight - 10f;
        GUI.Box(new Rect(10f, y, boxWidth, boxHeight), $"Coin: {coins}   Gübre: {fertilizer}\n{toolText}\n{label}");

        // Toast: ekranın alt ortasında son mesaj
        if (Time.unscaledTime < toastUntil)
        {
            float toastWidth = 500f;
            float toastX = (Screen.width / guiScale - toastWidth) * 0.5f;
            GUI.Box(new Rect(toastX, Screen.height / guiScale - 120f, toastWidth, 40f), toastText);
        }

        GUI.matrix = oldMatrix; // diğer GUI çizimleri etkilenmesin
    }
}
