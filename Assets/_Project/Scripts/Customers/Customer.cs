using System;
using UnityEngine;

// Köylü: başlangıç noktasından tezgâha düz yürür, bekler, alır ya da kızıp gider.
// Collider gerekli (tıklama için).
[RequireComponent(typeof(Collider))]
public class Customer : MonoBehaviour, IInteractable
{
    enum State { Walking, Waiting, Leaving }

    [SerializeField] float walkSpeed = 2f;

    // İlk günler öğrenme dönemi: bu günlerde kaçan müşteri itibarı düşürmez (köy uyarısı ve Zesna da bunu kullanır)
    public const int GraceDays = 3;
    public static bool InGracePeriod => TimeManager.Instance == null || TimeManager.Instance.CurrentDay <= GraceDays;

    public ItemType WantedItem { get; private set; }
    public int WantedAmount { get; private set; }
    public float Patience01 => patienceMax > 0 ? patienceLeft / patienceMax : 0f; // RequestBubble süre çubuğu
    public bool IsWaiting => state == State.Waiting;

    public event Action<Customer> OnLeft; // spawner slotu boşaltır

    State state;
    Vector3 standPos, exitPos;
    float patienceLeft, patienceMax;
    float leaveDelay;          // animasyonlu köylü kızınca önce el kol sallar, sonra gider
    VillagerAnimation anim;

    public void Init(ItemType item, int amount, float patience, Vector3 standPosition, Vector3 exitPosition)
    {
        WantedItem = item;
        WantedAmount = amount;
        patienceMax = patienceLeft = patience;
        standPos = standPosition;
        exitPos = exitPosition;
        state = State.Walking;
        anim = GetComponent<VillagerAnimation>();
    }

    void Update()
    {
        float dt = TimeManager.GameDeltaTime;
        switch (state)
        {
            case State.Walking:
                if (MoveTo(standPos, dt)) state = State.Waiting;
                break;
            case State.Waiting:
                patienceLeft -= dt;
                if (patienceLeft <= 0f)
                {
                    // İlk günler öğrenme dönemi: kaçan müşteri itibarı düşürmez
                    if (!InGracePeriod)
                        ReputationManager.Instance?.OnCustomerMissed();
                    GameEvents.RaiseCustomerLeft();
                    if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.AngryCustomer);
                    if (TryGetComponent(out CustomerWalkBob bob)) bob.PlayAngry();
                    if (anim != null && anim.IsAnimated) { anim.PlayAngry(); leaveDelay = 1.8f; }
                    Leave();
                }
                break;
            case State.Leaving:
                if (leaveDelay > 0f) { leaveDelay -= dt; break; }
                if (MoveTo(exitPos, dt)) { OnLeft?.Invoke(this); Destroy(gameObject); }
                break;
        }
    }

    bool MoveTo(Vector3 target, float dt)
    {
        float speed = anim != null && anim.IsAnimated ? anim.WalkSpeed : walkSpeed;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
        Vector3 dir = target - transform.position; dir.y = 0;
        if (dir.sqrMagnitude > 0.001f) transform.forward = dir;
        return (transform.position - target).sqrMagnitude < 0.0025f;
    }

    public void Leave() { if (state != State.Leaving) state = State.Leaving; }

    // SalesStand satıştan sonra çağırır: olayı yayınlar ve müşteri mutlu ayrılır.
    public void Served()
    {
        GameEvents.RaiseCustomerServed();
        if (TryGetComponent(out CustomerWalkBob bob)) bob.PlayHappy();
        if (anim != null && anim.IsAnimated) anim.PlayHappy();
        Leave();
    }

    // ---- IInteractable (InteractionManager çağırır) ----
    public void OnPrimaryClick()
    {
        if (IsWaiting) SalesStand.Instance?.TryServe(this);
    }

    public void OnHoverEnter() { } // TODO: vurgulama (3. Kişi'nin highlight yöntemi belli olunca)
    public void OnHoverExit() { }

    public string GetLabel()
    {
        string label = $"Müşteri: {UIFactory.ItemName(WantedItem)} x{WantedAmount}";
        var data = InventoryManager.Instance != null ? InventoryManager.Instance.GetData(WantedItem) : null;
        if (data != null) label += $" → {WantedAmount * PricingService.GetSellPrice(data, Freshness.Fresh)} coin";
        return label;
    }
}
