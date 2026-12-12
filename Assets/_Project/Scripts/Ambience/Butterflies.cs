using UnityEngine;

// Bir alanın içinde rastgele uçuşan kelebekler. Model gerekmez: her kelebek iki renkli düzlemden oluşur.
// Boş bir objeye ekle, objeyi çiçeklerin / tarlaların yakınına koy. Oyun duraklatılınca kelebekler de durur.
public class Butterflies : MonoBehaviour
{
    [SerializeField] int count = 5;
    [SerializeField] float radius = 4f;                 // objenin etrafında ne kadar uzağa gidebilsinler
    [SerializeField] Vector2 heightRange = new Vector2(0.4f, 1.6f);
    [SerializeField] float speed = 1.2f;
    [SerializeField] float wingSize = 0.18f;
    [SerializeField] float flapSpeed = 14f;
    [SerializeField] Color[] colors = { new Color(1f, 0.85f, 0.2f), new Color(1f, 0.55f, 0.75f), new Color(0.55f, 0.8f, 1f), new Color(1f, 1f, 1f), new Color(1f, 0.6f, 0.25f) };
    [Tooltip("Boş bırakılırsa URP Unlit ile otomatik oluşturulur")]
    [SerializeField] Material wingMaterial;

    class Fly
    {
        public Transform body, left, right;
        public Vector3 target;
        public float phase, retargetTime;
    }

    Fly[] flies;

    void Start()
    {
        Material mat = wingMaterial;
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetFloat("_Cull", 0f); // kanatlar iki yüzden de görünsün
        }

        flies = new Fly[count];
        for (int i = 0; i < count; i++)
        {
            var f = new Fly();
            f.body = new GameObject("Butterfly_" + i).transform;
            f.body.SetParent(transform, false);
            f.body.position = RandomPoint();
            Color c = colors.Length > 0 ? colors[Random.Range(0, colors.Length)] : Color.white;
            f.left = MakeWing(f.body, mat, c, -1f);
            f.right = MakeWing(f.body, mat, c, 1f);
            f.target = RandomPoint();
            f.phase = Random.value * 10f;
            flies[i] = f;
        }
    }

    Transform MakeWing(Transform body, Material mat, Color color, float side)
    {
        // Menteşe gövdede; kanat menteşenin yanına uzanır, menteşe döndükçe kanat çırpar
        var hinge = new GameObject(side < 0 ? "L" : "R").transform;
        hinge.SetParent(body, false);

        var wing = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(wing.GetComponent<Collider>());
        wing.transform.SetParent(hinge, false);
        wing.transform.localPosition = new Vector3(side * wingSize * 0.5f, 0f, 0f);
        wing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // yatay
        wing.transform.localScale = new Vector3(wingSize, wingSize * 0.8f, 1f);

        var r = wing.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        r.SetPropertyBlock(block);
        return hinge;
    }

    Vector3 RandomPoint()
    {
        Vector2 p = Random.insideUnitCircle * radius;
        return transform.position + new Vector3(p.x, Random.Range(heightRange.x, heightRange.y), p.y);
    }

    void Update()
    {
        if (flies == null) return;
        float dt = TimeManager.GameDeltaTime;
        if (dt <= 0f) return;

        foreach (var f in flies)
        {
            f.phase += dt;
            f.retargetTime -= dt;
            Vector3 to = f.target - f.body.position;
            if (to.magnitude < 0.2f || f.retargetTime <= 0f)
            {
                f.target = RandomPoint();
                f.retargetTime = Random.Range(2f, 5f);
            }

            // Hedefe doğru, hafif zikzak ve aşağı-yukarı salınarak uç
            Vector3 dir = to.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Vector3 wobble = side * Mathf.Sin(f.phase * 3f) * 0.6f + Vector3.up * Mathf.Sin(f.phase * 5f) * 0.4f;
            f.body.position += (dir + wobble) * speed * dt;
            if (dir.sqrMagnitude > 0.001f)
                f.body.rotation = Quaternion.Slerp(f.body.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z) + Vector3.forward * 0.001f), dt * 4f);

            float flap = Mathf.Sin(f.phase * flapSpeed) * 60f;
            f.left.localRotation = Quaternion.Euler(0f, 0f, -flap);
            f.right.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up, radius);
    }
}
