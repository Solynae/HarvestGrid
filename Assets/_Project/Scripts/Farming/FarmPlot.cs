using UnityEngine;

// Parselin durumları. Sıra: Locked -> Empty -> Plowed -> Growing -> Ready -> (hasat) -> Empty
public enum PlotState { Locked, Empty, Plowed, Growing, Ready }

// Tek bir tarla parseli. Grid'de bir hücreye oturur, fareyle tıklanabilir.
// Bu PR'da sadece durum ve sürme var. Ekim, büyüme ve hasat PR 2'de CropGrowthFSM ile gelecek.
public class FarmPlot : MonoBehaviour, IInteractable
{
    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private PlotState state = PlotState.Empty;
    [SerializeField] private Vector2Int cell;

    [Header("Greybox renkleri (her durum için)")]
    [SerializeField] private Color lockedColor  = new Color(0.35f, 0.35f, 0.35f);
    [SerializeField] private Color emptyColor   = new Color(0.45f, 0.75f, 0.35f);
    [SerializeField] private Color plowedColor  = new Color(0.45f, 0.30f, 0.15f);
    [SerializeField] private Color growingColor = new Color(0.30f, 0.55f, 0.20f);
    [SerializeField] private Color readyColor   = new Color(0.95f, 0.80f, 0.20f);

    [Tooltip("Fare üstüne gelince renk ne kadar açılsın (0 = hiç, 1 = beyaz).")]
    [Range(0f, 1f)] [SerializeField] private float hoverLighten = 0.3f;

    private Renderer rend;
    private bool isHovered;

    public PlotState State => state;
    public Vector2Int Cell => cell;

    private void Awake()
    {
        rend = GetComponentInChildren<Renderer>();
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

    // ---------- IInteractable ----------

    public void OnPrimaryClick()
    {
        switch (state)
        {
            case PlotState.Locked:
                GameEvents.RaiseToast("Bu arazi kilitli.");
                break;

            case PlotState.Empty:
                // Boş parsele tıklanınca toprak sürülür
                SetState(PlotState.Plowed);
                break;

            // Plowed (ekim), Growing, Ready (hasat) PR 2'de CropGrowthFSM ile eklenecek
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
            case PlotState.Locked:  return "Kilitli arazi";
            case PlotState.Empty:   return "Boş parsel – sürmek için tıkla";
            case PlotState.Plowed:  return "Sürülmüş toprak";
            case PlotState.Growing: return "Büyüyor";
            case PlotState.Ready:   return "Hasada hazır";
            default:                return "";
        }
    }

    // Test için: InteractionManager (3. Kişi) gelene kadar tıklamayı Inspector'dan dene.
    // Play modunda bileşenin sağ üstündeki ⋮ menüsünden seçilir.
    [ContextMenu("Test/Tıkla")]
    private void TestClick() => OnPrimaryClick();

    // ---------- Görünüm ----------

    // Durumun rengini uygular. Fare üstündeyse rengi biraz açar.
    private void UpdateVisual()
    {
        if (rend == null) return;

        Color color = GetStateColor();
        if (isHovered) color = Color.Lerp(color, Color.white, hoverLighten);

        // .material her parsel için kendi kopyasını oluşturur, böylece parseller birbirini boyamaz
        rend.material.color = color;
    }

    private Color GetStateColor()
    {
        switch (state)
        {
            case PlotState.Locked:  return lockedColor;
            case PlotState.Plowed:  return plowedColor;
            case PlotState.Growing: return growingColor;
            case PlotState.Ready:   return readyColor;
            default:                return emptyColor;
        }
    }
}
