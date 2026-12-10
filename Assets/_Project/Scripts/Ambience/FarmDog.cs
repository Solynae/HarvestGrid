using System.Collections;
using UnityEngine;

// Çiftlik köpeği: kendi kendine kulübenin önünde dinlenir, mama kabına gidip yer, su kabına gidip içer,
// etrafta biraz dolaşır ve kulübeye döner. Animasyon yok; hareketler modelin sallanıp eğilmesiyle yapılır.
// Tıklanınca sevinip zıplar. Hırsız gelince havlayıp peşine düşer (Chase). Oyun duraklatılınca durur (TimeManager.GameDeltaTime).
//
// Kurulum: kök obje (bu script + collider) > Visual (dog.obj, burnu +Z'ye bakacak şekilde döndürülmüş).
// Rest / Food / Water noktaları sahnedeki boş objelerdir; köpek bu noktalara gider.
public class FarmDog : MonoBehaviour, IInteractable
{
    [Header("Parçalar")]
    [SerializeField] Transform visual;
    [SerializeField] Transform restSpot;    // kulübe kapısının önü
    [SerializeField] Transform foodSpot;    // mama kabı
    [SerializeField] Transform waterSpot;   // su kabı

    [Header("Hareket")]
    [SerializeField] float walkSpeed = 1.5f;
    [SerializeField] float turnSpeed = 360f;          // derece/saniye
    [SerializeField] float bowlStopDistance = 0.35f;  // mama kabına ne kadar yaklaşsın (başı kabın üstüne gelsin)
    [SerializeField] float waterStopDistance = 0.75f; // su kabına ne kadar yaklaşsın
    [SerializeField] float wanderRadius = 3f;         // kulübenin etrafında dolaşma alanı
    [SerializeField] float stepsPerSecond = 6f;
    [SerializeField] float stepBounce = 0.04f;

    [Header("Engel (kulübe)")]
    [Tooltip("Köpeğin içinden geçmeyeceği obje (kulübe). Etrafından dolaşır.")]
    [SerializeField] Transform avoid;
    [SerializeField] float avoidRadius = 0.85f;       // kulübenin kapladığı daire (dünya birimi)
    [Tooltip("Mama ve su kaplarının etrafındaki daire: köpek kapların üstünden geçmez")]
    [SerializeField] float bowlRadius = 0.3f;

    [Header("Dolaşma alanı (dünya X-Z)")]
    [Tooltip("Açıksa köpek sadece bu dikdörtgenin içinde dolaşır (yola, binalara çıkmaz). Seçiliyken Scene'de mavi kutu.")]
    [SerializeField] bool limitArea = true;
    [SerializeField] Vector2 areaMin = new Vector2(15.6f, 3.4f);
    [SerializeField] Vector2 areaMax = new Vector2(19.4f, 6.6f);

    [Header("Süreler (saniye, min-max)")]
    [SerializeField] Vector2 restTime = new Vector2(8f, 18f);
    [SerializeField] Vector2 eatTime = new Vector2(4f, 6f);
    [SerializeField] Vector2 drinkTime = new Vector2(2.5f, 4f);
    [SerializeField] Vector2 lookTime = new Vector2(1f, 2.5f);

    Vector3 visualBasePos;
    Quaternion visualBaseRot;
    Vector3 visualBaseScale;
    float pose;          // 0 = ayakta, 1 = yatıyor
    float headDip;       // öne eğilme açısı (yemek/su)
    bool walking;
    float stepPhase;
    float happyTimer;

    static float Dt => TimeManager.GameDeltaTime;

    void Start()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        visualBasePos = visual.localPosition;
        visualBaseRot = visual.localRotation;
        visualBaseScale = visual.localScale;
        if (restSpot != null) transform.position = restSpot.position;
        StartCoroutine(Life());
    }

    IEnumerator Life()
    {
        while (true)
        {
            // 1) Kulübenin önünde yat
            yield return GoTo(restSpot != null ? restSpot.position : transform.position, 0f);
            yield return Pose(1f);
            yield return Wait(Random.Range(restTime.x, restTime.y));
            yield return Pose(0f);

            // 2) Mama
            if (foodSpot != null)
            {
                yield return GoTo(foodSpot.position, bowlStopDistance);
                yield return Dip(25f, 0.4f, eatTime);
            }

            // 3) Su
            if (waterSpot != null)
            {
                yield return GoTo(waterSpot.position, waterStopDistance);
                yield return Dip(30f, 0.18f, drinkTime);
            }

            // 4) Biraz dolaş
            Vector3 home = restSpot != null ? restSpot.position : transform.position;
            int stops = Random.Range(2, 4);
            for (int i = 0; i < stops; i++)
            {
                Vector3 p = home;
                for (int k = 0; k < 10; k++)   // kulübenin içine düşmeyen bir nokta seç
                {
                    Vector2 r = Random.insideUnitCircle * wanderRadius;
                    p = home + new Vector3(r.x, 0f, r.y);
                    if (!InsideAvoid(p, 0.3f) && InsideArea(p)) break;
                }
                if (InsideArea(p)) yield return GoTo(p, 0f);
                yield return LookAround(Random.Range(lookTime.x, lookTime.y));
            }
        }
    }

    // Hedefe dön ve yürü; stopDistance > 0 ise hedefin o kadar önünde dur
    IEnumerator GoTo(Vector3 target, float stopDistance)
    {
        target.y = transform.position.y;
        Vector3 to = target - transform.position;
        if (to.magnitude <= stopDistance + 0.05f) yield break;
        Vector3 goal = target - to.normalized * stopDistance;

        walking = true;
        // Yolda kulübe varsa önce yanından geçen ara noktalara git
        for (int i = 0; i < 3; i++)
        {
            Vector3 w = Detour(transform.position, goal);
            if (w == goal) break;
            yield return Walk(w);
        }
        yield return Walk(goal);
        walking = false;

        // Kaba yürüdüysek kaba dön
        Vector3 face = target - transform.position; face.y = 0f;
        if (stopDistance > 0f && face.sqrMagnitude > 0.0001f)
        {
            Quaternion want = Quaternion.LookRotation(face.normalized);
            while (Quaternion.Angle(transform.rotation, want) > 1f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Dt);
                yield return null;
            }
        }
    }

    // Düz çizgide yürü: önce hedefe dön, sonra ilerle
    IEnumerator Walk(Vector3 goal)
    {
        goal.y = transform.position.y;
        float timeout = 20f;   // bir yere takılırsa sonsuza dek denemesin
        while ((goal - transform.position).sqrMagnitude > 0.0025f && (timeout -= Dt) > 0f)
        {
            Vector3 dir = goal - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion want = Quaternion.LookRotation(dir.normalized);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Dt);
                // Önce biraz dön, sonra yürü (yana kaymasın)
                if (Quaternion.Angle(transform.rotation, want) < 45f)
                {
                    Vector3 next = Vector3.MoveTowards(transform.position, goal, walkSpeed * Dt);
                    transform.position = PushOut(next, goal);
                }
            }
            yield return null;
        }
    }

    // Engel daireleri: kulübe ve iki kap
    int CircleCount => 3;
    bool Circle(int i, out Vector3 center, out float radius)
    {
        Transform t = i == 0 ? avoid : i == 1 ? foodSpot : waterSpot;
        radius = i == 0 ? avoidRadius : bowlRadius;
        center = t != null ? t.position : Vector3.zero;
        return t != null && radius > 0f;
    }

    // from -> to çizgisi bir engelin dairesinden geçiyorsa, dairenin yanında bir ara nokta döner; geçmiyorsa to
    Vector3 Detour(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from; d.y = 0f;
        float len = d.magnitude;
        if (len < 0.01f) return to;
        Vector3 u = d / len;

        for (int i = 0; i < CircleCount; i++)
        {
            if (!Circle(i, out Vector3 c, out float radius)) continue;
            c.y = from.y;
            Vector3 g = to; g.y = from.y;
            if ((g - c).magnitude < radius) continue;   // hedef bu dairenin içindeyse (ör. kapının önü) engel sayma
            float t = Mathf.Clamp(Vector3.Dot(c - from, u), 0f, len);
            Vector3 closest = from + u * t;
            if ((closest - c).magnitude >= radius) continue;   // yol açık

            Vector3 side = Vector3.Cross(Vector3.up, u);
            float s = Vector3.Dot(closest - c, side) >= 0f ? 1f : -1f;  // engelin hangi yanı yakınsa oradan
            for (int k = 0; k < 2; k++, s = -s)   // önce yakın taraf, alan izin vermezse öbür taraf
            {
                Vector3 w = c + side * s * (radius + 0.3f);
                if (limitArea)   // ara nokta da dolaşma alanının içinde kalsın
                {
                    w.x = Mathf.Clamp(w.x, areaMin.x, areaMax.x);
                    w.z = Mathf.Clamp(w.z, areaMin.y, areaMax.y);
                }
                if ((w - c).magnitude >= radius && !InsideAvoid(w, 0f)) return w;
            }
        }
        return to;   // engel yoksa ya da dolaşılamıyorsa düz git; PushOut yine de içinden geçirmez
    }

    // Bir engelin dairesine giren adımı dairenin kenarına iter ve kenar boyunca hedefe doğru kaydırır.
    // Hedefin kendisi dairenin içindeyse (ör. kapının önü) hedefe yaklaşmasına izin verir.
    Vector3 PushOut(Vector3 p, Vector3 goal)
    {
        for (int i = 0; i < CircleCount; i++)
        {
            if (!Circle(i, out Vector3 c, out float r)) continue;
            c.y = p.y;
            Vector3 g = goal; g.y = p.y;
            if ((g - c).magnitude < r) r = (g - c).magnitude;
            Vector3 off = p - c;
            if (off.magnitude >= r || off.sqrMagnitude < 0.0001f) continue;

            Vector3 n = off.normalized;
            Vector3 tangent = Vector3.Cross(Vector3.up, n);
            if (Vector3.Dot(tangent, g - p) < 0f) tangent = -tangent;
            Vector3 slid = c + n * r + tangent * walkSpeed * Dt;
            p = c + (slid - c).normalized * r;
        }
        return p;
    }

    bool InsideArea(Vector3 p)
    {
        if (!limitArea) return true;
        return p.x >= areaMin.x && p.x <= areaMax.x && p.z >= areaMin.y && p.z <= areaMax.y;
    }

    bool InsideAvoid(Vector3 p, float margin)
    {
        for (int i = 0; i < CircleCount; i++)
        {
            if (!Circle(i, out Vector3 c, out float r)) continue;
            c.y = p.y;
            if ((p - c).magnitude < r + margin) return true;
        }
        return false;
    }

    // Yemek / su: başı öne eğip ritimli kaldırıp indirir
    IEnumerator Dip(float angle, float period, Vector2 duration)
    {
        float t = 0f, total = Random.Range(duration.x, duration.y);
        while (t < total)
        {
            t += Dt;
            float bob = 0.75f + 0.25f * Mathf.Sin(t / period * Mathf.PI * 2f);
            float fade = Mathf.Clamp01(Mathf.Min(t, total - t) / 0.3f);   // yumuşak başla, yumuşak bitir
            headDip = angle * bob * fade;
            yield return null;
        }
        headDip = 0f;
    }

    // Yat / kalk
    IEnumerator Pose(float target)
    {
        while (!Mathf.Approximately(pose, target))
        {
            pose = Mathf.MoveTowards(pose, target, Dt / 0.6f);
            yield return null;
        }
    }

    // Durup sağa sola bakınır
    IEnumerator LookAround(float time)
    {
        Quaternion start = transform.rotation;
        float t = 0f, side = Random.value < 0.5f ? -1f : 1f;
        while (t < time)
        {
            t += Dt;
            float a = Mathf.Sin(t / time * Mathf.PI * 2f) * 35f * side;
            transform.rotation = start * Quaternion.Euler(0f, a, 0f);
            yield return null;
        }
        transform.rotation = start;
    }

    IEnumerator Wait(float time)
    {
        float t = 0f;
        while (t < time) { t += Dt; yield return null; }
    }

    // Görünüm: yürürken zıplayarak sallanma, yemek yerken öne eğilme, yatarken alçalma, sevinçte zıplama
    void LateUpdate()
    {
        if (visual == null) return;
        float dt = Dt;

        Vector3 pos = visualBasePos;
        Quaternion rot = visualBaseRot;
        Vector3 scale = visualBaseScale;

        if (walking)
        {
            stepPhase += dt * stepsPerSecond * Mathf.PI;
            pos.y += Mathf.Abs(Mathf.Sin(stepPhase)) * stepBounce;
            rot = Quaternion.Euler(Mathf.Sin(stepPhase * 2f) * 2f, 0f, Mathf.Sin(stepPhase) * 3f) * rot;
        }

        // Yatarken alçal ve hafifçe nefes al
        if (pose > 0f)
        {
            float breathe = Mathf.Sin(Time.time * 2f) * 0.015f * pose;
            scale = new Vector3(scale.x * (1f + 0.05f * pose), scale.y * (1f - 0.35f * pose + breathe), scale.z);
        }

        // Öne eğil (gövde X ekseninde öne döner, burun kaba iner)
        if (headDip > 0f) rot = Quaternion.Euler(headDip, 0f, 0f) * rot;

        // Sevinç zıplaması
        if (happyTimer > 0f)
        {
            happyTimer -= dt;
            float k = 1f - happyTimer / 0.5f;
            pos.y += Mathf.Sin(k * Mathf.PI) * 0.35f;
            rot = Quaternion.Euler(0f, Mathf.Sin(k * Mathf.PI * 2f) * 20f, 0f) * rot;
        }

        visual.localPosition = pos;
        visual.localRotation = rot;
        visual.localScale = scale;
    }

    // ---- Hırsız kovalama (ThiefSpawner çağırır) ----
    [Header("Hırsız kovalama")]
    [SerializeField] float chaseSpeed = 3.8f;
    [SerializeField] float chaseDistance = 1.1f;   // hırsızın ne kadar arkasında koşsun
    Transform chaseTarget;

    public void Chase(Transform target)
    {
        StopAllCoroutines();
        chaseTarget = target;
        pose = 0f;
        headDip = 0f;
        StartCoroutine(ChaseRoutine());
    }

    public void StopChase() => chaseTarget = null;

    IEnumerator ChaseRoutine()
    {
        yield return Wait(1f);   // önce fark eder (kısa bir duraklama)
        walking = true;
        float barkTimer = 0f;
        while (chaseTarget != null)
        {
            Vector3 target = chaseTarget.position; target.y = transform.position.y;
            Vector3 to = target - transform.position;
            if (to.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized), turnSpeed * 2f * Dt);
            if (to.magnitude > chaseDistance)
                transform.position = Vector3.MoveTowards(transform.position, target - to.normalized * chaseDistance, chaseSpeed * Dt);

            // Havlıyormuş gibi arada bir zıplar
            barkTimer -= Dt;
            if (barkTimer <= 0f) { happyTimer = 0.5f; barkTimer = Random.Range(0.8f, 1.4f); }
            yield return null;
        }
        walking = false;
        StartCoroutine(Life());   // hırsız gidince eski düzenine (kulübeye) döner
    }

    // ---- Tıklama ----
    public void OnPrimaryClick() { if (pose < 0.5f) happyTimer = 0.5f; }
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel() => "Simit"; // köpeğin adı (Zesna tanıştırır)

    void OnDrawGizmosSelected()
    {
        Vector3 c = restSpot != null ? restSpot.position : transform.position;
        Gizmos.color = new Color(0.9f, 0.7f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(c, wanderRadius);
        if (limitArea)
        {
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.8f);
            Vector3 center = new Vector3((areaMin.x + areaMax.x) * 0.5f, 0.05f, (areaMin.y + areaMax.y) * 0.5f);
            Gizmos.DrawWireCube(center, new Vector3(areaMax.x - areaMin.x, 0.1f, areaMax.y - areaMin.y));
        }
        if (avoid != null)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(avoid.position, avoidRadius);
        }
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
        if (foodSpot != null) Gizmos.DrawWireSphere(foodSpot.position, bowlRadius);
        if (waterSpot != null) Gizmos.DrawWireSphere(waterSpot.position, bowlRadius);
    }
}
