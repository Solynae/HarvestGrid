using System;
using UnityEngine;

// Köylü: başlangıç noktasından tezgâha düz yürür, bekler, alır ya da kızıp gider.
// Collider gerekli (tıklama için).
[RequireComponent(typeof(Collider))]
public class Customer : MonoBehaviour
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
        float dt = Time.deltaTime; // TODO: TimeManager.GameDeltaTime
        switch (state)
        {
            case State.Walking:
                if (MoveTo(standPos, dt)) state = State.Waiting;
                break;
            case State.Waiting:
                patienceLeft -= dt;
                if (patienceLeft <= 0f)
                {
                    ReputationManager.Instance?.OnCustomerMissed();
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

    // GEÇİCİ: 3. Kişi'nin IInteractable/InteractionManager'ı gelince OnPrimaryClick'e taşınır.
    void OnMouseDown()
    {
        if (IsWaiting) SalesStand.Instance?.TryServe(this);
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
