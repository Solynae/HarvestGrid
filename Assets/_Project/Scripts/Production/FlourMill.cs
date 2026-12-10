using UnityEngine;

// Un değirmeni (2. Kişi): 12 buğday -> 1 un, 5 dakika (sayılar BalanceSettings'te).
// Üretim akışı kümes ve ahırla aynı (1. Kişi'nin ProductionBuilding'i): tıkla = buğday koy, bitince tıkla = unu al.
// Köydeki Tohumcu'dan satın alınır (BalanceSettings.millLevel'de açılır). Alınana kadar çiftlikte görünmez.
// Çalışırken pervanesi döner ve üstünde kalan süreyi gösteren bir çubuk çıkar. Un köydeki fırına satılır.
// Kurulum: Mill modelini (Art/Models/Mill/Mill.fbx) sahneye koy, köküne bu bileşeni ekle. Collider gerekmez, kendisi ekler.
public class FlourMill : ProductionBuilding
{
    public static FlourMill Instance { get; private set; }

    // Değirmen satın alındı mı. Bilgi EconomyManager'da durur (kayıtla birlikte saklanır, yeni oyunda sıfırdır).
    public static bool Owned => EconomyManager.Instance != null && EconomyManager.Instance.MillOwned;

    [Header("Değirmen")]
    [Tooltip("Pervanenin dönme hızı (derece/sn)")]
    [SerializeField] float sailSpeed = 90f;
    [Tooltip("Pervane objesinin adı (Mill.fbx içinde)")]
    [SerializeField] string sailsName = "Sails";

    public override ItemType? InputItem => ItemType.Wheat;
    public override int InputAmount => BalanceSettings.Instance.millWheatInput;

    protected override int XpOnStart => BalanceSettings.Instance.millXP;
    protected override string BuildingName => "Değirmen";
    protected override float Seconds => BalanceSettings.Instance.millSeconds;
    protected override ItemType OutputItem => ItemType.Flour;
    protected override int OutputAmount => BalanceSettings.Instance.millFlourOutput;
    protected override string InputText => $"{InputAmount} {GetItemName(ItemType.Wheat)}";

    protected override bool TryTakeInput() => TryTakeItem(ItemType.Wheat, InputAmount);

    Transform sails;
    Vector3 sailAxis = Vector3.forward;
    float sailSpin;          // 0 duruyor, 1 tam hız (yavaşça hızlanıp yavaşlar)
    FloatingLabel progress;
    float topY = 3f;         // çubuğun duracağı yükseklik (modelin tepesi)

    void Awake()
    {
        Instance = this;
        FindSails();

        // Tıklanabilsin diye modelin boyunda bir kutu
        var bounds = WorldBounds();
        topY = bounds.max.y - transform.position.y + 0.3f;
        if (GetComponent<Collider>() == null)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = transform.InverseTransformPoint(bounds.center);
            Vector3 s = transform.lossyScale;
            box.size = new Vector3(bounds.size.x / s.x, bounds.size.y / s.y, bounds.size.z / s.z);
        }

        if (!Owned) gameObject.SetActive(false);   // alınana kadar çiftlikte yok
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        try { progress?.Destroy(); } catch (MissingReferenceException) { } // oyun kapanırken arayüz bizden önce silinebiliyor
    }

    void OnDisable()
    {
        try { progress?.SetVisible(false); } catch (MissingReferenceException) { progress = null; } // oyun kapanırken arayüz zaten silinmiş olabilir
    }

    // Tohumcu ve kayıt çağırır. Sahnede değirmen yoksa sadece bilgi saklanır.
    public static void SetOwned(bool owned)
    {
        if (EconomyManager.Instance != null) EconomyManager.Instance.MillOwned = owned;
        foreach (var mill in FindObjectsByType<FlourMill>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            mill.gameObject.SetActive(owned);
    }

    // ---------- Pervane ----------
    void FindSails()
    {
        sails = ClipPlayer.FindDeep(transform, sailsName);
        if (sails == null) return;
        // Dönme ekseni: pervanenin en ince olduğu yön (pervane düz bir plaka gibi)
        var mf = sails.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            Vector3 e = mf.sharedMesh.bounds.size;
            sailAxis = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;
        }
    }

    // Hazır un resmi binanın çocuğu olarak çıkıyor. Değirmen büyütüldüğü için (Scale 6 gibi) resim de onunla büyüyordu.
    // Bir kez küçültüyoruz ki kümes ve ahırdaki ikonlarla aynı boyda olsun (ProductionBuilding'e dokunmadan).
    void FixProductIcon()
    {
        var icon = transform.Find("ProductIcon");
        if (icon == null) return;
        float s = transform.lossyScale.x;
        if (s > 0.0001f) icon.localScale /= s;
        icon.name = "ProductIcon (ok)";   // bir daha düzeltilmesin
    }

    Bounds WorldBounds()
    {
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(transform.position, Vector3.one * 2f);
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    void LateUpdate()
    {
        bool working = State == ProductionState.Working;
        float dt = TimeManager.GameDeltaTime;

        // Pervane: çalışırken döner, durunca yavaşlayarak durur
        sailSpin = Mathf.MoveTowards(sailSpin, working ? 1f : 0f, dt * 0.8f);
        if (sails != null && sailSpin > 0f)
            sails.localRotation *= Quaternion.AngleAxis(sailSpeed * sailSpin * dt, sailAxis);

        FixProductIcon();

        // Kalan süre çubuğu
        if (working)
        {
            if (progress == null && UIRoot.Instance != null)
                progress = new FloatingLabel(UIRoot.Instance.WorldLayer, new Vector2(150f, 44f), 20f, true);
            if (progress != null)
            {
                int left = Mathf.CeilToInt(RemainingSeconds);
                progress.SetText($"Un {left / 60}:{left % 60:00}");
                progress.SetBar(TotalSeconds > 0f ? 1f - RemainingSeconds / TotalSeconds : 1f);
                progress.Follow(transform.position + Vector3.up * topY);
            }
        }
        else progress?.SetVisible(false);
    }
}
