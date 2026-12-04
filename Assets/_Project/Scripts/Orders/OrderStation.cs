using UnityEngine;
using UnityEngine.InputSystem;

// Tren istasyonu veya heliped. Tren ve helikopter aynı script, farkı OrderProfile asset'i.
// Araç hareket etmez: sipariş gelince görünür (+ses), teslim veya süre dolunca kaybolur.
[RequireComponent(typeof(Collider))]
public class OrderStation : MonoBehaviour, IInteractable
{
    [SerializeField] OrderProfile profile;
    [SerializeField] GameObject vehicle; // tren/helikopter modeli (bu objenin çocuğu)

    Order current;
    float cooldownLeft;

    public Order CurrentOrder => current; // RequestBubble için

    void Start()
    {
        if (vehicle != null) vehicle.SetActive(false);
        cooldownLeft = profile.cooldown;
    }

    void Update()
    {
        // Özellik açık değilse hiçbir şey yapma (L5 tren, L8 helikopter)
        if (UnlockManager.Instance == null || !UnlockManager.Instance.IsUnlocked(profile.requiredFeature)) return;

        float dt = TimeManager.GameDeltaTime;

        if (current == null)
        {
            cooldownLeft -= dt;
            if (cooldownLeft <= 0f) Arrive();
            return;
        }

        current.timeLeft -= dt;
        if (current.timeLeft <= 0f)
        {
            Debug.Log($"[Order] {profile.displayName} siparişinin süresi doldu.");
            OrderSystem.Instance.Remove(current);
            Leave();
            return;
        }

        CheckClick(); // GEÇİCİ: InteractionManager gelince OnPrimaryClick olacak
    }

    void Arrive()
    {
        current = OrderSystem.Instance.CreateOrder(profile);
        if (current == null) { cooldownLeft = profile.cooldown; return; } // sipariş oluşmadı, sonra tekrar dene
        if (vehicle != null) vehicle.SetActive(true);
        // TODO: AudioManager.Play(SfxId.TrainWhistle / Helicopter)
        Debug.Log($"[Order] {profile.displayName} geldi: {Describe(current)}");
    }

    void Leave()
    {
        current = null;
        cooldownLeft = profile.cooldown;
        if (vehicle != null) vehicle.SetActive(false);
        // TODO: AudioManager.Play(...) ayrılış sesi
    }

    void TryDeliver()
    {
        if (current != null && OrderSystem.Instance.TryDeliver(current))
        {
            Debug.Log($"[Order] {profile.displayName} siparişi teslim edildi.");
            Leave();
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
