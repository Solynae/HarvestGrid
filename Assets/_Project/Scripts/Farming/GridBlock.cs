using UnityEngine;

// Sahneye elle konan sabit nesneleri (binalar, satış tezgâhı, istasyonlar) grid'e oturtur.
// Oyun başında hücrelere yerleşir ve o hücreleri dolu işaretler, böylece üstüne parsel konamaz.
// Binalar taşınamaz (kapsam dışı), bu yüzden yer sadece bir kez, Start'ta ayrılır.
public class GridBlock : MonoBehaviour
{
    [Tooltip("Kapladığı alanın sol-alt hücresi.")]
    [SerializeField] private Vector2Int cell;

    [Tooltip("Kaç sütun x kaç satır kaplar. Örnek: kümes 2x2.")]
    [SerializeField] private Vector2Int size = Vector2Int.one;

    public Vector2Int Cell => cell;
    public Vector2Int Size => size;

    private void Start()
    {
        // Start'ta çalışır: GridManager'ın Awake'i bu noktada bitmiş olur
        GridManager grid = GridManager.Instance;
        if (grid == null)
        {
            Debug.LogWarning($"[GridBlock] {name}: sahnede GridManager yok.");
            return;
        }

        transform.position = GetAreaCenter(grid);

        // Alan doluysa GridManager uyarı yazar, Console'dan hangi nesnenin çakıştığı görülür
        if (!grid.TryOccupy(cell, size))
            Debug.LogWarning($"[GridBlock] {name}: yer ayrılamadı, başka bir nesneyle çakışıyor.");
    }

    // Kaplanan alanın ortası. Tek hücrenin ortasından başlayıp alanın yarısı kadar kayar.
    private Vector3 GetAreaCenter(GridManager grid)
    {
        Vector3 firstCellCenter = grid.CellToWorld(cell);
        float shiftX = (size.x - 1) * 0.5f * grid.CellSize;
        float shiftZ = (size.y - 1) * 0.5f * grid.CellSize;
        return firstCellCenter + new Vector3(shiftX, 0f, shiftZ);
    }

    // Düzenleme modunda nesneyi hücresine oturtmak için: bileşenin ⋮ menüsünden seçilir.
    [ContextMenu("Hücreye oturt")]
    private void SnapInEditor()
    {
        GridManager grid = FindFirstObjectByType<GridManager>();
        if (grid != null) transform.position = GetAreaCenter(grid);
    }

    // Sahne görünümünde kapladığı hücreleri mavi çerçeveyle çizer
    private void OnDrawGizmos()
    {
        GridManager grid = FindFirstObjectByType<GridManager>();
        if (grid == null) return;

        Vector3 center = GetAreaCenter(grid);
        Vector3 boxSize = new Vector3(size.x * grid.CellSize, 0.1f, size.y * grid.CellSize);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(center, boxSize);
    }
}
