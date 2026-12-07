using UnityEngine;

public enum ProductionState { Idle, Working, Ready }

// Üretim binalarının taban sınıfı: girdi -> süre -> çıktı.
// Akış: boşta bina tıklanır = girdi alınır ve üretim başlar, süre dolunca Ready olur,
// hazır bina tıklanır = çıktı envantere eklenir. Depo doluysa çıktı binada bekler.
// Alt sınıflar sadece "ne girer, ne çıkar, ne kadar sürer" bilgisini verir.
public abstract class ProductionBuilding : MonoBehaviour, IInteractable
{
    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private ProductionState state = ProductionState.Idle;
    [SerializeField] private float remainingSeconds;

    [Header("Greybox renkleri")]
    [SerializeField] private Color idleColor    = new Color(0.65f, 0.65f, 0.65f);
    [SerializeField] private Color workingColor = new Color(0.40f, 0.60f, 0.90f);
    [SerializeField] private Color readyColor   = new Color(0.95f, 0.80f, 0.20f);

    private Renderer[] renderers;

    public ProductionState State => state;

    // ---- Alt sınıfların doldurduğu bilgiler (sayılar BalanceSettings'ten gelir) ----
    protected abstract string BuildingName { get; }
    protected abstract float Seconds { get; }
    protected abstract ItemType OutputItem { get; }
    protected abstract int OutputAmount { get; }
    protected abstract string InputText { get; }          // etiket için: "2 buğday"
    protected abstract bool TryTakeInput();               // girdiyi envanterden alır
    protected virtual SfxId ReadySound => SfxId.None;     // üretim bitince çalacak ses
    protected virtual int XpOnStart => 0;                 // üretim başlatınca verilen XP

    private void Awake()
    {
        // Küp birden fazla parçadan oluşabilir, hepsini boyarız
        renderers = GetComponentsInChildren<Renderer>();
    }

    private void Start() => UpdateVisual();

    private void Update()
    {
        if (state != ProductionState.Working) return;

        // Süre sadece oyun zamanıyla ilerler (pause ve hız ayarına uyar)
        remainingSeconds -= TimeManager.GameDeltaTime;
        if (remainingSeconds <= 0f) FinishProduction();
    }

    private void StartProduction()
    {
        if (!TryTakeInput()) return;

        remainingSeconds = Seconds;
        state = ProductionState.Working;
        UpdateVisual();

        if (ProgressionManager.Instance != null && XpOnStart > 0)
            ProgressionManager.Instance.AddXP(XpOnStart);
    }

    private void FinishProduction()
    {
        remainingSeconds = 0f;
        state = ProductionState.Ready;
        UpdateVisual();
        GameEvents.RaiseToast($"{BuildingName}: {GetItemName(OutputItem)} hazır!");
        // Kompostun sesi yok (SfxId.None). Sandbox'ta AudioManager olmayabilir.
        if (AudioManager.Instance != null && ReadySound != SfxId.None)
            AudioManager.Instance.Play(ReadySound);
    }

    // Çıktıyı envantere ekler. Depo doluysa InventoryManager toast gösterir, çıktı binada kalır.
    private void Collect()
    {
        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"[{BuildingName}] Sahnede InventoryManager yok.");
            return;
        }

        if (!InventoryManager.Instance.TryAdd(OutputItem, OutputAmount)) return;

        state = ProductionState.Idle;
        UpdateVisual();
    }

    // Girdi bir ürün türüyse (buğday, mısır) alt sınıflar bunu kullanır.
    // Yeterli yoksa hiçbir şey alınmaz, oyuncuya toast gösterilir.
    protected bool TryTakeItem(ItemType type, int amount)
    {
        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"[{BuildingName}] Sahnede InventoryManager yok.");
            return false;
        }

        if (!InventoryManager.Instance.TryRemove(type, amount))
        {
            GameEvents.RaiseToast($"{BuildingName}: {amount} {GetItemName(type)} gerekli.");
            return false;
        }
        return true;
    }

    // Oyunda görünen ürün adı (ItemData'dan). Envanter yoksa enum adı.
    protected string GetItemName(ItemType type)
    {
        if (InventoryManager.Instance != null)
        {
            ItemData data = InventoryManager.Instance.GetData(type);
            if (data != null) return data.displayName;
        }
        return type.ToString();
    }

    // ---------- IInteractable ----------

    public void OnPrimaryClick()
    {
        switch (state)
        {
            case ProductionState.Idle:  StartProduction(); break;
            case ProductionState.Ready: Collect(); break;
            // Working: bir şey olmaz, etiket kalan süreyi gösterir
        }
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }

    public string GetLabel()
    {
        switch (state)
        {
            case ProductionState.Idle:
                return $"{BuildingName} – {InputText} koymak için tıkla";
            case ProductionState.Working:
                return $"{BuildingName} çalışıyor – {Mathf.CeilToInt(remainingSeconds)} sn";
            default:
                return $"{GetItemName(OutputItem)} hazır – almak için tıkla";
        }
    }

    // Test için: Play modunda bileşenin ⋮ menüsünden tıklamayı dene
    [ContextMenu("Test/Tıkla")]
    private void TestClick() => OnPrimaryClick();

    // ---------- Görünüm ----------

    private void UpdateVisual()
    {
        if (renderers == null) return;

        Color color = state == ProductionState.Ready ? readyColor
                    : state == ProductionState.Working ? workingColor : idleColor;

        // .material her bina için kendi kopyasını oluşturur
        foreach (Renderer r in renderers) r.material.color = color;
    }
}
