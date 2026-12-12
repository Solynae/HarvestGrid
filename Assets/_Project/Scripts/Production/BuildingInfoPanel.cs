using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Bina bilgi paneli: kümes, ahır ya da ambara SAĞ tıklanınca ekranın ortasında açılır.
// Sol tık eskisi gibi kalır (yem ver / ürün topla / depoyu büyüt), çünkü o InteractionManager'ın işi.
// Kümes/ahır: binanın içi (tahta duvar + saman zemin), yan yana hareket eden hayvanlar,
//             altta girdi -> çıktı, kalan süre ve "Yem ver / Topla" butonu (binaya sol tıklamakla aynı).
//             Hayvana tıklanınca zıplar ve sesi çalar (hayvan başına bakım yok, kapsam dışı).
// Ambar: doluluk (ör. 12/30) ve içindeki ürünler ikon + adetle.
// Panel kendi başına bir şey değiştirmez, okur: veriler ProductionBuilding (BalanceSettings), ItemData ve InventoryManager'dan gelir.
// Arayüz 3. Kişi'nin UIFactory'si ve teması ile kurulur, onun dosyalarına dokunmaz.
public class BuildingInfoPanel : MonoBehaviour
{
    public static BuildingInfoPanel Instance { get; private set; }

    [SerializeField] private float maxRayDistance = 500f;

    [Header("Renkler")]
    [SerializeField] private Color missingColor = new Color(0.94f, 0.47f, 0.39f);  // girdi yetmiyorsa
    [SerializeField] private Color barColor = new Color(0.42f, 0.83f, 0.42f);      // süre çubuğu
    [SerializeField] private Color capacityColor = new Color(0.90f, 0.78f, 0.29f); // doluluk çubuğu
    [SerializeField] private Color wallColor = new Color(0.59f, 0.38f, 0.23f);     // ahır duvarı
    [SerializeField] private Color plankColor = new Color(0.47f, 0.30f, 0.17f);    // tahta çizgileri
    [SerializeField] private Color floorColor = new Color(0.87f, 0.73f, 0.38f);    // saman zemin

    [Header("Hayvan hareketi")]
    [SerializeField] private float bobHeight = 8f;    // zıplama yüksekliği (piksel)
    [SerializeField] private float bobSpeed = 2.5f;   // ne kadar hızlı zıplasın
    [SerializeField] private float squash = 0.03f;   // nefes alır gibi esneme oranı
    [SerializeField] private float jumpHeight = 40f;  // tıklanınca zıplama yüksekliği
    [SerializeField] private float jumpTime = 0.35f;  // tıklanınca zıplama süresi (saniye)

    // Panelin boyutu ve iç düzeni (piksel, 1920x1080 referansında)
    private const float Width = 760f, Height = 440f, Pad = 24f;
    private const float PenHeight = 230f, AnimalSize = 140f;
    private const int MaxAnimals = 6;
    private const int Columns = 6;
    private const float SlotSize = 100f, SlotGap = 14f;

    private BuildingInfoTarget target;   // şu an gösterilen bina (yoksa panel kapalı)

    private GameObject panel;
    private TextMeshProUGUI title;

    // Kümes / ahır parçaları
    private GameObject productionGroup;
    private RectTransform pen;                                   // binanın içi
    private readonly List<RectTransform> animals = new List<RectTransform>();
    private readonly float[] jumpLeft = new float[MaxAnimals];   // tıklanan hayvanın kalan zıplama süresi
    private float animTime;                                      // hareketin saati (oyun zamanıyla ilerler)
    private Image inputIcon, outputIcon;
    private TextMeshProUGUI inputText, outputText, statusText;
    private GameObject timeBar;
    private RectTransform timeBarFill;
    private Button actionButton;          // "Yem ver / Topla": binaya sol tıklamakla aynı işi yapar
    private TextMeshProUGUI actionLabel;

    // Ambar parçaları
    private GameObject storageGroup;
    private TextMeshProUGUI capacityText;
    private RectTransform capacityBarFill;
    private readonly List<Slot> slots = new List<Slot>();

    // Ambarın bir ürün kutusu: arka plan, ikon, adet
    private class Slot
    {
        public ItemType type;
        public RectTransform root;
        public Image icon;
        public TextMeshProUGUI count;
    }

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

    private void Start()
    {
        if (UIRoot.Instance == null)
        {
            Debug.LogError("[BuildingInfoPanel] Sahnede UIRoot yok.");
            return;
        }
        BuildPanel(UIRoot.Instance.HudLayer);
        Hide();
    }

    private void Update()
    {
        if (panel == null) return;

        // Menü ya da Zesna'nın anlatımı açıkken panel kapanır ve sağ tık dinlenmez
        if (MenuPanel.IsOpen || ZesnaGuide.IsShowing)
        {
            Hide();
            return;
        }

        if (CameraController.RightClickThisFrame && !UIRoot.IsPointerOverUI)   // sağ tuşla sürükleme (kamera) paneli açmaz
            HandleRightClick();

        if (target == null) return;
        Refresh();
        if (productionGroup.activeSelf) AnimateAnimals();
    }

    // Sağ tık: binaya tıklandıysa onu göster, aynı binaya tekrar ya da boş yere tıklandıysa kapat
    private void HandleRightClick()
    {
        BuildingInfoTarget clicked = FindUnderMouse();
        if (clicked == null || clicked == target) Hide();
        else Show(clicked);
    }

    // Farenin altındaki binayı bulur (InteractionManager'daki ışınla aynı mantık)
    private BuildingInfoTarget FindUnderMouse()
    {
        Camera cam = Camera.main;
        if (cam == null) return null;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance)) return null;
        return hit.collider.GetComponentInParent<BuildingInfoTarget>();
    }

    public void Show(BuildingInfoTarget newTarget)
    {
        target = newTarget;
        bool isProduction = target.Building != null;
        productionGroup.SetActive(isProduction);
        storageGroup.SetActive(!isProduction);
        if (isProduction) SetupAnimals();
        panel.SetActive(true);
        Refresh();
    }

    public void Hide()
    {
        target = null;
        if (panel != null) panel.SetActive(false);
    }

    // ---------- Hayvanlar ----------

    // Binanın hayvan resmini ve sayısını uygular, hayvanları zemine eşit aralıkla dizer
    private void SetupAnimals()
    {
        int count = target.AnimalIcon != null ? Mathf.Min(target.AnimalCount, MaxAnimals) : 0;
        float penWidth = Width - 2 * Pad;

        for (int i = 0; i < animals.Count; i++)
        {
            bool visible = i < count;
            animals[i].gameObject.SetActive(visible);
            jumpLeft[i] = 0f;
            if (!visible) continue;

            animals[i].GetComponent<Image>().sprite = target.AnimalIcon;
            animals[i].anchoredPosition = new Vector2((i + 0.5f) * penWidth / count, 10f);
        }
    }

    // Her hayvan farklı zamanlamayla hafifçe zıplar ve esner. Oyun zamanıyla ilerler, pause'da durur.
    private void AnimateAnimals()
    {
        float dt = TimeManager.GameDeltaTime;
        animTime += dt;

        for (int i = 0; i < animals.Count; i++)
        {
            RectTransform animal = animals[i];
            if (!animal.gameObject.activeSelf) continue;

            float phase = animTime * bobSpeed + i * 1.3f;   // i * 1.3: hepsi aynı anda zıplamasın
            float y = 10f + Mathf.Abs(Mathf.Sin(phase)) * bobHeight;

            // Tıklanan hayvan: yarım sinüs eğrisiyle yukarı çıkıp iner
            if (jumpLeft[i] > 0f)
            {
                jumpLeft[i] = Mathf.Max(0f, jumpLeft[i] - dt);
                float progress = 1f - jumpLeft[i] / jumpTime;
                y += Mathf.Sin(progress * Mathf.PI) * jumpHeight;
            }

            animal.anchoredPosition = new Vector2(animal.anchoredPosition.x, y);
            animal.localScale = new Vector3(1f, 1f + Mathf.Sin(phase * 2f) * squash, 1f);
        }
    }

    // Hayvana tıklanınca: zıplar ve sesi çalar (AudioManager'ın Play servisi)
    private void OnAnimalClicked(int index)
    {
        if (target == null) return;
        jumpLeft[index] = jumpTime;
        if (AudioManager.Instance != null && target.AnimalSound != SfxId.None)
            AudioManager.Instance.Play(target.AnimalSound);
    }

    // ---------- Her karede yazıları güncelle ----------

    private void Refresh()
    {
        ProductionBuilding building = target.Building;
        if (building != null) RefreshProduction(building);
        else RefreshStorage(target.Storage);
    }

    private void RefreshProduction(ProductionBuilding b)
    {
        title.text = b.DisplayName;

        // Girdi: tek ürünse ikon + "sende X", değilse (kompost) sadece yazı
        InventoryManager inv = InventoryManager.Instance;
        bool enoughInput = true;   // kompostta (InputItem yok) kontrolü bina kendisi yapar
        if (b.InputItem.HasValue)
        {
            ItemType input = b.InputItem.Value;
            int have = inv != null ? inv.GetCount(input) : 0;
            enoughInput = have >= b.InputAmount;
            SetIcon(inputIcon, input);
            inputText.text = $"{b.InputAmount} {UIFactory.ItemName(input)} (sende {have})";
            inputText.color = enoughInput ? UIFactory.TextColor : missingColor;
        }
        else
        {
            inputIcon.enabled = false;
            inputText.text = b.InputDescription;
            inputText.color = UIFactory.TextColor;
        }

        SetIcon(outputIcon, b.Output);
        outputText.text = $"{b.OutputCount} {UIFactory.ItemName(b.Output)}";

        switch (b.State)
        {
            case ProductionState.Working:
                statusText.text = $"Kalan: {Mathf.CeilToInt(b.RemainingSeconds)} sn";
                timeBar.SetActive(true);
                float done = b.TotalSeconds > 0f ? 1f - b.RemainingSeconds / b.TotalSeconds : 1f;
                SetFill(timeBarFill, done);
                SetAction("Hazırlanıyor...", false);
                break;
            case ProductionState.Ready:
                statusText.text = "Ürün hazır!";
                timeBar.SetActive(false);
                SetAction("Topla", true);
                break;
            default:
                statusText.text = "Boşta – yem bekliyor";
                timeBar.SetActive(false);
                // Girdi yetmiyorsa buton soluk görünür ve tıklanamaz
                SetAction($"Yem ver ({b.InputDescription})", enoughInput);
                break;
        }
    }

    private void SetAction(string label, bool canClick)
    {
        actionLabel.text = label;
        actionButton.interactable = canClick;
    }

    // Buton, binaya sol tıklamakla aynı metodu çağırır: boştaysa yem verir, hazırsa ürünü toplar.
    // Yeni bir oyun mantığı yok; ses, XP, toast ve depo kontrolü yine binanın kendi kodunda.
    private void OnActionClicked()
    {
        if (target != null && target.Building != null) target.Building.OnPrimaryClick();
    }

    private void RefreshStorage(StorageType storage)
    {
        title.text = storage == StorageType.Silo ? "Silo" : "Ambar";

        InventoryManager inv = InventoryManager.Instance;
        if (inv == null)
        {
            capacityText.text = "Depo bulunamadı.";
            return;
        }

        int used = inv.GetUsed(storage);
        int capacity = inv.GetCapacity(storage);
        capacityText.text = $"Kapasite {used}/{capacity}";
        SetFill(capacityBarFill, capacity > 0 ? (float)used / capacity : 0f);

        // Bu depoya giren ve elde olan ürünleri sırayla kutulara diz, diğer kutuları gizle
        int shown = 0;
        foreach (Slot slot in slots)
        {
            ItemData data = inv.GetData(slot.type);
            int count = inv.GetCount(slot.type);
            bool visible = data != null && data.storage == storage && count > 0;
            slot.root.gameObject.SetActive(visible);
            if (!visible) continue;

            slot.icon.sprite = data.icon;
            slot.icon.enabled = data.icon != null;
            slot.count.text = count.ToString();
            int col = shown % Columns, row = shown / Columns;
            slot.root.anchoredPosition = new Vector2(Pad + col * (SlotSize + SlotGap), -130f - row * (SlotSize + SlotGap));
            shown++;
        }
    }

    // ---------- Paneli bir kez kur ----------

    private void BuildPanel(Transform layer)
    {
        Image background = UIFactory.CreateStyledPanel("BuildingInfoPanel", layer);
        // Ekranın ortası: Depo paneli (B) sağ kenarda olduğu için çakışmaz
        UIFactory.Place(background.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Height));
        panel = background.gameObject;

        title = UIFactory.CreateText("Title", panel.transform, "", 36f);
        PlaceTopLeft(title.rectTransform, new Vector2(0f, -8f), new Vector2(Width, 52f));

        Button close = UIFactory.CreateButton("Close", panel.transform, "X", 24f, Hide);
        PlaceTopLeft((RectTransform)close.transform, new Vector2(Width - 60f, -14f), new Vector2(44f, 40f));

        BuildProductionGroup();
        BuildStorageGroup();
    }

    private void BuildProductionGroup()
    {
        productionGroup = Group("Production");
        Transform g = productionGroup.transform;

        BuildPen(g);

        // Alt satır: Girdi [ikon] yazı  →  Çıktı [ikon] yazı
        float rowY = -64f - PenHeight - 18f;
        CreateLeftText("InputLabel", g, 24f, new Vector2(Pad, rowY), new Vector2(70f, 44f)).text = "Girdi";
        inputIcon = CreateIcon("InputIcon", g, new Vector2(Pad + 70f, rowY), 44f);
        inputText = CreateLeftText("InputText", g, 24f, new Vector2(Pad + 122f, rowY), new Vector2(230f, 44f));
        CreateLeftText("Arrow", g, 28f, new Vector2(Pad + 360f, rowY), new Vector2(40f, 44f)).text = "→";
        CreateLeftText("OutputLabel", g, 24f, new Vector2(Pad + 410f, rowY), new Vector2(70f, 44f)).text = "Çıktı";
        outputIcon = CreateIcon("OutputIcon", g, new Vector2(Pad + 480f, rowY), 44f);
        outputText = CreateLeftText("OutputText", g, 24f, new Vector2(Pad + 532f, rowY), new Vector2(180f, 44f));

        // En alt satır: durum yazısı + süre çubuğu solda, "Yem ver / Topla" butonu sağda
        float statusY = rowY - 56f;
        const float buttonWidth = 230f;
        statusText = CreateLeftText("Status", g, 24f, new Vector2(Pad, statusY), new Vector2(300f, 44f));
        timeBar = CreateBar("TimeBar", g, new Vector2(Pad + 170f, statusY - 12f), new Vector2(Width - 2 * Pad - 170f - buttonWidth - 20f, 18f), barColor, out timeBarFill);

        actionButton = UIFactory.CreateButton("Action", g, "", 22f, OnActionClicked);
        PlaceTopLeft((RectTransform)actionButton.transform, new Vector2(Width - Pad - buttonWidth, statusY + 2f), new Vector2(buttonWidth, 48f));
        actionLabel = UIFactory.GetLabelText(actionButton);
    }

    // Binanın içi: üstte tahta duvar (yatay çizgili), altta saman zemin ve üzerinde hayvanlar
    private void BuildPen(Transform parent)
    {
        float penWidth = Width - 2 * Pad;
        pen = UIFactory.CreateRect("Pen", parent);
        PlaceTopLeft(pen, new Vector2(Pad, -64f), new Vector2(penWidth, PenHeight));

        float wallHeight = PenHeight * 0.6f;
        Image wall = UIFactory.CreatePanel("Wall", pen, wallColor);
        PlaceTopLeft(wall.rectTransform, Vector2.zero, new Vector2(penWidth, wallHeight));
        for (int i = 1; i < 5; i++)
        {
            Image plank = UIFactory.CreatePanel("Plank", pen, plankColor);
            PlaceTopLeft(plank.rectTransform, new Vector2(0f, -wallHeight * i / 5f), new Vector2(penWidth, 3f));
        }

        Image floor = UIFactory.CreatePanel("Floor", pen, floorColor);
        PlaceTopLeft(floor.rectTransform, new Vector2(0f, -wallHeight), new Vector2(penWidth, PenHeight - wallHeight));

        // Hayvanlar: hepsi baştan kurulur, Show'da kaç tanesinin görüneceği seçilir.
        // Alt orta noktalarından (pivot 0.5, 0) zemine basarlar.
        for (int i = 0; i < MaxAnimals; i++)
        {
            Image animal = UIFactory.CreatePanel("Animal" + i, pen, Color.white);
            animal.preserveAspect = true;
            UIFactory.Place(animal.rectTransform, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(AnimalSize, AnimalSize));

            int index = i; // butona hangi hayvan olduğunu hatırlatmak için kopya
            animal.gameObject.AddComponent<Button>().onClick.AddListener(() => OnAnimalClicked(index));
            animals.Add(animal.rectTransform);
        }
    }

    private void BuildStorageGroup()
    {
        storageGroup = Group("Storage");
        Transform g = storageGroup.transform;

        capacityText = CreateLeftText("Capacity", g, 26f, new Vector2(Pad, -70f), new Vector2(200f, 44f));
        CreateBar("CapacityBar", g, new Vector2(Pad + 200f, -84f), new Vector2(Width - 2 * Pad - 200f, 18f), capacityColor, out capacityBarFill);

        // Her ürün türü için bir kutu; hangilerinin görüneceğine RefreshStorage karar verir
        foreach (ItemType type in System.Enum.GetValues(typeof(ItemType)))
        {
            Image box = UIFactory.CreatePanel("Slot_" + type, g, new Color(0f, 0f, 0f, 0.25f));
            PlaceTopLeft(box.rectTransform, Vector2.zero, new Vector2(SlotSize, SlotSize));

            Slot slot = new Slot { type = type, root = box.rectTransform };
            slot.icon = CreateIcon("Icon", box.transform, new Vector2(14f, -8f), 72f);
            slot.count = UIFactory.CreateText("Count", box.transform, "", 26f, TextAlignmentOptions.BottomRight);
            UIFactory.Stretch(slot.count.rectTransform);
            slot.count.margin = new Vector4(0f, 0f, 8f, 0f);
            slots.Add(slot);
        }
    }

    // ---------- Küçük yardımcılar ----------

    private static void SetIcon(Image image, ItemType type)
    {
        ItemData data = InventoryManager.Instance != null ? InventoryManager.Instance.GetData(type) : null;
        image.sprite = data != null ? data.icon : null;
        image.enabled = image.sprite != null;
    }

    // Çubuğun dolu kısmı: sağ kenarını 0..1 arasında kaydırarak doldururuz
    private static void SetFill(RectTransform fill, float amount)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
    }

    // Panelin tamamını kaplayan boş bir grup (kümes/ahır ya da ambar parçaları için)
    private GameObject Group(string name)
    {
        RectTransform rt = UIFactory.CreateRect(name, panel.transform);
        UIFactory.Stretch(rt);
        return rt.gameObject;
    }

    // Parçalar bağlı oldukları nesnenin sol üst köşesine göre yerleştirilir (y aşağı doğru eksi)
    private static void PlaceTopLeft(RectTransform rt, Vector2 position, Vector2 size)
    {
        UIFactory.Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
    }

    private static TextMeshProUGUI CreateLeftText(string name, Transform parent, float size, Vector2 position, Vector2 box)
    {
        TextMeshProUGUI text = UIFactory.CreateText(name, parent, "", size, TextAlignmentOptions.MidlineLeft);
        PlaceTopLeft(text.rectTransform, position, box);
        return text;
    }

    private static Image CreateIcon(string name, Transform parent, Vector2 position, float size)
    {
        Image image = UIFactory.CreatePanel(name, parent, Color.white);
        image.preserveAspect = true;
        image.raycastTarget = false;
        PlaceTopLeft(image.rectTransform, position, new Vector2(size, size));
        return image;
    }

    private static GameObject CreateBar(string name, Transform parent, Vector2 position, Vector2 size, Color color, out RectTransform fill)
    {
        Image background = UIFactory.CreatePanel(name, parent, new Color(0f, 0f, 0f, 0.45f));
        PlaceTopLeft(background.rectTransform, position, size);

        Image fillImage = UIFactory.CreatePanel("Fill", background.transform, color);
        fill = fillImage.rectTransform;
        UIFactory.Stretch(fill);
        return background.gameObject;
    }
}
