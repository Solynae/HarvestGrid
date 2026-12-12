using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 3. Kişi – Oyuncunun elindeki aracı tutar (hotbar'ın mantığı).
// Slotlar: 0–4 = tohumlar (SeedInventory sırası: buğday, mısır, havuç, domates, çilek), 5 = gübre.
// Klavye: 1–6 araç seçer, 0 veya sağ tık aracı bırakır. Aynı slota tekrar basmak da bırakır.
// Hotbar butonları (HUDController) da SelectSlot'u çağırır.
public class ToolModeController : MonoBehaviour
{
    public static ToolModeController Instance { get; private set; }

    public const int FertilizerSlot = 5;
    public const int SlotCount = 6;

    public ToolMode Mode { get; private set; } = ToolMode.None;
    public CropData SelectedCrop { get; private set; }
    public int SelectedSlot { get; private set; } = -1; // -1 = araç yok

    // Araç değişince HUD hotbar'ı yeniler
    public event Action OnToolChanged;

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
        if (MenuPanel.IsOpen || Keyboard.current == null) return;

        Key[] slotKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
        for (int i = 0; i < slotKeys.Length; i++)
        {
            if (Keyboard.current[slotKeys[i]].wasPressedThisFrame) SelectSlot(i);
        }

        bool rightClick = CameraController.RightClickThisFrame;   // sağ tuşla sürükleme (kamera) aracı bırakmaz
        if (Keyboard.current.digit0Key.wasPressedThisFrame || rightClick) Clear();
    }

    public void SelectSlot(int slot)
    {
        // Seçili slota tekrar basmak aracı bırakır
        if (slot == SelectedSlot)
        {
            Clear();
            return;
        }

        if (slot == FertilizerSlot)
        {
            Mode = ToolMode.Fertilizer;
            SelectedCrop = null;
        }
        else
        {
            if (SeedInventory.Instance == null || slot < 0 || slot >= SeedInventory.Instance.Crops.Count) return;
            Mode = ToolMode.Seed;
            SelectedCrop = SeedInventory.Instance.Crops[slot];
        }

        SelectedSlot = slot;
        OnToolChanged?.Invoke();
    }

    public void Clear()
    {
        if (Mode == ToolMode.None) return;

        Mode = ToolMode.None;
        SelectedCrop = null;
        SelectedSlot = -1;
        OnToolChanged?.Invoke();
    }
}
