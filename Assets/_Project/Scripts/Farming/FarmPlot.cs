using UnityEngine;

// Parselin durumları. Sıra: Locked -> Empty -> Plowed -> Growing -> Ready -> (hasat) -> Empty
public enum PlotState { Locked, Empty, Plowed, Growing, Ready }

// Tek bir tarla parseli. Grid'de bir hücreye oturur, fareyle tıklanabilir.
// Akış: boş parsele tık = sür, TryPlant = ek, büyür (CropGrowthFSM), hazır parsele tık = hasat.
// Araçlar (tohum, gübre) hotbar'dan seçilir; hotbar TryPlant ve TryFertilize'ı çağırır.
public class FarmPlot : MonoBehaviour, IInteractable
{
    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private PlotState state = PlotState.Empty;
    [SerializeField] private Vector2Int cell;

    [Header("Görünüm (her durum için toprak dokusu)")]
    [SerializeField] private Texture2D lockedTexture;
    [SerializeField] private Texture2D emptyTexture;
    [SerializeField] private Texture2D plowedTexture;
    [SerializeField] private Texture2D growingTexture;
    [SerializeField] private Texture2D readyTexture;

    [Tooltip("Fare üstündeyken açılan krem çerçeve (child obje).")]
    [SerializeField] private GameObject hoverFrame;

    private Renderer rend;
    private CropGrowthFSM growth;
    private bool isHovered;

    public PlotState State => state;
    public Vector2Int Cell => cell;
    public CropGrowthFSM Growth => growth;

    private void Awake()
    {
        rend = GetComponentInChildren<Renderer>();

        growth = GetComponent<CropGrowthFSM>();
        if (growth != null)
            growth.OnMatured += HandleCropMatured;
        else
            Debug.LogError($"[FarmPlot] {name}: CropGrowthFSM bileşeni yok. FarmPlot prefab'ına ekleyin.");
    }

    private void OnDestroy()
    {
        if (growth != null) growth.OnMatured -= HandleCropMatured;
    }

    private void Start()
    {
        UpdateVisual();
    }

    // Spawner parseli oluşturunca çağırır: hücreye yerleştirir ve grid'de yer ayırır.
    public void Init(Vector2Int gridCell, bool locked)
    {
        cell = gridCell;
        transform.position = GridManager.Instance.CellToWorld(cell);
        GridManager.Instance.TryOccupy(cell, Vector2Int.one);

        SetState(locked ? PlotState.Locked : PlotState.Empty);
    }

    // Durumu değiştirir ve görünümü günceller.
    // Diğer sistemler (CropGrowthFSM, arazi genişletme) durumu bu metodla değiştirir.
    public void SetState(PlotState newState)
    {
        state = newState;
        UpdateVisual();
    }

    // Arazi satın alınınca LandExpansionManager çağıracak (PR 4)
    public void Unlock()
    {
        if (state == PlotState.Locked) SetState(PlotState.Empty);
    }

    // ---------- Ekim, gübre, hasat ----------

    // Tohum aracıyla tıklanınca hotbar çağırır (ToolMode.Seed).
    // Sadece sürülmüş parsele ekilir. Tohum yoksa coin ile alınır (SeedInventory).
    public bool TryPlant(CropData crop)
    {
        if (crop == null || growth == null) return false;

        if (state != PlotState.Plowed)
        {
            GameEvents.RaiseToast(state == PlotState.Empty ? "Önce toprağı sür." : "Buraya ekilemez.");
            return false;
        }

        // Sandbox sahnesinde SeedInventory yoksa ücretsiz ek
        if (SeedInventory.Instance != null && !SeedInventory.Instance.TryUseSeed(crop))
            return false;

        growth.StartGrowing(crop);
        SetState(PlotState.Growing);
        AddXP(crop.xpOnPlant);
        PlaySound(SfxId.Dig);
        return true;
    }

    // Gübre aracıyla tıklanınca hotbar çağırır (ToolMode.Fertilizer).
    public bool TryFertilize()
    {
        if (state != PlotState.Growing)
        {
            GameEvents.RaiseToast("Gübre sadece büyüyen ekine verilir.");
            return false;
        }
        return FertilizerTool.TryApply(growth);
    }

    // Ekin olgunlaşınca CropGrowthFSM haber verir
    private void HandleCropMatured()
    {
        SetState(PlotState.Ready);
    }

    // Hazır ekini envantere ekler. Depo doluysa ekin parselde bekler.
    private void TryHarvest()
    {
        CropData crop = growth.Crop;

        // Depo doluysa InventoryManager kendisi toast gösterir, ekin parselde kalır
        if (InventoryManager.Instance != null && !InventoryManager.Instance.TryAdd(crop.itemType, BalanceSettings.Instance.harvestAmount))
            return;

        AddXP(crop.xpOnHarvest);
        growth.Clear();
        SetState(PlotState.Empty); // hasattan sonra yeniden sürmek gerekir
        PlaySound(SfxId.Harvest);
    }

    // Sandbox sahnesinde AudioManager olmayabilir
    private void PlaySound(SfxId id)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id);
    }

    private void AddXP(int amount)
    {
        if (ProgressionManager.Instance != null) ProgressionManager.Instance.AddXP(amount);
    }

    // Ekinin oyunda görünen adı (ItemData'dan). Envanter yoksa enum adı.
    private string GetCropName()
    {
        ItemType type = growth.Crop.itemType;
        if (InventoryManager.Instance != null)
        {
            ItemData data = InventoryManager.Instance.GetData(type);
            if (data != null) return data.displayName;
        }
        return type.ToString();
    }

    // ---------- Kayıt ----------

    // Parselin durumunu kayıt verisine çevirir
    public PlotSaveData GetSaveData()
    {
        PlotSaveData data = new PlotSaveData { cell = cell, state = state };

        if (growth != null && growth.Crop != null)
        {
            data.crop = growth.Crop.itemType;
            data.stage = growth.Stage;
            data.stageTimer = growth.StageTimer;
            data.fertilized = growth.IsFertilized;
        }
        return data;
    }

    // Kayıttan durumu geri yükler. Kilitli parsele dokunulmaz (arazi satın alma kaydı açar).
    public void LoadSaveData(PlotSaveData data)
    {
        if (state == PlotState.Locked || data.state == PlotState.Locked) return;

        growth.Clear(); // eski ekin modelini sil

        bool hasCrop = data.state == PlotState.Growing || data.state == PlotState.Ready;
        CropData crop = hasCrop && SeedInventory.Instance != null ? SeedInventory.Instance.FindCrop(data.crop) : null;

        if (crop == null)
        {
            // Ekin yok ya da ekin asset'i bulunamadı: sürülmüş ya da boş parsel
            SetState(data.state == PlotState.Plowed ? PlotState.Plowed : PlotState.Empty);
            return;
        }

        growth.Restore(crop, data.stage, data.stageTimer, data.fertilized);
        SetState(growth.Stage == CropStage.Mature ? PlotState.Ready : PlotState.Growing);
    }

    // ---------- IInteractable ----------

    // Araçsız tıklama (ToolMode.None): sür veya hasat et
    public void OnPrimaryClick()
    {
        switch (state)
        {
            case PlotState.Locked:
                // Satın alma kuralları (level, fiyat, sıra) LandExpansionManager'da
                if (LandExpansionManager.Instance != null)
                    LandExpansionManager.Instance.OnLockedPlotClicked(this);
                else
                    GameEvents.RaiseToast("Bu arazi kilitli.");
                break;

            case PlotState.Empty:
                // Boş parsele tıklanınca toprak sürülür
                SetState(PlotState.Plowed);
                PlaySound(SfxId.Dig);
                break;

            case PlotState.Plowed:
                GameEvents.RaiseToast("Ekmek için bir tohum seç.");
                break;

            case PlotState.Ready:
                TryHarvest();
                break;

            // Growing: bir şey olmaz, etiket kalan süreyi gösterir
        }
    }

    public void OnHoverEnter()
    {
        isHovered = true;
        UpdateVisual();
    }

    public void OnHoverExit()
    {
        isHovered = false;
        UpdateVisual();
    }

    public string GetLabel()
    {
        switch (state)
        {
            case PlotState.Locked:
                return LandExpansionManager.Instance != null
                    ? LandExpansionManager.Instance.GetLabel(this) : "Kilitli arazi";
            case PlotState.Empty:   return "Boş parsel – sürmek için tıkla";
            case PlotState.Plowed:  return "Sürülmüş toprak – tohum seçip tıkla";
            case PlotState.Growing:
                string fertilized = growth.IsFertilized ? " (gübreli)" : "";
                return $"{GetCropName()} büyüyor{fertilized} – {Mathf.CeilToInt(growth.GetRemainingSeconds())} sn";
            case PlotState.Ready:   return $"{GetCropName()} hasada hazır – tıkla";
            default:                return "";
        }
    }

    // Test için: InteractionManager (3. Kişi) gelene kadar tıklamayı Inspector'dan dene.
    // Play modunda bileşenin sağ üstündeki ⋮ menüsünden seçilir.
    [ContextMenu("Test/Tıkla")]
    private void TestClick() => OnPrimaryClick();

    // ---------- Görünüm ----------

    // Durumun dokusunu uygular. Fare üstündeyse çerçeveyi açar.
    private void UpdateVisual()
    {
        if (hoverFrame != null) hoverFrame.SetActive(isHovered);

        // .material her parsel için kendi kopyasını oluşturur, böylece parseller birbirini boyamaz
        if (rend != null) rend.material.mainTexture = GetStateTexture();
    }

    private Texture2D GetStateTexture()
    {
        switch (state)
        {
            case PlotState.Locked:  return lockedTexture;
            case PlotState.Plowed:  return plowedTexture;
            case PlotState.Growing: return growingTexture;
            case PlotState.Ready:   return readyTexture;
            default:                return emptyTexture;
        }
    }
}
