using UnityEngine;
using UnityEngine.InputSystem;

// Tren istasyonu veya heliped. Tren ve helikopter aynı script, farkı OrderProfile asset'i.
// Akış: bekle (cooldown) → araç gelir → sipariş açılır → teslim/süre dolar → araç gider → bekle
// Hareket Animator'süz, kodla: araç profilin arriveFrom noktasından bekleme yerine kayar.
[RequireComponent(typeof(Collider))]
public class OrderStation : MonoBehaviour, IInteractable
{
    enum State { Idle, Arriving, Waiting, Leaving }

    [SerializeField] OrderProfile profile;
    [SerializeField] GameObject vehicle; // tren/helikopter modeli (bu objenin çocuğu)

    State state = State.Idle;
    Order current;
    float cooldownLeft;
    float travelT;        // 0 → 1 arası hareket ilerlemesi
    Vector3 restPos;      // aracın sahnede durduğu yer (bekleme noktası)

    public Order CurrentOrder => current; // RequestBubble için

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
                if (cooldownLeft <= 0f) StartArriving();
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
                CheckClick(); // GEÇİCİ: InteractionManager gelince OnPrimaryClick olacak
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
        // TODO: AudioManager.Play(SfxId.TrainArrive / SfxId.HelicopterArrive)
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

    void TryDeliver()
    {
        if (state == State.Waiting && current != null && OrderSystem.Instance.TryDeliver(current))
        {
            Debug.Log($"[Order] {profile.displayName} siparişi teslim edildi.");
            // TODO: AudioManager.Play(SfxId.OrderComplete)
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
        return current != null ? $"{profile.displayName}: {Describe(current)}" : $"{profile.displayName}: Sipariş bekleniyor";
    }

    // GEÇİCİ: InteractionManager develop'a girince bu metod ve Update'teki çağrısı silinecek.
    void CheckClick()
    {
        if (Mouse.current == null || Camera.main == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.transform.IsChildOf(transform))
            OnPrimaryClick();
    }

    // GEÇİCİ: RequestBubble gelene kadar siparişi ekranda yazı olarak göster.
    void OnGUI()
    {
        if (current == null || Camera.main == null) return;
        Vector3 p = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 3f);
        if (p.z < 0) return;
        GUI.Label(new Rect(p.x - 80, Screen.height - p.y, 220, 40),
                  $"{profile.displayName}: {Describe(current)} ({current.TimeLeft01:P0})");
    }

    static string Describe(Order o)
    {
        string s = "";
        for (int i = 0; i < o.items.Count; i++) s += $"{o.items[i]} x{o.amounts[i]}  ";
        return s;
    }
}
