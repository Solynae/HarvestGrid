using System.Collections.Generic;
using UnityEngine;

// Hırsız (2. Kişi). ThiefSpawner oluşturur.
// Akış: çiftliğin kenarından sinsice depoya yürür → birkaç saniye depoyu karıştırır, ürün çalar → koşarak kaçar.
// Oyuncu üstüne tıklarsa yakalanır: çaldıklarını bırakır, zıplayıp panikle kaçar, oyuncu ödül alır.
// Animasyon yok (tek parça model): sinsilik çömelme, öne eğilme, parmak ucu sallanma ve etrafa bakınmayla;
// koşu büyük zıplama ve öne eğilmeyle; yakalanma zıplayıp dönmeyle kodla verilir (CustomerWalkBob gibi).
public class Thief : MonoBehaviour, IInteractable
{
    enum State { Sneaking, Stealing, Escaping, Caught }

    ThiefSpawner spawner;
    Transform visual;
    Vector3 storageSpot, exitSpot;
    Vector3[] route = new Vector3[0];   // girişten depoya ara noktalar (çitlerin arasından yol); kaçarken tersinden
    int routeIndex;                     // yolda kaçıncı noktaya varıldı
    int backIndex = int.MinValue;       // kaçarken hangi noktaya dönülüyor
    Vector3 baseScale;
    State state = State.Sneaking;

    float phase, lookTimer = 2.5f, lookT = -1f, stealTimer, caughtT;
    readonly List<KeyValuePair<ItemType, int>> stolen = new List<KeyValuePair<ItemType, int>>();
    TMPro.TextMeshPro mark;   // başının üstündeki "!"
    ClipPlayer anim;          // Mixamo animasyonları varsa (yoksa kodla sallanma)
    const int SneakClip = 0, RunClip = 1, ScaredClip = 2, LookClip = 3;

    public bool IsLeaving => state == State.Escaping || state == State.Caught;

    static float Dt => TimeManager.GameDeltaTime;

    public void Init(ThiefSpawner owner, Transform model, Vector3 storage, Vector3 exit, Vector3[] path, ClipPlayer animation = null)
    {
        route = path ?? new Vector3[0];
        anim = animation;
        spawner = owner;
        visual = model;
        baseScale = visual.localScale;
        storageSpot = storage;
        exitSpot = exit;
        transform.position = exit;
        Face(route.Length > 0 ? route[0] : storage);

        // Başının üstünde kırmızı ünlem
        var go = new GameObject("Mark");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * (spawner.ModelHeight + 0.35f);
        mark = go.AddComponent<TMPro.TextMeshPro>();
        mark.text = "!";
        mark.fontSize = 6f;
        mark.color = new Color(1f, 0.25f, 0.2f);
        mark.alignment = TMPro.TextAlignmentOptions.Center;
        mark.fontStyle = TMPro.FontStyles.Bold;
    }

    void Update()
    {
        float dt = Dt;
        switch (state)
        {
            case State.Sneaking:
                // Arada bir durup etrafa bakınır
                if (lookT >= 0f)
                {
                    lookT += dt;
                    if (lookT > 1.2f) { lookT = -1f; lookTimer = Random.Range(2f, 4f); }
                }
                else
                {
                    lookTimer -= dt;
                    if (lookTimer <= 0f) lookT = 0f;
                    Vector3 next = routeIndex < route.Length ? route[routeIndex] : storageSpot;
                    if (MoveTo(next, spawner.sneakSpeed, dt))
                    {
                        if (routeIndex < route.Length) routeIndex++;   // bir sonraki ara noktaya
                        else
                        {
                            state = State.Stealing;
                            stealTimer = spawner.stealTime;
                        }
                    }
                }
                break;

            case State.Stealing:
                stealTimer -= dt;
                if (stealTimer <= 0f)
                {
                    StealItems();
                    state = State.Escaping;
                    Face(BackTarget());
                }
                break;

            case State.Escaping:
                if (MoveBack(spawner.runSpeed, dt)) Finish(false);
                break;

            case State.Caught:
                caughtT += dt;
                if (caughtT > CaughtPause && MoveBack(spawner.runSpeed * 1.4f, dt)) Finish(true);
                break;
        }

        // Animasyon varsa duruma göre klip seç
        if (anim != null)
        {
            switch (state)
            {
                case State.Sneaking: anim.Play(lookT >= 0f ? LookClip : SneakClip); break;
                case State.Stealing: anim.Play(LookClip); break;
                case State.Escaping: anim.Play(RunClip); break;
                case State.Caught: anim.Play(caughtT < CaughtPause ? ScaredClip : RunClip); break;
            }
        }

        // "!" kameraya baksın ve hafifçe zıplasın
        if (mark != null && Camera.main != null)
        {
            mark.transform.rotation = Camera.main.transform.rotation;
            mark.transform.localPosition = Vector3.up * (spawner.ModelHeight + 0.35f + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.1f);
        }
    }

    // Yakalanınca kaçmadan önce korkup durduğu süre (animasyonlu modelde biraz daha uzun)
    float CaughtPause => anim != null ? 1.2f : 0.6f;

    // Kaçış: geldiği yolun tersinden girişe
    Vector3 BackTarget()
    {
        if (backIndex == int.MinValue) backIndex = routeIndex - 1;
        return backIndex >= 0 ? route[backIndex] : exitSpot;
    }

    bool MoveBack(float speed, float dt)
    {
        if (!MoveTo(BackTarget(), speed, dt)) return false;
        if (backIndex >= 0) { backIndex--; return false; }
        return true;
    }

    bool MoveTo(Vector3 target, float speed, float dt)
    {
        target.y = transform.position.y;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
        Face(target);
        return (transform.position - target).sqrMagnitude < 0.01f;
    }

    void Face(Vector3 target)
    {
        Vector3 d = target - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d.normalized);
    }

    // Depodan rastgele ürünler alır (bozuk olmayanlardan)
    void StealItems()
    {
        var inv = InventoryManager.Instance;
        if (inv == null) return;
        int want = Random.Range(spawner.stealAmount.x, spawner.stealAmount.y + 1);
        var types = new List<ItemType>();
        foreach (ItemType t in System.Enum.GetValues(typeof(ItemType))) if (inv.GetCount(t) > 0) types.Add(t);

        int taken = 0;
        while (taken < want && types.Count > 0)
        {
            ItemType t = types[Random.Range(0, types.Count)];
            int n = Mathf.Min(want - taken, inv.GetCount(t), Random.Range(1, 4));
            if (n > 0 && inv.TryRemove(t, n)) { stolen.Add(new KeyValuePair<ItemType, int>(t, n)); taken += n; }
            if (inv.GetCount(t) == 0) types.Remove(t);
        }
        if (taken > 0) GameEvents.RaiseToast($"Hırsız depodan {taken} ürün kaptı! Kaçmadan yakala!");
    }

    void Finish(bool caught)
    {
        if (!caught)
        {
            int total = 0;
            foreach (var s in stolen) total += s.Value;
            GameEvents.RaiseToast(total > 0 ? $"Hırsız {total} ürünle kaçtı..." : "Hırsız eli boş kaçtı.");
        }
        spawner.OnThiefGone(this, caught);
        Destroy(gameObject);
    }

    // ---- Tıklama: yakala ----
    public void OnPrimaryClick()
    {
        if (state == State.Caught) return;
        bool hadLoot = stolen.Count > 0;

        // Çaldıklarını geri bırakır
        var inv = InventoryManager.Instance;
        if (inv != null) foreach (var s in stolen) inv.TryAdd(s.Key, s.Value, ignoreCapacity: true);
        stolen.Clear();

        state = State.Caught;
        caughtT = 0f;
        Face(exitSpot);
        if (mark != null) mark.text = "?!";
        spawner.Reward(hadLoot);
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel() => state == State.Caught ? "Hırsız kaçıyor!" : "Hırsız! Yakalamak için tıkla";

    // ---- Görünüm (animasyon yerine) ----
    void LateUpdate()
    {
        if (visual == null) return;
        if (anim != null) return;   // gerçek animasyon varsa kodla sallanmaya gerek yok
        float dt = Dt;
        Vector3 pos = Vector3.zero;
        Quaternion rot = Quaternion.identity;
        Vector3 scale = baseScale;

        switch (state)
        {
            case State.Sneaking:
                if (lookT >= 0f)
                {
                    // Durup sağa sola bakınır (önce bir yana, sonra öbür yana)
                    float look = Mathf.Sin(lookT / 1.2f * Mathf.PI * 2f) * 40f;
                    rot = Quaternion.Euler(8f, look, 0f);
                    scale = new Vector3(baseScale.x * 1.04f, baseScale.y * 0.9f, baseScale.z * 1.04f);
                }
                else
                {
                    // Parmak ucunda sinsi yürüyüş: çömelmiş, öne eğik, küçük zıplamalar, iki yana sallanma
                    phase += dt * 7f;
                    pos.y = Mathf.Abs(Mathf.Sin(phase)) * 0.04f;
                    rot = Quaternion.Euler(12f, 0f, Mathf.Sin(phase) * 8f);
                    scale = new Vector3(baseScale.x * 1.04f, baseScale.y * (0.9f + Mathf.Abs(Mathf.Sin(phase)) * 0.03f), baseScale.z * 1.04f);
                }
                break;

            case State.Stealing:
                // Depoyu karıştırıyor: hızlı titreme ve eğilip kalkma
                phase += dt * 18f;
                rot = Quaternion.Euler(20f + Mathf.Sin(phase) * 6f, Mathf.Sin(phase * 0.5f) * 10f, 0f);
                pos.y = -0.03f + Mathf.Abs(Mathf.Sin(phase)) * 0.02f;
                break;

            case State.Escaping:
                // Koşu: büyük zıplamalar, öne eğik, hızlı sallanma
                phase += dt * 16f;
                pos.y = Mathf.Abs(Mathf.Sin(phase)) * 0.12f;
                rot = Quaternion.Euler(18f, 0f, Mathf.Sin(phase) * 10f);
                float s = Mathf.Abs(Mathf.Sin(phase));
                scale = new Vector3(baseScale.x * (1f - s * 0.04f), baseScale.y * (0.96f + s * 0.08f), baseScale.z * (1f - s * 0.04f));
                break;

            case State.Caught:
                if (caughtT < CaughtPause)
                {
                    // Yakalandı: korkuyla zıplayıp bir tur döner
                    float k = caughtT / CaughtPause;
                    pos.y = Mathf.Sin(k * Mathf.PI) * 0.6f;
                    rot = Quaternion.Euler(0f, k * 360f, 0f);
                }
                else
                {
                    phase += dt * 20f;
                    pos.y = Mathf.Abs(Mathf.Sin(phase)) * 0.15f;
                    rot = Quaternion.Euler(22f, 0f, Mathf.Sin(phase) * 14f);
                }
                break;
        }

        visual.localPosition = pos;
        visual.localRotation = rot;
        visual.localScale = scale;
    }
}
