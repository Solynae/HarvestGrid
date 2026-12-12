using UnityEngine;

// Gün sonu özeti: her yeni gün başında bir önceki günün müşteri ve kazanç bilgisini bildirimle gösterir.
// SalesStand kendine ekler; sahnede ayrıca kurmak gerekmez.
// Gün değişimini doğrudan TimeManager'dan dinler (WeatherSystem olmayan Sandbox sahnelerinde de çalışsın).
public class DaySummary : MonoBehaviour
{
    static int served, missed, earned;

    // Satış ve sipariş coin'leri (SalesStand ve OrderSystem çağırır)
    public static void AddCoins(int amount) { if (amount > 0) earned += amount; }

    TimeManager time;

    void OnEnable()
    {
        GameEvents.OnCustomerServed += OnServed;
        GameEvents.OnCustomerLeft += OnMissed;
    }

    void Start()
    {
        time = TimeManager.Instance;
        if (time != null) time.OnNewDay += OnNewDay;
    }

    void OnDisable()
    {
        GameEvents.OnCustomerServed -= OnServed;
        GameEvents.OnCustomerLeft -= OnMissed;
        if (time != null) time.OnNewDay -= OnNewDay;
    }

    void OnServed() => served++;
    void OnMissed() => missed++;

    void OnNewDay(int day)
    {
        if (served + missed > 0 || earned > 0)
        {
            string msg = $"Dün: {served} müşteri";
            if (missed > 0) msg += $", {missed} kaçan";
            msg += $", {earned} coin kazandın";
            GameEvents.RaiseToast(msg);
        }
        served = missed = earned = 0;
    }
}
