using TMPro;
using UnityEngine;

// Pazar tezgâhı.
// - Tezgâha tıklayınca pazar açılır / kapanır. Pazar kapalıyken müşteri gelmez (oyun kapalı başlar).
// - Tıkla-sat: müşterinin istediğini depodan (FIFO) alır, coin + XP + itibar verir.
// Collider gerekli (tıklama için), Tezgah objesinde zaten var.
public class SalesStand : MonoBehaviour, IInteractable
{
    public static SalesStand Instance { get; private set; }

    [Tooltip("Tabeladaki yazı. Boşsa CustomerArea içindeki SignText otomatik bulunur.")]
    [SerializeField] TMP_Text signText;
    [SerializeField] bool openAtStart = false;

    [Header("Hızlı servis bahşişi")]
    [Tooltip("Müşterinin sabrı bu orandan fazla kalmışken servis yapılırsa bahşiş verir (0.7 = ilk %30'unda)")]
    [Range(0f, 1f)] [SerializeField] float tipPatienceThreshold = 0.7f;
    [Tooltip("Bahşiş, satış fiyatının bu oranı (en az 1 coin)")]
    [Range(0f, 1f)] [SerializeField] float tipPercent = 0.2f;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (signText == null && transform.parent != null)
        {
            Transform t = transform.parent.Find("SignText");
            if (t != null) signText = t.GetComponent<TMP_Text>();
        }
        IsOpen = openAtStart;
        RefreshSign();
        if (GetComponent<DaySummary>() == null) gameObject.AddComponent<DaySummary>(); // gün sonu özeti
    }

    // ---- Pazarı aç / kapat ----
    // silent: kayıt yüklenirken ses ve bildirim çıkmasın
    public void SetOpen(bool open, bool silent = false)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        RefreshSign();
        if (silent) return;
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.CashRegister);

        if (open) GameEvents.RaiseToast("Pazar açıldı, müşteriler gelmeye başlayacak");
        else
        {
            GameEvents.RaiseToast("Pazar kapandı");
            CustomerSpawner.Instance?.SendAllHome(); // bekleyenler itibar kaybı olmadan gider
        }
    }

    void RefreshSign()
    {
        if (signText == null) return;
        signText.text = IsOpen ? "PAZAR\n<size=55%><color=#3A7D2A>AÇIK</color></size>"
                               : "PAZAR\n<size=55%><color=#A8352A>KAPALI</color></size>";
    }

    // ---- Satış ----
    public bool TryServe(Customer c)
    {
        var inv = InventoryManager.Instance;
        if (inv == null || c == null || !c.IsWaiting) return false;

        if (!inv.TryRemoveFifo(c.WantedItem, c.WantedAmount, out int price))
        {
            Debug.Log($"Yeterli {c.WantedItem} yok ({inv.GetCount(c.WantedItem)}/{c.WantedAmount})");
            GameEvents.RaiseToast($"Depoda yeterli {UIFactory.ItemName(c.WantedItem)} yok");
            return false;
        }

        EconomyManager.Instance?.AddCoins(price);
        var data = inv.GetData(c.WantedItem);

        // Hızlı servise bahşiş
        if (c.Patience01 >= tipPatienceThreshold)
        {
            int tip = Mathf.Max(1, Mathf.RoundToInt(price * tipPercent));
            EconomyManager.Instance?.AddCoins(tip);
            DaySummary.AddCoins(tip);
            QuestBoard.ReportSale(tip);
            GameEvents.RaiseToast($"Hızlı servis! +{tip} bahşiş");
        }
        DaySummary.AddCoins(price);
        QuestBoard.ReportSale(price);   // ilan panosu: "X coin'lik satış yap"

        // Bayatlayan ürün daha ucuza satılır; oyuncu bunu görsün
        int fullPrice = data != null ? c.WantedAmount * PricingService.GetSellPrice(data, Freshness.Fresh) : price;
        if (price < fullPrice) GameEvents.RaiseToast($"Bayat {UIFactory.ItemName(c.WantedItem)}: {price} coin (taze olsa {fullPrice})");
        ProgressionManager.Instance?.AddXP((data != null ? data.xpOnSell : 2) * c.WantedAmount);
        ReputationManager.Instance?.OnCustomerServed();
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.CashRegister);

        c.Served();
        return true;
    }

    // ---- IInteractable ----
    public void OnPrimaryClick() => SetOpen(!IsOpen);
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel() => IsOpen ? "Pazar: Açık (kapatmak için tıkla)" : "Pazar: Kapalı (açmak için tıkla)";
}
