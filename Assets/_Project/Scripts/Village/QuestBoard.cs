using System;
using System.Collections.Generic;
using UnityEngine;

// Köydeki ilan panosu: muhtar Hasan Amca'nın günlük görevleri (2. Kişi).
// BalanceSettings.questBoardLevel'e gelince açılır. Her gün 3 görev asılır, biri zor ama ödülü güzeldir (kart parçası).
// Görevler kendiliğinden ilerler (satış, müşteri, toplama, sipariş); "getir" görevleri panodan teslim edilir.
// Biten görevin ödülü panodan alınır. Gün biterken alınmamış ödüller kendiliğinden verilir, bitmeyen görevler silinir.
// VillagePanel bu bileşeni kendi objesine ekler, ayrıca sahneye koymaya gerek yok.
public class QuestBoard : MonoBehaviour
{
    public static QuestBoard Instance { get; private set; }
    public static event Action OnChanged;   // pano penceresi açıksa yenilensin

    public enum Kind { SellCoins, ServeCustomers, Collect, Deliver, CompleteOrders }
    public enum RewardKind { Coins, XP, Item, CardPiece }

    [Serializable]
    public class Quest
    {
        public Kind kind;
        public ItemType item;        // Collect / Deliver için ürün
        public int target;
        public int progress;
        public RewardKind reward;
        public ItemType rewardItem;
        public int rewardAmount;
        public bool claimed;

        public bool Done => progress >= target;
    }

    readonly List<Quest> quests = new List<Quest>();
    int questDay = -1;

    public IReadOnlyList<Quest> Quests => quests;
    public static int UnlockLevel => BalanceSettings.Instance != null ? BalanceSettings.Instance.questBoardLevel : 10;
    public static bool IsUnlocked => ProgressionManager.Instance != null && ProgressionManager.Instance.Level >= UnlockLevel;
    static int Today => TimeManager.Instance != null ? TimeManager.Instance.CurrentDay : 1;
    static int Level => ProgressionManager.Instance != null ? ProgressionManager.Instance.Level : 1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void OnEnable()
    {
        GameEvents.OnDayStarted += HandleDay;
        GameEvents.OnLevelUp += HandleLevel;
        GameEvents.OnCustomerServed += HandleServed;
        GameEvents.OnOrderCompleted += HandleOrder;
        InventoryManager.OnItemAdded += HandleItemAdded;
    }

    void OnDisable()
    {
        GameEvents.OnDayStarted -= HandleDay;
        GameEvents.OnLevelUp -= HandleLevel;
        GameEvents.OnCustomerServed -= HandleServed;
        GameEvents.OnOrderCompleted -= HandleOrder;
        InventoryManager.OnItemAdded -= HandleItemAdded;
    }

    // ---------- Gün ve level ----------
    void HandleDay(WeatherType today, WeatherType tomorrow)
    {
        if (questDay == Today) return;
        // Dünün biten ama alınmamış ödülleri kaybolmasın
        foreach (var q in quests)
            if (q.Done && !q.claimed) Claim(q, quiet: true);
        quests.Clear();
        if (IsUnlocked) Generate();
    }

    void HandleLevel(int level)
    {
        if (level >= UnlockLevel && questDay != Today) Generate(); // pano açıldığı gün de görev olsun
    }

    // Bugünün 3 görevi: biri zor (kart parçası), ikisi rastgele ve farklı türde
    void Generate()
    {
        quests.Clear();
        questDay = Today;
        int L = Level;

        // Zor görev: satıştan coin kazan, ödülü kart parçası (kart kalmadıysa bol coin)
        int sell = Mathf.Max(100, Mathf.RoundToInt((100 + 10 * L) / 50f) * 50);   // level 10'da 200
        bool cardsLeft = CollectionManager.Instance != null && CollectionManager.Instance.HasIncompleteCard;
        quests.Add(new Quest
        {
            kind = Kind.SellCoins, target = sell,
            reward = cardsLeft ? RewardKind.CardPiece : RewardKind.Coins,
            rewardAmount = cardsLeft ? 1 : sell / 2
        });

        var kinds = new List<Kind> { Kind.ServeCustomers, Kind.Collect, Kind.Deliver };
        if (UnlockManager.Instance != null && UnlockManager.Instance.IsUnlocked(FeatureId.TrainStation)) kinds.Add(Kind.CompleteOrders);
        for (int i = 0; i < 2 && kinds.Count > 0; i++)
        {
            Kind k = kinds[UnityEngine.Random.Range(0, kinds.Count)];
            kinds.Remove(k);
            quests.Add(Make(k, L));
        }
        OnChanged?.Invoke();
    }

    static readonly ItemType[] Products =
        { ItemType.Wheat, ItemType.Corn, ItemType.Carrot, ItemType.Tomato, ItemType.Strawberry, ItemType.Egg, ItemType.Milk };

    Quest Make(Kind k, int L)
    {
        var q = new Quest { kind = k };
        switch (k)
        {
            case Kind.ServeCustomers:
                q.target = 4 + L / 4;
                q.reward = RewardKind.Coins; q.rewardAmount = 50 + 5 * L;
                break;
            case Kind.Collect:
                q.item = Products[UnityEngine.Random.Range(0, Products.Length)];
                q.target = 6 + L / 3;
                q.reward = RewardKind.XP; q.rewardAmount = 40 + 3 * L;
                break;
            case Kind.Deliver:
                q.item = Products[UnityEngine.Random.Range(0, Products.Length)];
                q.target = UnityEngine.Random.Range(2, 5) + L / 10;
                q.reward = RewardKind.Coins; q.rewardAmount = 2 * q.target * Price(q.item); // satmaktan iki kat kârlı
                break;
            case Kind.CompleteOrders:
                q.target = 1;
                // ödülü ürün: süt ya da yumurta (Hasan Amca'nın ineği/tavukları)
                q.reward = RewardKind.Item;
                q.rewardItem = UnityEngine.Random.value < 0.5f ? ItemType.Milk : ItemType.Egg;
                q.rewardAmount = 3;
                break;
        }
        return q;
    }

    static int Price(ItemType t)
    {
        var d = InventoryManager.Instance != null ? InventoryManager.Instance.GetData(t) : null;
        return d != null ? Mathf.Max(1, d.basePrice) : 10;
    }

    // ---------- İlerleme ----------
    // SalesStand çağırır: tezgâhtan kazanılan coin (bahşiş dahil)
    public static void ReportSale(int coins) => Instance?.Advance(Kind.SellCoins, null, coins);

    void HandleServed() => Advance(Kind.ServeCustomers, null, 1);
    void HandleOrder() => Advance(Kind.CompleteOrders, null, 1);
    void HandleItemAdded(ItemType t, int amount) => Advance(Kind.Collect, t, amount);

    void Advance(Kind k, ItemType? item, int amount)
    {
        if (amount <= 0) return;
        bool changed = false;
        foreach (var q in quests)
        {
            if (q.kind != k || q.Done || q.claimed) continue;
            if (item.HasValue && q.item != item.Value) continue;
            q.progress = Mathf.Min(q.target, q.progress + amount);
            changed = true;
            if (q.Done) GameEvents.RaiseToast($"Görev tamamlandı: {Describe(q)}! Ödülünü köydeki panodan al");
        }
        if (changed) OnChanged?.Invoke();
    }

    // ---------- Pano butonları ----------
    public bool CanDeliver(Quest q) =>
        q.kind == Kind.Deliver && !q.Done && InventoryManager.Instance != null && InventoryManager.Instance.GetCount(q.item) >= q.target;

    public void Deliver(Quest q)
    {
        if (!CanDeliver(q)) { GameEvents.RaiseToast($"Depoda yeterli {UIFactory.ItemName(q.item)} yok"); return; }
        InventoryManager.Instance.TryRemove(q.item, q.target);
        q.progress = q.target;
        Claim(q, quiet: false);
    }

    public void Claim(Quest q) => Claim(q, quiet: false);

    void Claim(Quest q, bool quiet)
    {
        if (!q.Done || q.claimed) return;
        switch (q.reward)
        {
            case RewardKind.Coins:
                EconomyManager.Instance?.AddCoins(q.rewardAmount);
                DaySummary.AddCoins(q.rewardAmount);
                break;
            case RewardKind.XP:
                ProgressionManager.Instance?.AddXP(q.rewardAmount);
                break;
            case RewardKind.Item:
                if (InventoryManager.Instance == null || !InventoryManager.Instance.TryAdd(q.rewardItem, q.rewardAmount, ignoreCapacity: quiet))
                {
                    GameEvents.RaiseToast("Ödül depoya sığmıyor, önce biraz yer aç");
                    return;
                }
                break;
            case RewardKind.CardPiece:
                CollectionManager.Instance?.GivePiece();
                break;
        }
        q.claimed = true;
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.OrderComplete);
        GameEvents.RaiseToast((quiet ? "Dünkü görevin ödülü: " : "Hasan Amca'dan ödül: ") + RewardText(q));
        OnChanged?.Invoke();
    }

    // ---------- Yazılar ----------
    public static string Describe(Quest q)
    {
        switch (q.kind)
        {
            case Kind.SellCoins: return $"Tezgâhta {q.target} coin'lik satış yap";
            case Kind.ServeCustomers: return $"{q.target} müşteriyi memnun et";
            case Kind.Collect: return $"{q.target} {UIFactory.ItemName(q.item)} topla";
            case Kind.Deliver: return $"Hasan Amca'ya {q.target} {UIFactory.ItemName(q.item)} getir";
            case Kind.CompleteOrders: return "Bir tren ya da helikopter siparişini tamamla";
        }
        return "";
    }

    public static string RewardText(Quest q)
    {
        switch (q.reward)
        {
            case RewardKind.Coins: return $"{q.rewardAmount} coin";
            case RewardKind.XP: return $"{q.rewardAmount} XP";
            case RewardKind.Item: return $"{q.rewardAmount} {UIFactory.ItemName(q.rewardItem)}";
            case RewardKind.CardPiece: return $"{q.rewardAmount} kart parçası";
        }
        return "";
    }

    // ---------- Kayıt ----------
    public void GetSaveData(out int day, out List<Quest> list)
    {
        day = questDay;
        list = new List<Quest>(quests);
    }

    public void LoadSaveData(int day, List<Quest> list)
    {
        quests.Clear();
        questDay = day;
        if (list != null) quests.AddRange(list);
        if (IsUnlocked && questDay != Today) Generate(); // kayıttan sonra gün değiştiyse yenileri
        OnChanged?.Invoke();
    }

    // Test için: Inspector'da bileşenin ⋮ menüsünden
    [ContextMenu("Test/Görevleri yenile")]
    void TestGenerate() => Generate();
}
