using UnityEngine;

// Köylüye Animator'süz, kodla canlılık verir (CLAUDE.md: Animator/rig kapsam dışı).
// Yürürken: adım zıplaması, sağa sola sallanma, öne eğilme, esneyip sıkışma.
// Beklerken: nefes alma ve etrafa bakınma.
// Tepkiler: satışta sevinç zıplaması + tur, kızgın giderken sarsılma.
// Kullanım: Villager'ın ana objesine ekle, 'visual' alanına modelin olduğu çocuk objeyi ver.
public class CustomerWalkBob : MonoBehaviour
{
    [SerializeField] Transform visual;           // model (Villager'ın çocuğu)
    public Transform Visual => visual;           // VillagerAnimation eski modeli bulmak için

    [Header("Yürüme")]
    [SerializeField] float stepsPerSecond = 4f;  // adım hızı
    [SerializeField] float bobHeight = 0.06f;    // her adımda zıplama yüksekliği
    [SerializeField] float swayAngle = 6f;       // sağa sola sallanma (derece)
    [SerializeField] float leanForward = 0f;     // yürürken öne eğilme (derece), aceleci yürüyüş için
    [Range(0f, 0.2f)]
    [SerializeField] float squash = 0.08f;       // yere basınca basıklaşma, havada uzama

    [Header("Bekleme")]
    [SerializeField] float breatheSpeed = 1.5f;
    [SerializeField] float breatheHeight = 0.015f;
    [SerializeField] float lookAroundAngle = 20f; // etrafa bakınma (derece, 0 = kapalı)
    [SerializeField] float lookAroundSpeed = 0.4f;

    [Header("Tepkiler")]
    [SerializeField] float happyJumpHeight = 0.35f;
    [SerializeField] bool happySpin = true;          // sevinçte bir tur dönsün mü
    [SerializeField] float reactionDuration = 0.6f;

    enum Reaction { None, Happy, Angry }

    Vector3 basePos, baseScale;
    Quaternion baseRot;
    Vector3 lastPos;
    float phase, lookPhase, reactionT;
    Reaction reaction;

    void Start()
    {
        if (visual == null) { enabled = false; return; }
        basePos = visual.localPosition;
        baseRot = visual.localRotation;
        baseScale = visual.localScale;
        lastPos = transform.position;
        lookPhase = Random.value * 10f; // herkes aynı anda dönmesin
    }

    // Customer çağırır
    public void PlayHappy() { reaction = Reaction.Happy; reactionT = 0f; }
    public void PlayAngry() { reaction = Reaction.Angry; reactionT = 0f; }

    void LateUpdate()
    {
        float dt = TimeManager.GameDeltaTime;
        bool moving = (transform.position - lastPos).sqrMagnitude > 0.000001f;
        lastPos = transform.position;

        if (reaction != Reaction.None) { UpdateReaction(dt); return; }

        if (moving)
        {
            phase += dt * stepsPerSecond * Mathf.PI;          // her yarım tur bir adım
            float s = Mathf.Abs(Mathf.Sin(phase));              // 0 = yerde, 1 = havada
            visual.localPosition = basePos + Vector3.up * s * bobHeight;
            visual.localRotation = baseRot * Quaternion.Euler(leanForward, 0f, Mathf.Sin(phase) * swayAngle);
            SetSquash(Mathf.Lerp(-squash, squash, s));          // yerde basık, havada uzun
        }
        else
        {
            phase += dt * breatheSpeed * Mathf.PI * 2f;
            lookPhase += dt * lookAroundSpeed;
            visual.localPosition = basePos + Vector3.up * (Mathf.Sin(phase) * 0.5f + 0.5f) * breatheHeight;
            float look = Mathf.Sin(lookPhase * Mathf.PI * 2f) * lookAroundAngle;
            visual.localRotation = Quaternion.Slerp(visual.localRotation, baseRot * Quaternion.Euler(0f, look, 0f), 5f * dt);
            SetSquash(Mathf.MoveTowards(currentSquash, 0f, dt));
        }
    }

    void UpdateReaction(float dt)
    {
        reactionT += dt / Mathf.Max(0.05f, reactionDuration);
        float t = Mathf.Clamp01(reactionT);

        if (reaction == Reaction.Happy)
        {
            // Zıpla (parabol) ve bir tur dön
            float jump = 4f * t * (1f - t) * happyJumpHeight;
            visual.localPosition = basePos + Vector3.up * jump;
            visual.localRotation = happySpin ? baseRot * Quaternion.Euler(0f, t * 360f, 0f) : baseRot;
            SetSquash(jump > 0.01f ? squash : -squash * (1f - t));
        }
        else
        {
            // Hızlı sağa sola sarsılma, sona doğru söner
            float shake = Mathf.Sin(t * Mathf.PI * 10f) * 15f * (1f - t);
            visual.localPosition = basePos;
            visual.localRotation = baseRot * Quaternion.Euler(0f, shake, 0f);
            SetSquash(0f);
        }

        if (t >= 1f)
        {
            reaction = Reaction.None;
            visual.localRotation = baseRot;
        }
    }

    float currentSquash;
    void SetSquash(float amount)
    {
        currentSquash = amount;
        // Hacim korunsun: boy uzarken en daralır
        visual.localScale = new Vector3(baseScale.x * (1f - amount * 0.5f),
                                        baseScale.y * (1f + amount),
                                        baseScale.z * (1f - amount * 0.5f));
    }
}
