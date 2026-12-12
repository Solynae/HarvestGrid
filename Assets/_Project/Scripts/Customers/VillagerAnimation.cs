using UnityEngine;

// Köylülere Mixamo animasyonu verir (2. Kişi). Köylü prefab'ının köküne (Customer'ın yanına) eklenir.
// Açılışta eski (kıpırdamayan) modelin yerine iskeletli modeli koyar: aynı yer, aynı boy, ayaklar aynı hizada.
// Yürürken Walk, beklerken Idle, ürününü alınca sevinçle Happy, kızınca önce Angry sonra Walk oynar.
// İskeletli model ya da klip atanmazsa hiçbir şey değişmez, eski kodla sallanma (CustomerWalkBob) devam eder.
public class VillagerAnimation : MonoBehaviour
{
    [Header("Model")]
    [Tooltip("Animated klasöründeki iskeletli model (Villager1_Idle, Villager2_Rigged, Villager3_Rigged)")]
    [SerializeField] GameObject riggedModel;
    [Tooltip("Model renksiz görünürse köylünün kendi dokusu (Villagers/VillagerX/texture_pbr_20250901)")]
    [SerializeField] Texture2D texture;
    [Tooltip("Ters yöne bakıyorsa 180 yap")]
    [SerializeField] float yaw = 0f;
    [Tooltip("Köylünün boyu (metre). Hırsızla aynı ölçekte olsun diye 1.7-1.8")]
    [SerializeField] float height = 1.75f;
    [Tooltip("Animasyonlu köylünün yürüme hızı (m/sn). Bacaklar kaymasın diye yürüme animasyonuna uygun")]
    [SerializeField] float walkSpeed = 1.2f;
    [Tooltip("Yürüme animasyonunun hızı (1 = normal). Ayaklar kayıyorsa biraz oynat")]
    [SerializeField] float walkAnimSpeed = 1f;

    [Header("Klipler (Villager1_* FBX'lerinin içindeki 'mixamo.com')")]
    [SerializeField] AnimationClip idleClip;
    [SerializeField] AnimationClip walkClip;
    [SerializeField] AnimationClip happyClip;
    [SerializeField] AnimationClip angryClip;

    const int Idle = 0, Walk = 1, Happy = 2, Angry = 3;

    ClipPlayer player;
    Vector3 lastPos;
    bool happy;
    float angryTimer;

    public bool IsAnimated => player != null;
    public float WalkSpeed => walkSpeed;

    void Start()
    {
        if (riggedModel == null || (idleClip == null && walkClip == null)) return;
        var bob = GetComponent<CustomerWalkBob>();
        Transform old = bob != null ? bob.Visual : null;
        if (old == null) return;

        // Eski modelin boyu ve ayak hizası
        if (!ClipPlayer.MeasureHeight(old.gameObject, out float oldMin, out float oldMax)) return;

        // Yeni model eski modelle aynı yere
        var model = Instantiate(riggedModel, old.parent);
        model.transform.localPosition = old.localPosition;
        model.transform.localRotation = old.localRotation * Quaternion.Euler(0f, yaw, 0f);
        foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
        ClipPlayer.ApplyTexture(model, texture);

        // İstenen boya getir, ayakları eski modelin ayak hizasına koy
        if (ClipPlayer.MeasureHeight(model, out float min, out float max))
        {
            float scale = height / (max - min);
            model.transform.localScale *= scale;
            ClipPlayer.MeasureHeight(model, out min, out max);
            model.transform.position += Vector3.up * (oldMin - min);
        }

        // Eski model gizlenir, kodla sallanma kapanır
        old.gameObject.SetActive(false);
        if (bob != null) bob.enabled = false;

        player = model.AddComponent<ClipPlayer>();
        player.Init(model, new[] { idleClip, walkClip, happyClip, angryClip }, new[] { true, true, true, false });
        player.SetSpeed(Walk, walkAnimSpeed);
        player.SetSpeed(Happy, walkAnimSpeed);
        lastPos = transform.position;
    }

    // Customer çağırır
    public void PlayHappy() => happy = true;
    public void PlayAngry() => angryTimer = angryClip != null ? Mathf.Min(angryClip.length, 2f) : 0f;

    void LateUpdate()
    {
        if (player == null) return;
        float dt = TimeManager.GameDeltaTime;
        bool moving = (transform.position - lastPos).sqrMagnitude > 0.000001f;
        lastPos = transform.position;

        if (angryTimer > 0f) { angryTimer -= dt; player.Play(Angry); }
        else if (happy && player.Has(Happy)) player.Play(Happy);
        else player.Play(moving ? Walk : Idle);
    }
}
