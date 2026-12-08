using UnityEngine;

// Tren rayını basit şekillerle oluşturur: ahşap traversler + iki metal ray.
// Kullanım: boş bir objeye ekle, malzemeleri ver, bileşene sağ tık → "Rayları Oluştur".
// Ray, objenin X ekseni boyunca uzanır (tren de X yönünde gidip geliyor).
public class RailTrack : MonoBehaviour
{
    [Header("Boyutlar")]
    [SerializeField] float length = 24f;            // rayın toplam uzunluğu
    [SerializeField] float sleeperSpacing = 0.6f;   // traversler arası mesafe
    [SerializeField] Vector3 sleeperSize = new Vector3(0.25f, 0.08f, 1.3f); // tek travers (en, kalınlık, boy)
    [SerializeField] float railGap = 0.8f;          // iki ray arası mesafe
    [SerializeField] Vector2 railSize = new Vector2(0.08f, 0.1f);           // ray kesiti (genişlik, yükseklik)

    [Header("Malzemeler")]
    [SerializeField] Material sleeperMaterial;      // ahşap
    [SerializeField] Material railMaterial;         // metal

    // Ray elle oluşturulmamışsa (prefab'a kaydedilmemişse) oyun başında kendisi kurar.
    void Awake()
    {
        if (transform.childCount == 0) Build();
    }

    [ContextMenu("Rayları Oluştur")]
    void Build()
    {
        // Eski parçaları sil (düzenleme modunda da çalışır)
        for (int i = transform.childCount - 1; i >= 0; i--)
            Remove(transform.GetChild(i).gameObject);

        // Traversler
        int count = Mathf.Max(1, Mathf.FloorToInt(length / sleeperSpacing) + 1);
        float start = -length / 2f;
        for (int i = 0; i < count; i++)
        {
            var s = MakeCube("Sleeper_" + i, sleeperMaterial);
            s.localPosition = new Vector3(start + i * sleeperSpacing, sleeperSize.y / 2f, 0f);
            s.localScale = sleeperSize;
        }

        // İki ray, traverslerin üstünde
        float railY = sleeperSize.y + railSize.y / 2f;
        for (int side = -1; side <= 1; side += 2)
        {
            var r = MakeCube(side < 0 ? "Rail_L" : "Rail_R", railMaterial);
            r.localPosition = new Vector3(0f, railY, side * railGap / 2f);
            r.localScale = new Vector3(length, railSize.y, railSize.x);
        }
    }

    // Düzenleme modunda hemen, oyun sırasında güvenli şekilde sil
    static void Remove(Object o)
    {
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    Transform MakeCube(string name, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Remove(go.GetComponent<Collider>()); // ray tıklamaları engellemesin
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.transform.SetParent(transform, false);
        return go.transform;
    }
}
