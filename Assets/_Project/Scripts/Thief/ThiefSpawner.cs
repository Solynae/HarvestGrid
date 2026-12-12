using System.Collections.Generic;
using UnityEngine;

// Hırsız sistemi (2. Kişi). Sahnede bir boş objeye eklenir.
// Öğrenme döneminden sonra (Customer.GraceDays) her gün şansa göre bir hırsız gelir; depoda ürün yoksa gelmez.
// Hırsız günün rastgele bir anında çiftliğin kenarından girer, depoya (silo/ambar) gider.
// Simit hırsızı fark edip peşine düşer. Köyden depo kilidi alınırsa hırsız daha seyrek gelir.
public class ThiefSpawner : MonoBehaviour
{
    public static ThiefSpawner Instance { get; private set; }

    [Header("Model")]
    [Tooltip("Animasyonlu: Art/Models/Thief/Animated/Thief_Sneak. Animasyonsuz: Art/Models/Thief/thief")]
    [SerializeField] GameObject thiefModel;
    [Tooltip("Boyu köylülere göre (1 = yaklaşık 1 birim). Model kendi ölçüsüne bakılmadan bu boya getirilir.")]
    [SerializeField] float modelScale = 1.3f;
    [Tooltip("Model yürüdüğü yöne bakmıyorsa bu açıyı değiştir (0, 90, 180...)")]
    [SerializeField] float modelYaw = 0f;
    [Tooltip("Mixamo'dan gelen FBX'te doku bazen kaybolur (hırsız renksiz görünür). Buraya Art/Models/Thief/texture_pbr_20250901 verilirse modele giydirilir.")]
    [SerializeField] Texture2D modelTexture;

    [Header("Animasyonlar (Mixamo, FBX'lerin içindeki 'mixamo.com' klipleri)")]
    [SerializeField] AnimationClip sneakClip;   // Thief_Sneak
    [SerializeField] AnimationClip runClip;     // Thief_Run
    [SerializeField] AnimationClip scaredClip;  // Thief_Scared
    [SerializeField] AnimationClip lookClip;    // Thief_LookAround

    [Header("Çuval (isteğe bağlı)")]
    [SerializeField] GameObject sackModel;
    [Tooltip("Çuvalın takılacağı kemik. Sırt için mixamorig:Spine2, el için mixamorig:RightHand")]
    [SerializeField] string sackBone = "mixamorig:Spine2";
    [Tooltip("Karakterin yönüne göre: x sağa, y yukarı, z ileri (eksi z = arkasına)")]
    [SerializeField] Vector3 sackOffset = new Vector3(0f, -0.15f, -0.22f);
    [SerializeField] Vector3 sackRotation = Vector3.zero;
    [SerializeField] float sackSize = 0.45f;     // çuvalın boyu (dünya birimi)

    [Header("Ne sıklıkla")]
    [Range(0f, 1f)] [SerializeField] float chancePerDay = 0.35f;
    [Range(0f, 1f)] [SerializeField] float chanceWithLock = 0.1f;   // depo kilidi alındıysa
    [SerializeField] int lockPrice = 150;

    [Header("Hareket")]
    public float sneakSpeed = 0.9f;
    public float runSpeed = 3.5f;
    public float stealTime = 3f;                      // depoyu karıştırma süresi (yakalamak için şans)
    public Vector2Int stealAmount = new Vector2Int(3, 6);

    [Header("Yol")]
    [Tooltip("Hırsızın çiftliğe girdiği noktalar (boşsa depodan dışarı doğru 10 birim uzaktan gelir). Bir noktanın içine boş objeler (çocuk) koyarsan hırsız sırayla onların üstünden yürür.")]
    [SerializeField] Transform[] entryPoints;
    [Tooltip("Hırsız deponun duvarından bu kadar uzakta durur")]
    [SerializeField] float stopBeforeStorage = 1.4f;

    [Header("Ödül")]
    [SerializeField] int catchCoins = 25;
    [SerializeField] int catchReputation = 3;

    [Header("Ses (isteğe bağlı)")]
    [SerializeField] AudioClip barkClip;              // Simit havlaması

    public bool HasLock { get; private set; }
    public int LockPrice => lockPrice;
    public float ModelHeight => 1.06f * modelScale;   // modelin boyu (başının üstündeki ünlem için)

    Thief current;
    int scheduledDay = -1;
    float scheduledAt = -1f;   // günün hangi anında gelecek (0-1)
    AudioSource audioSource;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        if (barkClip != null) barkClip.LoadAudioData();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        var time = TimeManager.Instance;
        if (time == null || current != null) return;

        // Her yeni günde bugün hırsız gelecek mi, gelecekse ne zaman, karar ver
        if (scheduledDay != time.CurrentDay)
        {
            scheduledDay = time.CurrentDay;
            scheduledAt = -1f;
            float chance = HasLock ? chanceWithLock : chancePerDay;
            if (!Customer.InGracePeriod && Random.value < chance) scheduledAt = Random.Range(0.25f, 0.75f);
        }

        if (scheduledAt < 0f || time.DayProgress < scheduledAt) return;
        if (MenuPanel.IsOpen || VillagePanel.IsOpen || ZesnaGuide.IsShowing) return; // oyuncu çiftlikteyken gelsin
        scheduledAt = -1f;
        Spawn();
    }

    // Debug panelinden de çağrılır
    public void Spawn()
    {
        if (current != null) return;
        if (thiefModel == null) { Debug.LogWarning("[Hırsız] Model atanmamış."); return; }
        if (!HasLoot()) return;   // depo boşsa çalacak bir şey yok
        if (!FindStorage(out StorageUpgrade store)) return;
        Vector3 storage = store.transform.position;

        // Giriş ve (varsa) çocuk objelerden yol
        Transform entry = PickEntryPoint();
        Vector3 exit = entry != null ? entry.position : DefaultEntry(storage);
        var path = new List<Vector3>();
        if (entry != null) foreach (Transform w in entry) path.Add(w.position);
        // Deponun duvarının önünde dur (ortasına doğru yürüyüp binaya girmesin)
        Vector3 stop = StopNear(store, path.Count > 0 ? path[path.Count - 1] : exit);
        // Deponun merkezi yerden yüksekte olabilir; hırsız havada yürümesin, hepsi zemine
        exit.y = GroundY(exit);
        stop.y = GroundY(stop);
        for (int i = 0; i < path.Count; i++) { var p = path[i]; p.y = GroundY(p); path[i] = p; }

        // Kök (tıklama + davranış) > Visual (sallanma) > model (yön ve boy)
        var root = new GameObject("Thief");
        var col = root.AddComponent<CapsuleCollider>();
        col.height = ModelHeight;
        col.radius = 0.3f * modelScale;
        col.center = Vector3.up * ModelHeight * 0.5f;
        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);   // kök şimdilik (0,0,0)'da; boy ve ayak hizası burada ölçülür
        var model = Instantiate(thiefModel, visual);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);
        FitHeight(model, ModelHeight);
        ApplyTexture(model);
        foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
        AttachSack(model);

        // Mixamo klipleri atanmışsa gerçek animasyon, yoksa kodla sallanma
        ClipPlayer animation = null;
        if (sneakClip != null || runClip != null)
        {
            animation = model.AddComponent<ClipPlayer>();
            // Sıra Thief'teki sabitlerle aynı: 0 sinsi, 1 koşu, 2 korkma (bir kez), 3 etrafa bakınma
            animation.Init(model, new[] { sneakClip, runClip, scaredClip, lookClip }, new[] { true, true, false, true });
        }

        current = root.AddComponent<Thief>();
        current.Init(this, visual, stop, exit, path.ToArray(), animation);

        GameEvents.RaiseToast("Simit havlıyor! Bir hırsız depoya yaklaşıyor!");
        if (barkClip != null) audioSource.PlayOneShot(barkClip, GameSettings.Current.sfxVolume);
        var dog = FindAnyObjectByType<FarmDog>();
        if (dog != null) dog.Chase(root.transform);

        ZesnaGuide.Instance?.OnThiefAppeared(); // ilk hırsızda Zesna ne yapılacağını anlatır
    }

    // Modeli kendi ölçüsünden bağımsız olarak istenen boya getirir (FBX ve OBJ farklı ölçüde gelebilir).
    // İskeletli (Mixamo) modellerde Unity'nin hazır sınır kutusu yanlış olabildiği için
    // boy, modelin o anki şeklinin köşe noktalarından ölçülür.
    static void FitHeight(GameObject model, float height)
    {
        model.transform.localScale = Vector3.one;
        if (!ClipPlayer.MeasureHeight(model, out float min, out float max)) return;

        float h = max - min;
        if (h <= 0.0001f || h >= float.MaxValue) return;
        float scale = height / h;
        model.transform.localScale = Vector3.one * scale;

        // Ayaklar yere bassın: modelin en alt noktası kökün hizasına (zemine) gelsin.
        // (Mixamo modellerinin merkezi kalçada olabiliyor, o zaman model havada yürür.)
        // Bu ölçüm sırasında model kökün tam üstünde (0,0,0) olduğu için en alt nokta ölçekle birlikte büyür.
        Vector3 p = model.transform.localPosition;
        p.y -= (min - model.transform.position.y) * scale;
        model.transform.localPosition = p;
    }

    // Renksiz gelen modele dokusunu giydirir (URP'de doku _BaseMap'te, eski shader'larda _MainTex'te)
    void ApplyTexture(GameObject model)
    {
        if (modelTexture == null) return;
        foreach (var r in model.GetComponentsInChildren<Renderer>())
            foreach (var m in r.materials)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", modelTexture);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", modelTexture);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            }
    }

    // Çuvalı karakterin kemiğine takar, böylece animasyonda sırtıyla birlikte sallanır.
    // Kemik yoksa (animasyonsuz model) modelin kendisine takılır. Konum ve açı karakterin yönüne göredir
    // (kemiklerin kendi ekseni ve ölçeği modelden modele değiştiği için).
    void AttachSack(GameObject model)
    {
        if (sackModel == null) return;
        Transform body = model.transform;
        Transform bone = FindDeep(body, sackBone);
        Transform anchor = bone != null ? bone : body;

        var sack = Instantiate(sackModel);
        foreach (var c in sack.GetComponentsInChildren<Collider>()) Destroy(c);

        // Boyu: en uzun kenarı sackSize olsun
        var rs = sack.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds sb = rs[0].bounds;
            foreach (var r in rs) sb.Encapsulate(r.bounds);
            float biggest = Mathf.Max(sb.size.x, sb.size.y, sb.size.z);
            if (biggest > 0.0001f) sack.transform.localScale = Vector3.one * (sackSize / biggest);
        }

        // Yeri: kemiğin (sırtın) biraz arkası; offset karakterin sağ/yukarı/ileri yönünde
        Vector3 basePos = bone != null ? anchor.position : body.position + Vector3.up * ModelHeight * 0.55f;
        sack.transform.position = basePos + body.TransformDirection(sackOffset);
        sack.transform.rotation = body.rotation * Quaternion.Euler(sackRotation);
        sack.transform.SetParent(anchor, true);   // dünyadaki yeri ve boyu korunarak kemiğe bağlanır
    }

    static Transform FindDeep(Transform parent, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    bool HasLoot()
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return false;
        foreach (ItemType t in System.Enum.GetValues(typeof(ItemType))) if (inv.GetCount(t) > 0) return true;
        return false;
    }

    bool FindStorage(out StorageUpgrade store)
    {
        var stores = FindObjectsByType<StorageUpgrade>(FindObjectsSortMode.None);
        store = stores.Length > 0 ? stores[Random.Range(0, stores.Length)] : null;
        return store != null;
    }

    // Deponun kapladığı alanın, geldiği yöne bakan kenarı + biraz pay
    Vector3 StopNear(StorageUpgrade store, Vector3 from)
    {
        Bounds b = new Bounds(store.transform.position, Vector3.zero);
        bool any = false;
        foreach (var c in store.GetComponentsInChildren<Collider>())
            if (!c.isTrigger) { if (any) b.Encapsulate(c.bounds); else { b = c.bounds; any = true; } }
        if (!any)
            foreach (var r in store.GetComponentsInChildren<Renderer>())
            { if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; } }
        Vector3 flatFrom = new Vector3(from.x, b.center.y, from.z);
        Vector3 edge = b.ClosestPoint(flatFrom);
        Vector3 dir = flatFrom - edge; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) { dir = from - store.transform.position; dir.y = 0f; edge = store.transform.position; }
        return edge + dir.normalized * stopBeforeStorage;
    }

    // Noktanın altındaki zeminin yüksekliği: yukarıdan aşağı ışın atılır, en alttaki yüzey zemin sayılır
    static float GroundY(Vector3 p)
    {
        var hits = Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 100f, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0) return p.y;
        float y = float.MaxValue;
        foreach (var h in hits) y = Mathf.Min(y, h.point.y);
        return y;
    }

    Transform PickEntryPoint()
    {
        if (entryPoints == null || entryPoints.Length == 0) return null;
        return entryPoints[Random.Range(0, entryPoints.Length)];
    }

    Vector3 DefaultEntry(Vector3 storage)
    {
        // Giriş noktası yoksa: depodan çiftliğin dışına doğru 10 birim
        Vector3 center = new Vector3(12f, 0f, 12f);
        Vector3 dir = storage - center; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        Vector3 p = storage + dir.normalized * 10f;
        p.y = storage.y;
        return p;
    }

    // Thief çağırır
    public void Reward(bool hadLoot)
    {
        EconomyManager.Instance?.AddCoins(catchCoins);
        DaySummary.AddCoins(catchCoins);
        ReputationManager.Instance?.Add(catchReputation);
        GameEvents.RaiseToast(hadLoot
            ? $"Hırsızı yakaladın! Çaldıklarını geri bıraktı. +{catchCoins} coin, +{catchReputation} itibar"
            : $"Hırsızı yakaladın, eli boş kaçtı! +{catchCoins} coin, +{catchReputation} itibar");
        if (barkClip != null) audioSource.PlayOneShot(barkClip, GameSettings.Current.sfxVolume);
    }

    public void OnThiefGone(Thief thief, bool caught)
    {
        if (current == thief) current = null;
        var dog = FindAnyObjectByType<FarmDog>();
        if (dog != null) dog.StopChase();
    }

    // ---- Köyde satılan depo kilidi ----
    // Oyuncu hırsızla uğraşmak isterse kilidi söküp çıkarabilir (para geri verilmez)
    public void RemoveLock()
    {
        if (!HasLock) return;
        HasLock = false;
        GameEvents.RaiseToast("Depo kilidini söktün. Hırsızlar yine sık sık gelebilir!");
    }

    public bool TryBuyLock()
    {
        if (HasLock) return false;
        if (EconomyManager.Instance != null && !EconomyManager.Instance.TrySpend(lockPrice))
        {
            GameEvents.RaiseToast("Yeterli coin yok.");
            return false;
        }
        HasLock = true;
        GameEvents.RaiseToast("Depoya kilit taktın! Hırsızlar artık daha seyrek gelir.");
        return true;
    }

    public void LoadLock(bool hasLock) => HasLock = hasLock;
}
