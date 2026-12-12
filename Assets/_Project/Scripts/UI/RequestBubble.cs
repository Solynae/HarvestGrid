using System.Collections.Generic;
using UnityEngine;

// 3. Kişi – İstek baloncukları.
// Müşterilerin (Customer) ve tren/helikopterin (OrderStation) üstünde ne istediklerini gösterir:
// ürün resmi + adı + adet + kalan süre çubuğu. Müşteri ve araç için aynı baloncuk kullanılır.
// Veriler 2. Kişi'nin script'lerinden okunur: Customer.WantedItem / WantedAmount / Patience01,
// OrderStation.CurrentOrder (items, amounts, TimeLeft01).
// Not: Customer ve OrderStation içindeki geçici OnGUI yazıları bu baloncuk gelince silinecek (2. Kişi).
public class RequestBubble : MonoBehaviour
{
    [Tooltip("Baloncuk nesnenin kaç birim üstünde dursun.")]
    [SerializeField] private float customerHeight = 2.2f;
    [SerializeField] private float stationHeight = 3.5f;

    [Tooltip("Sahnedeki müşteri ve istasyon listesi kaç saniyede bir yenilensin.")]
    [SerializeField] private float rescanSeconds = 0.5f;

    // Her müşteri/istasyon için bir baloncuk
    private readonly Dictionary<Customer, FloatingLabel> customerBubbles = new Dictionary<Customer, FloatingLabel>();
    private readonly Dictionary<OrderStation, FloatingLabel> stationBubbles = new Dictionary<OrderStation, FloatingLabel>();

    private Customer[] customers = new Customer[0];
    private OrderStation[] stations = new OrderStation[0];
    private float rescanTimer;
    private readonly List<Sprite> iconBuffer = new List<Sprite>(); // her karede yeni liste oluşturmamak için

    private void LateUpdate()
    {
        if (UIRoot.Instance == null) return;

        // Sahneyi her karede taramak pahalı, bu yüzden yarım saniyede bir taranır
        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = rescanSeconds;
            customers = FindObjectsByType<Customer>(FindObjectsSortMode.None);
            stations = FindObjectsByType<OrderStation>(FindObjectsSortMode.None);
        }

        UpdateCustomers();
        UpdateStations();
    }

    private void UpdateCustomers()
    {
        foreach (Customer customer in customers)
        {
            if (customer == null) continue; // bu arada yok edilmiş olabilir

            FloatingLabel bubble = GetOrCreate(customerBubbles, customer, new Vector2(190f, 52f));
            if (!customer.IsWaiting)
            {
                bubble.SetVisible(false);
                continue;
            }

            bubble.SetText($"{UIFactory.ItemName(customer.WantedItem)} x{customer.WantedAmount}");
            iconBuffer.Clear();
            iconBuffer.Add(UIFactory.ItemIcon(customer.WantedItem));
            bubble.SetIcons(iconBuffer);
            bubble.SetBar(customer.Patience01);
            bubble.Follow(customer.transform.position + Vector3.up * customerHeight);
        }

        RemoveDestroyed(customerBubbles);
    }

    private void UpdateStations()
    {
        foreach (OrderStation station in stations)
        {
            if (station == null) continue;

            FloatingLabel bubble = GetOrCreate(stationBubbles, station, new Vector2(240f, 96f));
            Order order = station.CurrentOrder;
            if (order == null)
            {
                bubble.SetVisible(false);
                continue;
            }

            // Siparişteki her ürün ayrı satır: "Buğday x6"
            string lines = "";
            iconBuffer.Clear();
            for (int i = 0; i < order.items.Count; i++)
            {
                lines += $"{UIFactory.ItemName(order.items[i])} x{order.amounts[i]}\n";
                iconBuffer.Add(UIFactory.ItemIcon(order.items[i]));
            }

            bubble.SetText(lines.TrimEnd());
            bubble.SetIcons(iconBuffer);
            bubble.SetBar(order.TimeLeft01);
            bubble.Follow(station.transform.position + Vector3.up * stationHeight);
        }

        RemoveDestroyed(stationBubbles);
    }

    private FloatingLabel GetOrCreate<T>(Dictionary<T, FloatingLabel> bubbles, T owner, Vector2 size)
    {
        if (!bubbles.TryGetValue(owner, out FloatingLabel bubble))
        {
            bubble = new FloatingLabel(UIRoot.Instance.WorldLayer, size, 20f, true);
            bubbles[owner] = bubble;
        }
        return bubble;
    }

    // Yok edilen müşterilerin baloncuklarını da sil
    private static void RemoveDestroyed<T>(Dictionary<T, FloatingLabel> bubbles) where T : Object
    {
        List<T> dead = new List<T>();
        foreach (KeyValuePair<T, FloatingLabel> pair in bubbles)
        {
            if (pair.Key == null) dead.Add(pair.Key);
        }

        foreach (T key in dead)
        {
            bubbles[key].Destroy();
            bubbles.Remove(key);
        }
    }
}
