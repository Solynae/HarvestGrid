using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Köylü: başlangıç noktasından tezgâha düz yürür, bekler, alır ya da kızıp gider.
// Collider gerekli (tıklama için).
[RequireComponent(typeof(Collider))]
public class Customer : MonoBehaviour, IInteractable
{
    enum State { Walking, Waiting, Leaving }

    [SerializeField] float walkSpeed = 2f;

    public ItemType WantedItem { get; private set; }
    public int WantedAmount { get; private set; }
    public float Patience01 => patienceMax > 0 ? patienceLeft / patienceMax : 0f; // RequestBubble süre çubuğu
    public bool IsWaiting => state == State.Waiting;

    public event Action<Customer> OnLeft; // spawner slotu boşaltır

    State state;
    Vector3 standPos, exitPos;
    float patienceLeft, patienceMax;

    public void Init(ItemType item, int amount, float patience, Vector3 standPosition, Vector3 exitPosition)
    {
        WantedItem = item;
        WantedAmount = amount;
        patienceMax = patienceLeft = patience;
        standPos = standPosition;
        exitPos = exitPosition;
        state = State.Walking;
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
                CheckClick(); // GEÇİCİ: InteractionManager gelince kaldırılacak
                if (patienceLeft <= 0f)
                {
                    ReputationManager.Instance?.OnCustomerMissed();
                    GameEvents.RaiseCustomerLeft();
                    // TODO: AudioManager.Play(SfxId.AngryCustomer)
                    Leave();
                }
                break;
            case State.Leaving:
                if (MoveTo(exitPos, dt)) { OnLeft?.Invoke(this); Destroy(gameObject); }
                break;
        }
    }

    bool MoveTo(Vector3 target, float dt)
    {
        transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * dt);
        Vector3 dir = target - transform.position; dir.y = 0;
        if (dir.sqrMagnitude > 0.001f) transform.forward = dir;
        return (transform.position - target).sqrMagnitude < 0.0025f;
    }

    public void Leave() { if (state != State.Leaving) state = State.Leaving; }

    // SalesStand satıştan sonra çağırır: olayı yayınlar ve müşteri mutlu ayrılır.
    public void Served()
    {
        GameEvents.RaiseCustomerServed();
        Leave();
    }

    // ---- IInteractable (InteractionManager çağırır) ----
    public void OnPrimaryClick()
    {
        if (IsWaiting) SalesStand.Instance?.TryServe(this);
    }

    public void OnHoverEnter() { } // TODO: vurgulama (3. Kişi'nin highlight yöntemi belli olunca)
    public void OnHoverExit() { }

    public string GetLabel() => $"Müşteri: {WantedItem} x{WantedAmount}";

    // GEÇİCİ: InteractionManager develop'a girince bu metod ve Update'teki çağrısı silinecek,
    // yoksa bir tıklama iki kez işlenir.
    void CheckClick()
    {
        if (Mouse.current == null || Camera.main == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
            OnPrimaryClick();
    }

    // GEÇİCİ: RequestBubble gelene kadar isteği ekranda yazı olarak göster.
    void OnGUI()
    {
        if (state == State.Leaving || Camera.main == null) return;
        Vector3 p = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2f);
        if (p.z < 0) return;
        GUI.Label(new Rect(p.x - 50, Screen.height - p.y, 120, 20), $"{WantedItem} x{WantedAmount} ({Patience01:P0})");
    }
}
