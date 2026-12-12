using UnityEngine;

// Tren istasyonu veya heliped. Tren ve helikopter aynı script, farkı OrderProfile asset'i.
// Akış: bekle (cooldown) → araç gelir → sipariş açılır → teslim/süre dolar → araç gider → bekle
// Hareket Animator'süz, kodla: araç profilin arriveFrom noktasından bekleme yerine kayar.
[RequireComponent(typeof(Collider))]
public class OrderStation : MonoBehaviour, IInteractable
{
    enum State { Idle, Arriving, Waiting, Leaving }

    [SerializeField] OrderProfile profile;
    [SerializeField] GameObject vehicle; // tren/helikopter modeli (bu objenin çocuğu)
    // Sipariş balonu (3. Kişi'nin RequestBubble'ı) aracın tam üstünde dursun diye aracın kendisi
    public Transform Vehicle => vehicle != null ? vehicle.transform : null;

    [Header("İsteğe bağlı: boş gelir, dolu gider")]
    [SerializeField] GameObject emptyLook;  // vehicle'ın çocuğu: boş vagonlu model
    [SerializeField] GameObject loadedLook; // vehicle'ın çocuğu: dolu vagonlu model

    State state = State.Idle;
    Order current;
    float cooldownLeft;
    float travelT;        // 0 → 1 arası hareket ilerlemesi
    Vector3 restPos;      // aracın sahnede durduğu yer (bekleme noktası)

    public Order CurrentOrder => current; // RequestBubble için
    public FeatureId Feature => profile != null ? profile.requiredFeature : FeatureId.TrainStation; // rehber Zesna treni/helipedi bulmak için

    void Start()
    {
        if (vehicle != null)
        {
            restPos = vehicle.transform.localPosition;
            vehicle.SetActive(false);
        }
        cooldownLeft = profile.cooldown;
    }

    void Update()
    {
        // Özellik açık değilse hiçbir şey yapma (L5 tren, L8 helikopter)
        if (UnlockManager.Instance == null || !UnlockManager.Instance.IsUnlocked(profile.requiredFeature)) return;

        float dt = TimeManager.GameDeltaTime;

        switch (state)
        {
            case State.Idle:
                cooldownLeft -= dt;
                // Oyuncu köydeyken araç gelmez; süresi dolduysa çiftliğe dönünce hemen gelir (gözden kaçmasın)
                if (cooldownLeft <= 0f && !VillagePanel.IsOpen) StartArriving();
                break;

            case State.Arriving:
                if (Move(restPos + profile.arriveFrom, restPos, dt, slowDownAtEnd: true)) OnArrived();
                break;

            case State.Waiting:
                current.timeLeft -= dt;
                if (current.timeLeft <= 0f)
                {
                    Debug.Log($"[Order] {profile.displayName} siparişinin süresi doldu.");
                    OrderSystem.Instance.Remove(current);
                    StartLeaving();
                    break;
                }
                break;

            case State.Leaving:
                if (Move(restPos, restPos + profile.leaveTo, dt, slowDownAtEnd: false)) OnLeft();
                break;
        }
    }

    // Aracı 'from'dan 'to'ya taşır. Varınca true döner.
    // Gelirken yavaşlayarak durur (ease-out), giderken yavaş başlayıp hızlanır (ease-in).
    bool Move(Vector3 from, Vector3 to, float dt, bool slowDownAtEnd)
    {
        if (vehicle == null) return true;
        travelT += dt / Mathf.Max(0.01f, profile.travelDuration);
        float t = Mathf.Clamp01(travelT);
        float eased = slowDownAtEnd ? 1f - (1f - t) * (1f - t) : t * t;
        vehicle.transform.localPosition = Vector3.Lerp(from, to, eased);
        return t >= 1f;
    }

    void StartArriving()
    {
        state = State.Arriving;
        travelT = 0f;
        if (vehicle != null)
        {
            vehicle.transform.localPosition = restPos + profile.arriveFrom;
            vehicle.SetActive(true);
        }
        SetLoaded(false); // her seferinde boş gelir
        if (AudioManager.Instance != null) AudioManager.Instance.Play(profile.arriveSound);
    }

    void OnArrived()
    {
        current = OrderSystem.Instance.CreateOrder(profile);
        if (current == null) { StartLeaving(); return; } // depoya sığacak sipariş yok, araç geri döner
        state = State.Waiting;
        Debug.Log($"[Order] {profile.displayName} geldi: {Describe(current)}");
    }

    void StartLeaving()
    {
        current = null;
        state = State.Leaving;
        travelT = 0f;
    }

    void OnLeft()
    {
        state = State.Idle;
        cooldownLeft = profile.cooldown;
        if (vehicle != null)
        {
            vehicle.SetActive(false);
            vehicle.transform.localPosition = restPos;
        }
    }

    // Boş/dolu görünümü değiştirir. Alanlar boşsa hiçbir şey yapmaz (helikopter gibi).
    void SetLoaded(bool loaded)
    {
        if (emptyLook != null) emptyLook.SetActive(!loaded);
        if (loadedLook != null) loadedLook.SetActive(loaded);
    }

    void TryDeliver()
    {
        if (state == State.Waiting && current != null && OrderSystem.Instance.TryDeliver(current))
        {
            Debug.Log($"[Order] {profile.displayName} siparişi teslim edildi.");
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.OrderComplete);
            SetLoaded(true); // ürünler yüklendi, dolu gider
            StartLeaving();
        }
    }

    // ---- IInteractable (InteractionManager çağırır) ----
    public void OnPrimaryClick() => TryDeliver();
    public void OnHoverEnter() { } // TODO: vurgulama
    public void OnHoverExit() { }

    public string GetLabel()
    {
        bool open = UnlockManager.Instance != null && UnlockManager.Instance.IsUnlocked(profile.requiredFeature);
        if (!open) return $"{profile.displayName}: Kilitli";
        // Ürün listesi baloncukta resimleriyle görünüyor (RequestBubble), etikette tekrar sayılmıyor.
        // Araç yokken "sipariş bekleniyor" yerine henüz gelmediği söylenir (3. Kişi, 2. Kişi'nin onayıyla).
        return current != null ? $"{profile.displayName} ödülü: ~{EstimateReward(current)} coin, {profile.xpReward} XP"
                               : $"{profile.displayName}: Henüz gelmedi, birazdan gelir";
    }

    // Taze ürünlerle teslim edilirse alınacak coin
    int EstimateReward(Order o)
    {
        var inv = InventoryManager.Instance;
        int total = 0;
        for (int i = 0; i < o.items.Count; i++)
        {
            var d = inv != null ? inv.GetData(o.items[i]) : null;
            if (d != null) total += o.amounts[i] * PricingService.GetSellPrice(d, Freshness.Fresh);
        }
        return Mathf.RoundToInt(total * profile.coinMultiplier);
    }

    static string Describe(Order o)
    {
        string s = "";
        for (int i = 0; i < o.items.Count; i++) s += $"{UIFactory.ItemName(o.items[i])} x{o.amounts[i]}  ";
        return s;
    }
}
