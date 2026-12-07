using UnityEngine;

// Tüm haritayı kaplayan grid. Parseller ve binalar hücrelere oturur.
// Grid yerdeki XZ düzlemindedir. (0,0) hücresinin köşesi bu objenin konumudur.
// Hücre koordinatı: x = sütun (dünyada X yönü), y = satır (dünyada Z yönü).
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Header("Grid ayarları")]
    [Tooltip("Sütun sayısı (X yönü).")]
    [SerializeField] private int width = 20;

    [Tooltip("Satır sayısı (Z yönü).")]
    [SerializeField] private int height = 20;

    [Tooltip("Bir hücrenin dünya birimi cinsinden kenar uzunluğu.")]
    [SerializeField] private float cellSize = 1f;

    [Header("Gizmo")]
    [SerializeField] private Color gridColor = new Color(1f, 1f, 1f, 0.3f);
    [SerializeField] private Color occupiedColor = new Color(1f, 0f, 0f, 0.4f);

    // Her hücre dolu mu? occupied[x, y] == true ise o hücrede bir şey var.
    private bool[,] occupied;

    public int Width => width;
    public int Height => height;
    public float CellSize => cellSize;

    private void Awake()
    {
        // Singleton: sahnede ikinci bir GridManager varsa kendini siler
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        occupied = new bool[width, height];
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Hücrenin ortasının dünya konumu. Nesneyi hücreye oturtmak için kullanılır.
    public Vector3 CellToWorld(Vector2Int cell)
    {
        Vector3 origin = transform.position;
        float x = origin.x + (cell.x + 0.5f) * cellSize;
        float z = origin.z + (cell.y + 0.5f) * cellSize;
        return new Vector3(x, origin.y, z);
    }

    // Dünya konumunun düştüğü hücre. Grid dışında olabilir, IsInside ile kontrol edin.
    public Vector2Int WorldToCell(Vector3 worldPos)
    {
        Vector3 local = worldPos - transform.position;
        int x = Mathf.FloorToInt(local.x / cellSize);
        int y = Mathf.FloorToInt(local.z / cellSize);
        return new Vector2Int(x, y);
    }

    // Hücre grid'in içinde mi?
    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
    }

    // cell sol-alt köşe olmak üzere size kadar alanın hepsi grid içinde ve boş mu?
    public bool IsAreaFree(Vector2Int cell, Vector2Int size)
    {
        for (int x = cell.x; x < cell.x + size.x; x++)
        {
            for (int y = cell.y; y < cell.y + size.y; y++)
            {
                Vector2Int c = new Vector2Int(x, y);
                if (!IsInside(c) || occupied[x, y]) return false;
            }
        }
        return true;
    }

    // Alan boşsa doldurur ve true döner. Bir hücre bile doluysa hiçbir şeyi değiştirmez.
    // Örnek: 2x2 bina için TryOccupy(new Vector2Int(4, 6), new Vector2Int(2, 2))
    public bool TryOccupy(Vector2Int cell, Vector2Int size)
    {
        if (!IsAreaFree(cell, size))
        {
            Debug.LogWarning($"[GridManager] {cell} hücresinden başlayan {size} alan dolu ya da grid dışında.");
            return false;
        }

        for (int x = cell.x; x < cell.x + size.x; x++)
        {
            for (int y = cell.y; y < cell.y + size.y; y++)
            {
                occupied[x, y] = true;
            }
        }
        return true;
    }

    // Sahne görünümünde grid çizgilerini ve (oyun çalışırken) dolu hücreleri çizer.
    private void OnDrawGizmos()
    {
        Vector3 origin = transform.position;

        // Dikey çizgiler (Z yönünde)
        Gizmos.color = gridColor;
        for (int x = 0; x <= width; x++)
        {
            Vector3 start = origin + new Vector3(x * cellSize, 0f, 0f);
            Vector3 end = start + new Vector3(0f, 0f, height * cellSize);
            Gizmos.DrawLine(start, end);
        }

        // Yatay çizgiler (X yönünde)
        for (int y = 0; y <= height; y++)
        {
            Vector3 start = origin + new Vector3(0f, 0f, y * cellSize);
            Vector3 end = start + new Vector3(width * cellSize, 0f, 0f);
            Gizmos.DrawLine(start, end);
        }

        // Dolu hücreler sadece oyun çalışırken bilinir
        if (occupied == null) return;

        // Döngüde width/height yerine dizinin kendi boyutunu kullanıyoruz.
        // Oyun çalışırken Inspector'dan boyut değişirse dizinin dışına çıkmasın.
        Gizmos.color = occupiedColor;
        Vector3 cubeSize = new Vector3(cellSize, 0.05f, cellSize);
        for (int x = 0; x < occupied.GetLength(0); x++)
        {
            for (int y = 0; y < occupied.GetLength(1); y++)
            {
                if (occupied[x, y])
                {
                    Gizmos.DrawCube(CellToWorld(new Vector2Int(x, y)), cubeSize);
                }
            }
        }
    }
}
