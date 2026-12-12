using UnityEngine;

// Unity'nin silindir ve küplerinden kendi kendine kurulan ahşap çit.
// Points: çitin geçtiği noktalar (objeye göre). İki nokta düz bir çit, daha fazlası köşeli çit yapar.
// Bileşenin ⋮ menüsünden "Çiti Oluştur" ile yeniden kurulur; oyunda boşsa kendiliğinden kurulur.
// Direkler biraz farklı boyda ve hafif eğik durur, elle yapılmış gibi görünür.
public class FenceBuilder : MonoBehaviour
{
    [SerializeField] Vector3[] points = { new Vector3(0, 0, 0), new Vector3(6, 0, 0) };
    [SerializeField] float postSpacing = 1.3f;
    [SerializeField] float postHeight = 0.9f;
    [SerializeField] float postRadius = 0.09f;
    [SerializeField] float[] railHeights = { 0.35f, 0.68f };
    [SerializeField] Vector2 railSize = new Vector2(0.07f, 0.12f);   // kalınlık, yükseklik
    [Range(0f, 15f)] [SerializeField] float wobbleAngle = 4f;          // direklerin rastgele eğikliği
    [Range(0f, 0.3f)] [SerializeField] float heightVariation = 0.08f;  // direk boyu farkı
    [SerializeField] int seed = 7;
    [SerializeField] Material postMaterial;
    [SerializeField] Material railMaterial;

    void Awake()
    {
        if (transform.childCount == 0) Build();
    }

    [ContextMenu("Çiti Oluştur")]
    void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--) Remove(transform.GetChild(i).gameObject);
        if (points == null || points.Length < 2) return;

        var rng = new System.Random(seed);
        for (int s = 0; s < points.Length - 1; s++)
        {
            Vector3 a = points[s], b = points[s + 1];
            float length = Vector3.Distance(a, b);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / postSpacing));

            for (int p = 0; p <= posts; p++)
            {
                // Köşedeki direk iki kez kurulmasın
                if (s > 0 && p == 0) continue;
                Vector3 pos = Vector3.Lerp(a, b, p / (float)posts);
                MakePost(pos, rng, s, p);
            }

            // Raylar segment boyunca tek parça; hafif aşağı-yukarı farkla
            Vector3 dir = (b - a).normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            for (int r = 0; r < railHeights.Length; r++)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = $"Rail_{s}_{r}";
                Remove(rail.GetComponent<Collider>());
                rail.transform.SetParent(transform, false);
                float jitter = Range(rng, -0.02f, 0.02f);
                rail.transform.localPosition = (a + b) * 0.5f + Vector3.up * (railHeights[r] + jitter);
                rail.transform.localRotation = rot * Quaternion.Euler(Range(rng, -1.5f, 1.5f), 0f, Range(rng, -2f, 2f));
                rail.transform.localScale = new Vector3(railSize.x, railSize.y, length + postRadius * 2f);
                SetMaterial(rail, railMaterial);
            }
        }
    }

    void MakePost(Vector3 pos, System.Random rng, int s, int p)
    {
        float h = postHeight * (1f + Range(rng, -heightVariation, heightVariation));
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = $"Post_{s}_{p}";
        Remove(post.GetComponent<Collider>());
        post.transform.SetParent(transform, false);
        // Unity silindiri 2 birim boyunda ve merkezden; tabanı yere otursun
        post.transform.localPosition = pos + Vector3.up * (h * 0.5f);
        post.transform.localRotation = Quaternion.Euler(Range(rng, -wobbleAngle, wobbleAngle), Range(rng, 0f, 360f), Range(rng, -wobbleAngle, wobbleAngle));
        post.transform.localScale = new Vector3(postRadius * 2f, h * 0.5f, postRadius * 2f);
        SetMaterial(post, postMaterial);

        // Yuvarlak tepe
        var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.name = "Cap";
        Remove(cap.GetComponent<Collider>());
        cap.transform.SetParent(post.transform, false);
        cap.transform.localPosition = new Vector3(0f, 1f, 0f);
        cap.transform.localScale = new Vector3(1f, postRadius * 4f / h, 1f);
        SetMaterial(cap, postMaterial);
    }

    static void SetMaterial(GameObject go, Material m)
    {
        if (m != null) go.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    static void Remove(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    // Seçiliyken çitin yolunu Scene'de göster
    void OnDrawGizmosSelected()
    {
        if (points == null) return;
        Gizmos.color = new Color(0.9f, 0.6f, 0.2f);
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 w = transform.TransformPoint(points[i]);
            Gizmos.DrawSphere(w + Vector3.up * 0.05f, 0.12f);
            if (i > 0) Gizmos.DrawLine(transform.TransformPoint(points[i - 1]) + Vector3.up * 0.05f, w + Vector3.up * 0.05f);
        }
    }
}
