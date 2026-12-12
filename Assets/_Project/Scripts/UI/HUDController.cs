using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 3. Kişi – Oyun içi bilgi ekranı (HUD).
// Üst orta: coin, level + XP çubuğu, itibar, gün ve hava (bugün / yarın), Silo ve Ambar doluluğu.
// Alt orta: hotbar (1–5 tohum, 6 gübre) ve farenin altındaki nesnenin yazısı.
// Sol üst DebugPanel'e (F1) ait olduğu için HUD oraya konmadı.
//
// Değerler GameEvents ile gelir: bir olay gelince "dirty" (yenilenmeli) işaretlenir,
// aynı karede birden çok olay gelse bile ekran tek kez yenilenir.
public class HUDController : MonoBehaviour
{
    [Tooltip("Hotbar yazıları (tohum sayısı) kaç saniyede bir yenilensin. Tohum için ayrı bir olay yok.")]
    [SerializeField] private float hotbarRefreshSeconds = 0.5f;

    private TextMeshProUGUI coinText;
    private TextMeshProUGUI levelText;
    private RectTransform xpFill;
    private RectTransform dayFill;   // günün ne kadarı geçti (sarı çubuk)
    private TextMeshProUGUI dayTimeText;   // yeni güne kalan süre (ör. 2:35)
    private int shownSecondsLeft = -1;
    private TextMeshProUGUI reputationText;
    private TextMeshProUGUI dayText;
    private TextMeshProUGUI storageText;
    private TextMeshProUGUI hoverText;
    private Image hoverBox;          // etiketin arkasındaki koyu kutu
    private Image hoverIcon;         // etikette geçen ürünün resmi (varsa)
    private string shownHoverLabel = "";
    private readonly Button[] slotButtons = new Button[ToolModeController.SlotCount];
    private readonly Image[] slotIcons = new Image[ToolModeController.SlotCount];
    private readonly Image[] slotBadges = new Image[ToolModeController.SlotCount];
    private readonly TextMeshProUGUI[] slotBadgeTexts = new TextMeshProUGUI[ToolModeController.SlotCount];
    private readonly Image[] slotFrames = new Image[ToolModeController.SlotCount];   // seçili slotun sarı çerçevesi
    private readonly Vector2[] slotPositions = new Vector2[ToolModeController.SlotCount];

    private bool dirty = true;
    private float hotbarTimer;
    private const float XpBarWidth = 160f;
    private const float DayBarWidth = 220f;
    private static readonly Color HoverTextColor = new Color(0.16f, 0.26f, 0.14f);
    private const float HoverPadding = 14f;    // etiket kutusunun iç kenar boşluğu
    private const float HoverIconSize = 28f;

    private void OnEnable()
    {
        GameEvents.OnCoinsChanged += HandleInt;
        GameEvents.OnXPChanged += HandleXP;
        GameEvents.OnLevelUp += HandleInt;
        GameEvents.OnReputationChanged += HandleInt;
        GameEvents.OnItemsChanged += MarkDirty;
        GameEvents.OnDayStarted += HandleDay;
    }

    private void OnDisable()
    {
        GameEvents.OnCoinsChanged -= HandleInt;
        GameEvents.OnXPChanged -= HandleXP;
        GameEvents.OnLevelUp -= HandleInt;
        GameEvents.OnReputationChanged -= HandleInt;
        GameEvents.OnItemsChanged -= MarkDirty;
        GameEvents.OnDayStarted -= HandleDay;
        if (ToolModeController.Instance != null) ToolModeController.Instance.OnToolChanged -= RefreshHotbar;
    }

    // Olayların parametreleri farklı; hepsi sadece "yenile" demek için kullanılıyor
    private void HandleInt(int _) => dirty = true;
    private void HandleXP(int cur, int req) => dirty = true;
    private void HandleDay(WeatherType today, WeatherType tomorrow) => dirty = true;
    private void MarkDirty() => dirty = true;

    private void Start()
    {
        BuildTopBar();
        BuildHotbar();
        BuildShortcutButtons();

        if (ToolModeController.Instance != null) ToolModeController.Instance.OnToolChanged += RefreshHotbar;
        RefreshHotbar();
    }

    private void Update()
    {
        if (dirty)
        {
            dirty = false;
            RefreshTopBar();
        }

        // Pause'da da çalışsın diye unscaled zaman (bu bir oyun zamanlayıcısı değil, ekran yenileme)
        hotbarTimer -= Time.unscaledDeltaTime;
        if (hotbarTimer <= 0f)
        {
            hotbarTimer = hotbarRefreshSeconds;
            RefreshHotbar();
        }

        RefreshDayBar();

        RefreshHoverLabel();
    }

    // ---------- Kısayol butonları ----------

    // Sağ üstte, "Depo (B)" butonunun solunda: Albüm (C) ve Köy (V).
    // Tuşları bilmeyen oyuncu da bu pencereleri bulabilsin diye. Pencereler 2. Kişi'nin
    // (CollectionAlbum, VillagePanel); butonlar sadece onların Open/Close metodlarını çağırır.
    private void BuildShortcutButtons()
    {
        Transform layer = UIRoot.Instance.HudLayer;

        Button album = UIFactory.CreateButton("AlbumButton", layer, "Albüm (C)", 22f, ToggleAlbum);
        UIFactory.Place((RectTransform)album.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-176f, -90f), new Vector2(150f, 48f));

        Button village = UIFactory.CreateButton("VillageButton", layer, "Köy (V)", 22f, ToggleVillage);
        UIFactory.Place((RectTransform)village.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-336f, -90f), new Vector2(150f, 48f));
    }

    private void ToggleAlbum()
    {
        if (MenuPanel.IsOpen || ZesnaGuide.IsShowing) return; // C tuşuyla aynı kurallar
        CollectionAlbum album = FindFirstObjectByType<CollectionAlbum>();
        if (album == null) return;
        if (CollectionAlbum.IsOpen) album.Close(); else album.Open();
    }

    private void ToggleVillage()
    {
        if (MenuPanel.IsOpen || ZesnaGuide.IsShowing || VillagePanel.Instance == null) return; // V tuşuyla aynı kurallar
        if (VillagePanel.IsOpen) VillagePanel.Instance.Close(); else VillagePanel.Instance.Open();
    }

    // ---------- Üst bar ----------

    private void BuildTopBar()
    {
        Transform layer = UIRoot.Instance.HudLayer;

        Image bar = UIFactory.CreateStyledPanel("TopBar", layer);
        UIFactory.Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(1400f, 64f));

        // Soldan sağa: coin | level + XP | itibar | gün + hava | depo
        coinText = CreateBarText(bar.transform, -580f, 170f);
        levelText = CreateBarText(bar.transform, -380f, 230f);
        reputationText = CreateBarText(bar.transform, -180f, 170f);
        dayText = CreateBarText(bar.transform, 110f, 390f);
        storageText = CreateBarText(bar.transform, 480f, 320f);

        // XP çubuğu: koyu arka plan + genişliği XP oranına göre değişen yeşil dolgu
        Image xpBack = UIFactory.CreatePanel("XpBack", bar.transform, new Color(0f, 0f, 0f, 0.5f));
        UIFactory.Place(xpBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-380f, -21f), new Vector2(XpBarWidth, 12f));
        Image fill = UIFactory.CreatePanel("XpFill", xpBack.transform, UIFactory.FreshColor);
        xpFill = fill.rectTransform;
        UIFactory.Place(xpFill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 12f));

        // Gün çubuğu: "Gün X" yazısının altında, gün ilerledikçe dolan sarı çizgi (yeni güne ne kadar kaldı)
        Image dayBack = UIFactory.CreatePanel("DayBack", bar.transform, new Color(0f, 0f, 0f, 0.5f));
        UIFactory.Place(dayBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, -21f), new Vector2(DayBarWidth, 12f));
        Image dayFillImage = UIFactory.CreatePanel("DayFill", dayBack.transform, new Color(1f, 0.82f, 0.3f));
        dayFill = dayFillImage.rectTransform;
        UIFactory.Place(dayFill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 12f));

        // Çubuğun sağında kalan süre
        dayTimeText = UIFactory.CreateText("DayTime", bar.transform, "", 18f, TextAlignmentOptions.Left);
        UIFactory.Place(dayTimeText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(260f, -21f), new Vector2(70f, 24f));
    }

    // Farenin altındaki nesnenin yazısı. Yazı değişince kutunun genişliği yazıya göre ayarlanır,
    // yazı boşsa kutu gizlenir.
    private void RefreshHoverLabel()
    {
        if (hoverBox == null) return;
        string label = InteractionManager.Instance != null ? InteractionManager.Instance.HoverLabel : "";
        if (label == null) label = "";
        if (label == shownHoverLabel) return;

        shownHoverLabel = label;
        hoverBox.gameObject.SetActive(label != "");
        if (label == "") return;

        Sprite icon = UIFactory.FindItemIconIn(label);
        hoverIcon.sprite = icon;
        hoverIcon.gameObject.SetActive(icon != null);

        // Yazı sola yaslı: ikon varsa ikonun hemen bitişiğinden başlar
        float textStart = icon != null ? HoverPadding + HoverIconSize + 6f : HoverPadding;
        hoverText.text = label;
        // Hırsızın üstüne gelince yazı kırmızı (diğerleri koyu yeşil)
        hoverText.color = UIFactory.IsThiefText(label) ? UIFactory.AlertColor : HoverTextColor;
        hoverText.margin = new Vector4(textStart, 0f, 0f, 0f);
        // Tren/helikopter gibi iki satırlı etiketler de sığsın: kutu yazının hem enine hem boyuna göre büyür
        Vector2 textSize = hoverText.GetPreferredValues(label);
        float width = textStart + textSize.x + HoverPadding;
        float height = Mathf.Max(40f, textSize.y + 14f);
        hoverBox.rectTransform.sizeDelta = new Vector2(width, height);
    }

    // TimeManager.DayProgress 0 (gün başı) ile 1 (gün sonu) arasında; çubuğun genişliği buna göre
    private void RefreshDayBar()
    {
        if (dayFill == null || TimeManager.Instance == null) return;
        float progress = Mathf.Clamp01(TimeManager.Instance.DayProgress);
        dayFill.sizeDelta = new Vector2(DayBarWidth * progress, dayFill.sizeDelta.y);

        // Kalan süre (oyun saniyesi). Yazı sadece saniye değişince yenilenir.
        int secondsLeft = Mathf.CeilToInt((1f - progress) * TimeManager.Instance.DayLengthSeconds);
        if (dayTimeText != null && secondsLeft != shownSecondsLeft)
        {
            shownSecondsLeft = secondsLeft;
            dayTimeText.text = $"{secondsLeft / 60}:{secondsLeft % 60:00}";
        }
    }

    private TextMeshProUGUI CreateBarText(Transform parent, float x, float width)
    {
        TextMeshProUGUI text = UIFactory.CreateText("Text", parent, "", 24f);
        // Tek satırda kalsın; sığmazsa yazı biraz küçülsün (alt alta kaymasın)
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = 24f;
        UIFactory.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 4f), new Vector2(width, 50f));
        return text;
    }

    private void RefreshTopBar()
    {
        if (coinText == null) return;

        coinText.text = EconomyManager.Instance != null ? $"Coin: {EconomyManager.Instance.Coins}" : "Coin: -";

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager p = ProgressionManager.Instance;
            levelText.text = $"Level {p.Level}  ({p.XP}/{p.XPToNext} XP)";
            float ratio = p.XPToNext > 0 ? Mathf.Clamp01((float)p.XP / p.XPToNext) : 0f;
            xpFill.sizeDelta = new Vector2(XpBarWidth * ratio, xpFill.sizeDelta.y);
        }

        reputationText.text = ReputationManager.Instance != null ? $"İtibar: {ReputationManager.Instance.Reputation}" : "İtibar: -";

        string day = TimeManager.Instance != null ? $"Gün {TimeManager.Instance.CurrentDay}" : "Gün -";
        string weather = WeatherSystem.Instance != null
            ? $"{UIFactory.WeatherName(WeatherSystem.Instance.Today)}  (Yarın: {UIFactory.WeatherName(WeatherSystem.Instance.Tomorrow)})"
            : "";
        dayText.text = $"{day}  {weather}";

        InventoryManager inv = InventoryManager.Instance;
        storageText.text = inv != null
            ? $"Silo {inv.GetUsed(StorageType.Silo)}/{inv.GetCapacity(StorageType.Silo)}   Ambar {inv.GetUsed(StorageType.Barn)}/{inv.GetCapacity(StorageType.Barn)}"
            : "";
    }

    // ---------- Hotbar ----------

    private void BuildHotbar()
    {
        Transform layer = UIRoot.Instance.HudLayer;

        RectTransform bar = UIFactory.CreateRect("Hotbar", layer);
        UIFactory.Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1000f, 96f));

        float slotWidth = 150f;
        float gap = 16f;
        float startX = -(ToolModeController.SlotCount - 1) * (slotWidth + gap) * 0.5f;

        for (int i = 0; i < ToolModeController.SlotCount; i++)
        {
            int slot = i; // butonun tıklama fonksiyonu doğru slotu hatırlasın diye kopya
            Vector2 position = new Vector2(startX + i * (slotWidth + gap), 0f);
            slotPositions[i] = position;

            // Seçili slot çerçevesi: butondan biraz büyük, parlak sarı. Butondan ÖNCE oluşturulur
            // ki butonun arkasında kalsın ve sadece kenarları görünsün.
            // Panel görseli açık gri olduğu için sarıya boyanınca gerçekten sarı görünür
            // (yeşil buton görseli boyanınca koyu yeşile dönüyordu).
            Image frame = UIFactory.CreatePanel("SelectFrame", bar, new Color(1f, 0.82f, 0.15f, 1f));
            if (UIFactory.PanelSprite != null) { frame.sprite = UIFactory.PanelSprite; frame.type = Image.Type.Sliced; }
            frame.raycastTarget = false;
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(slotWidth + 18f, 106f));
            frame.gameObject.SetActive(false);
            slotFrames[i] = frame;

            Button button = UIFactory.CreateButton($"Slot{i + 1}", bar, "", 20f, () => SelectSlot(slot));
            UIFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                position, new Vector2(slotWidth, 88f));
            slotButtons[i] = button;

            // Ürün adı kalın ve koyu kenarlı olsun: yeşil butonun üstünde daha kolay okunur
            TextMeshProUGUI label = UIFactory.GetLabelText(button);
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(30, 60, 30, 255);

            // Ürün ikonu: butonun üst ortasında. İkon yoksa gizlenir, sadece yazı kalır.
            Image icon = UIFactory.CreatePanel("Icon", button.transform, Color.white);
            icon.preserveAspect = true;  // ikon ezilip uzamasın
            icon.raycastTarget = false;  // tıklama butona gitsin
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(46f, 46f));
            slotIcons[i] = icon;

            // Kısayol tuşu: sol üst köşede küçük numara
            TextMeshProUGUI key = UIFactory.CreateText("Key", button.transform, $"{i + 1}", 18f, TextAlignmentOptions.TopLeft);
            key.fontStyle = FontStyles.Bold;
            UIFactory.Place(key.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -4f), new Vector2(30f, 24f));

            // Rozet: sağ üst köşede tohum/gübre sayısı
            Image badge = UIFactory.CreatePanel("Badge", button.transform, new Color(0.75f, 0.2f, 0.15f, 1f));
            badge.raycastTarget = false;
            UIFactory.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-10f, -10f), new Vector2(40f, 26f));
            TextMeshProUGUI badgeText = UIFactory.CreateText("Count", badge.transform, "", 18f);
            UIFactory.Stretch(badgeText.rectTransform);
            slotBadges[i] = badge;
            slotBadgeTexts[i] = badgeText;
        }

        // Farenin altındaki nesnenin yazısı (örn. "Buğday büyüyor – 12 sn"), hotbar'ın hemen üstünde
        // Açık, beyazımsı ve hafif saydam tek parça kutu: okunur ama oyunun önüne geçmez.
        // İçinde koyu yeşil kalın yazı. Kutu yazının boyuna göre uzayıp kısalır.
        hoverBox = UIFactory.CreatePanel("HoverLabel", layer, new Color(0.98f, 0.97f, 0.92f, 0.72f));
        hoverBox.raycastTarget = false;
        UIFactory.Place(hoverBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 132f), new Vector2(300f, 40f));

        // Etikette bir ürün adı geçiyorsa (örn. "Havuç büyüyor") yazının hemen solunda o ürünün resmi
        hoverIcon = UIFactory.CreatePanel("Icon", hoverBox.transform, Color.white);
        hoverIcon.preserveAspect = true;
        hoverIcon.raycastTarget = false;
        UIFactory.Place(hoverIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(HoverPadding, 0f), new Vector2(HoverIconSize, HoverIconSize));
        hoverIcon.rectTransform.pivot = new Vector2(0f, 0.5f);

        hoverText = UIFactory.CreateText("Text", hoverBox.transform, "", 21f, TextAlignmentOptions.Left);
        hoverText.fontStyle = FontStyles.Bold;
        hoverText.color = HoverTextColor;
        hoverText.outlineWidth = 0f;   // açık zeminde kenar çizgisine gerek yok
        hoverText.textWrappingMode = TextWrappingModes.NoWrap;
        UIFactory.Stretch(hoverText.rectTransform);
        hoverBox.gameObject.SetActive(false);
    }

    private void SelectSlot(int slot)
    {
        if (ToolModeController.Instance != null) ToolModeController.Instance.SelectSlot(slot);
    }

    // Her slot: ikon (ItemData.icon) + ürün adı + rozet.
    // Rozet: ücretsiz tohum varsa sayısı, bitince tohum fiyatı ("2c"), gübre slotunda gübre sayısı.
    private void RefreshHotbar()
    {
        if (slotButtons[0] == null) return;

        int selected = ToolModeController.Instance != null ? ToolModeController.Instance.SelectedSlot : -1;

        for (int i = 0; i < ToolModeController.SlotCount; i++)
        {
            ItemType? item = null;
            string badge = "";

            if (i == ToolModeController.FertilizerSlot)
            {
                item = ItemType.Fertilizer;
                int count = InventoryManager.Instance != null ? InventoryManager.Instance.GetCount(ItemType.Fertilizer) : 0;
                badge = count.ToString();
            }
            else if (SeedInventory.Instance != null && i < SeedInventory.Instance.Crops.Count)
            {
                CropData crop = SeedInventory.Instance.Crops[i];
                item = crop.itemType;
                int seeds = SeedInventory.Instance.GetSeedCount(crop);
                badge = seeds > 0 ? seeds.ToString() : $"{crop.seedCost}c";
            }

            // İkon: ItemData'da ikon varsa göster, yazıyı alta al. Yoksa yazı ortada kalır.
            Sprite sprite = item.HasValue ? GetIcon(item.Value) : null;
            slotIcons[i].sprite = sprite;
            slotIcons[i].enabled = sprite != null;

            TextMeshProUGUI label = UIFactory.GetLabelText(slotButtons[i]);
            label.text = item.HasValue ? UIFactory.ItemName(item.Value) : "-";
            label.alignment = sprite != null ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Center;
            label.margin = new Vector4(4f, 0f, 4f, sprite != null ? 14f : 0f);

            slotBadges[i].gameObject.SetActive(badge != "");
            slotBadgeTexts[i].text = badge;

            // Seçili slot: sarı çerçeve görünür, slot biraz yukarı kalkar ve büyür
            bool isSelected = i == selected;
            // Butonun rengi değişmesin (sarıyla boyanınca bulanık yeşile dönüyordu); vurguyu çerçeve yapıyor
            UIFactory.SetButtonSelected(slotButtons[i], false);
            slotFrames[i].gameObject.SetActive(isSelected);
            float lift = isSelected ? 10f : 0f;
            ((RectTransform)slotButtons[i].transform).anchoredPosition = slotPositions[i] + new Vector2(0f, lift);
            slotFrames[i].rectTransform.anchoredPosition = slotPositions[i] + new Vector2(0f, lift);
            slotButtons[i].transform.localScale = isSelected ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
            slotFrames[i].transform.localScale = slotButtons[i].transform.localScale;
        }
    }

    private static Sprite GetIcon(ItemType type)
    {
        if (InventoryManager.Instance == null) return null;
        ItemData data = InventoryManager.Instance.GetData(type);
        return data != null ? data.icon : null;
    }
}
