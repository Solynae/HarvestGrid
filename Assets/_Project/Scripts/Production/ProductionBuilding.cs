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

    [Header("Hazır ürün resmi")]
    [SerializeField] private float iconHeight = 3.6f;  // binanın üstünde ne kadar yukarıda
    [SerializeField] private float iconSize = 1.1f;    // dünya birimi cinsinden genişlik

    private GameObject productIcon;

    public ProductionState State => state;

    // ---- Alt sınıfların doldurduğu bilgiler (sayılar BalanceSettings'ten gelir) ----
    protected abstract string BuildingName { get; }
    protected abstract float Seconds { get; }
    protected abstract ItemType OutputItem { get; }
    protected abstract int OutputAmount { get; }
    protected abstract string InputText { get; }          // etiket için: "2 buğday"
    protected abstract bool TryTakeInput();               // girdiyi envanterden alır
    protected virtual SfxId ReadySound => SfxId.None;     // üretim bitince çalacak ses
    protected virtual SfxId CollectSound => SfxId.Harvest; // ürün toplanınca çalacak ses (tarla hasadıyla aynı)
    protected virtual int XpOnStart => 0;                 // üretim başlatınca verilen XP

    // Girdi tek bir ürün türüyse (buğday, mısır) alt sınıf doldurur. Kompostta null kalır.
    public virtual ItemType? InputItem => null;
    public virtual int InputAmount => 0;

    // ---- Bina bilgi paneli için sadece okunur bilgiler (davranışı değiştirmez) ----
    public string DisplayName => BuildingName;
    public string InputDescription => InputText;
    public float RemainingSeconds => remainingSeconds;
    public float TotalSeconds => Seconds;
    public ItemType Output => OutputItem;
    public int OutputCount => OutputAmount;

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

        if (ProgressionManager.Instance != null && XpOnStart > 0)
            ProgressionManager.Instance.AddXP(XpOnStart);
    }

    private void FinishProduction()
    {
        remainingSeconds = 0f;
        state = ProductionState.Ready;
        ShowProductIcon();
        GameEvents.RaiseToast($"{BuildingName}: {GetItemName(OutputItem)} hazır!");
        PlaySound(ReadySound); // kompostun hazır sesi yok (SfxId.None)
    }

    // Sandbox'ta AudioManager olmayabilir. SfxId.None ise hiçbir şey çalmaz.
    private void PlaySound(SfxId id)
    {
        if (AudioManager.Instance != null && id != SfxId.None)
            AudioManager.Instance.Play(id);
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
        if (productIcon != null) Destroy(productIcon);
        PlaySound(CollectSound); // sadece ürün gerçekten envantere girince çalar
    }

    // Ürün hazır olunca resmini (ItemData.icon) binanın üstünde gösterir.
    // Resim binanın çocuğu olduğu için ona tıklamak da binaya tıklamak sayılır.
    private void ShowProductIcon()
    {
        if (InventoryManager.Instance == null) return;

        ItemData data = InventoryManager.Instance.GetData(OutputItem);
        if (data == null || data.icon == null) return;

        productIcon = new GameObject("ProductIcon");
        productIcon.transform.SetParent(transform);
        productIcon.transform.position = transform.position + Vector3.up * iconHeight;
        // Kamera dönmediği için resmi bir kez kameraya çevirmek yeterli
        if (Camera.main != null) productIcon.transform.rotation = Camera.main.transform.rotation;

        productIcon.AddComponent<SpriteRenderer>().sprite = data.icon;
        Vector2 spriteSize = data.icon.bounds.size;
        productIcon.transform.localScale = Vector3.one * (iconSize / spriteSize.x);

        BoxCollider box = productIcon.AddComponent<BoxCollider>();
        box.size = new Vector3(spriteSize.x, spriteSize.y, 0.1f);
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
}
