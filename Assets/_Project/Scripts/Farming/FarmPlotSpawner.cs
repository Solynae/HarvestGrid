using System.Collections.Generic;
using UnityEngine;

// Parselleri oyun başında grid üzerinde kodla oluşturur.
// Parseller "alan"lar halinde tanımlanır: başlangıç tarlası açık, genişletme arazileri kilitli.
public class FarmPlotSpawner : MonoBehaviour
{
    public static FarmPlotSpawner Instance { get; private set; }

    // Dikdörtgen bir parsel alanı. start = sol-alt hücre, size = kaç sütun x kaç satır.
    [System.Serializable]
    public class PlotArea
    {
        public string name = "Alan";
        public Vector2Int start;
        public Vector2Int size = new Vector2Int(3, 3);
        public bool locked;
    }

    [SerializeField] private FarmPlot plotPrefab;

    [Tooltip("İlk alan başlangıç tarlası (açık), diğerleri kilitli genişletme arazileri.")]
    [SerializeField] private List<PlotArea> areas = new List<PlotArea>();

    // Her alanın parselleri ayrı listede: arazi genişletme (PR 4) bir alanı toptan açabilsin diye
    private readonly List<List<FarmPlot>> plotsByArea = new List<List<FarmPlot>>();

    // Tüm parseller tek listede: kayıt sistemi (PR 4) için
    private readonly List<FarmPlot> allPlots = new List<FarmPlot>();

    public IReadOnlyList<FarmPlot> AllPlots => allPlots;
    public int AreaCount => plotsByArea.Count;

    private void Awake()
    {
        // Singleton: sahnede ikinci bir spawner varsa kendini siler
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Start'ta oluşturuyoruz: GridManager'ın Awake'i bu noktada çalışmış olur
        if (GridManager.Instance == null || plotPrefab == null)
        {
            Debug.LogWarning("[FarmPlotSpawner] Sahnede GridManager yok ya da Plot Prefab boş, parsel oluşturulmadı.");
            return;
        }

        if (areas.Count == 0)
            Debug.LogWarning("[FarmPlotSpawner] Areas listesi boş, parsel oluşturulmadı.");

        foreach (PlotArea area in areas)
        {
            plotsByArea.Add(SpawnArea(area));
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Bir alandaki her hücreye bir parsel koyar
    private List<FarmPlot> SpawnArea(PlotArea area)
    {
        List<FarmPlot> plots = new List<FarmPlot>();

        for (int x = 0; x < area.size.x; x++)
        {
            for (int y = 0; y < area.size.y; y++)
            {
                Vector2Int cell = area.start + new Vector2Int(x, y);

                // Hücre dolu ya da grid dışındaysa uyar ve atla
                if (!GridManager.Instance.IsAreaFree(cell, Vector2Int.one))
                {
                    Debug.LogWarning($"[FarmPlotSpawner] {area.name}: {cell} hücresi dolu ya da grid dışında, atlandı.");
                    continue;
                }

                // Parseller bu objenin altında toplanır, Hierarchy dağınık olmaz
                FarmPlot plot = Instantiate(plotPrefab, transform);
                plot.name = $"Plot_{cell.x}_{cell.y}";
                plot.Init(cell, area.locked);

                plots.Add(plot);
                allPlots.Add(plot);
            }
        }
        return plots;
    }

    // Bir alanın parselleri. Arazi satın alınınca LandExpansionManager kullanacak (PR 4).
    public List<FarmPlot> GetAreaPlots(int areaIndex)
    {
        if (areaIndex < 0 || areaIndex >= plotsByArea.Count) return new List<FarmPlot>();
        return plotsByArea[areaIndex];
    }

    // Sahne görünümünde alanları çerçeve olarak çizer: açık alan yeşil, kilitli alan gri
    private void OnDrawGizmos()
    {
        GridManager grid = FindFirstObjectByType<GridManager>();
        if (grid == null) return;

        Vector3 origin = grid.transform.position;
        foreach (PlotArea area in areas)
        {
            Gizmos.color = area.locked ? Color.gray : Color.green;
            Vector3 center = origin + new Vector3(
                (area.start.x + area.size.x * 0.5f) * grid.CellSize,
                0.05f,
                (area.start.y + area.size.y * 0.5f) * grid.CellSize);
            Vector3 size = new Vector3(area.size.x * grid.CellSize, 0.1f, area.size.y * grid.CellSize);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
