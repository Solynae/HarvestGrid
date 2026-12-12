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
    private readonly Dictionary<Customer, Renderer[]> customerRenderers = new Dictionary<Customer, Renderer[]>();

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

            // Müşteri balonu küçük: sadece ürün resmi ve adet (adı fare etiketinde yazıyor).
            // Yanındaki müşterilerin balonuyla karışmasın diye yerinden kaymaz, hep kendi başının üstünde durur.
            bool isNew = !customerBubbles.ContainsKey(customer);
            FloatingLabel bubble = GetOrCreate(customerBubbles, customer, new Vector2(110f, 60f));
            if (isNew) bubble.AvoidOverlaps = false;
            if (!customer.IsWaiting)
            {
                bubble.SetVisible(false);
                continue;
            }

            bubble.SetText($"x{customer.WantedAmount}");
            iconBuffer.Clear();
            iconBuffer.Add(UIFactory.ItemIcon(customer.WantedItem));
            bubble.SetIcons(iconBuffer);
            bubble.SetBar(customer.Patience01);
            bubble.Follow(GetHeadPoint(customer));
        }

        RemoveDestroyed(customerBubbles);
        if (customerRenderers.Count > customerBubbles.Count + 10) customerRenderers.Clear();   // giden müşterilerin kaydı birikmesin
    }

    private void UpdateStations()
    {
        foreach (OrderStation station in stations)
        {
            if (station == null) continue;

            FloatingLabel bubble = GetOrCreate(stationBubbles, station, new Vector2(230f, 128f));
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
            bubble.Follow(GetStationBubblePoint(station));
        }

        RemoveDestroyed(stationBubbles);
    }

    // Müşterinin başının hemen üstü: modelin görünen parçalarının en üst noktası (şapka dahil).
    // Böylece kamera yakınlaşıp uzaklaşsa da balonun ucu hep başı gösterir.
    private Vector3 GetHeadPoint(Customer customer)
    {
        if (!customerRenderers.TryGetValue(customer, out Renderer[] renderers) || renderers.Length == 0)
        {
            renderers = customer.GetComponentsInChildren<Renderer>();
            customerRenderers[customer] = renderers;
        }
        if (renderers.Length == 0) return customer.transform.position + Vector3.up * customerHeight;

        float top = float.MinValue;
        foreach (Renderer r in renderers)
            if (r != null && r.enabled) top = Mathf.Max(top, r.bounds.max.y);
        if (top == float.MinValue) return customer.transform.position + Vector3.up * customerHeight;

        return new Vector3(customer.transform.position.x, top + 0.15f, customer.transform.position.z);
    }

    // Balon istasyonun değil, gelen tren/helikopterin tam üstünde durur: aracın görünen
    // parçalarının kapladığı alanın (bounds) ortasının üstü. Araç bulunamazsa eski yöntem.
    private Vector3 GetStationBubblePoint(OrderStation station)
    {
        Transform vehicle = station.Vehicle;
        if (vehicle == null || !vehicle.gameObject.activeInHierarchy)
            return station.transform.position + Vector3.up * stationHeight;

        Renderer[] renderers = vehicle.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return vehicle.position + Vector3.up * stationHeight;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return new Vector3(bounds.center.x, bounds.max.y + 0.3f, bounds.center.z);
    }

    private FloatingLabel GetOrCreate<T>(Dictionary<T, FloatingLabel> bubbles, T owner, Vector2 size)
    {
        if (!bubbles.TryGetValue(owner, out FloatingLabel bubble))
        {
            bubble = new FloatingLabel(UIRoot.Instance.WorldLayer, size, 23f, true, speechBubble: true);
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
