using UnityEngine;

// Tek ayar dosyası: ürün/ekin verisinde olmayan denge değerleri burada.
// Asset yeri ve adı sabit: Assets/_Project/Data/Resources/BalanceSettings.asset
// Kodda erişim: BalanceSettings.Instance.siloCapacity
[CreateAssetMenu(menuName = "HarvestGrid/Balance Settings", fileName = "BalanceSettings")]
public class BalanceSettings : ScriptableObject
{
    [Header("Ekonomi ve depo")]
    public int startingCoins = 100;
    public int siloCapacity = 50;
    public int barnCapacity = 30;
    [Range(0f, 1f)] public float agingPriceMultiplier = 0.6f; // Aging ürün fiyatı

    [Header("XP ve level")]
    public int[] introLevelXP = { 100, 150, 200 }; // L1, L2, L3 (kısa giriş)
    public int xpStepAfterIntro = 100;             // L4–L10: her level +100
    public float xpGrowthAfter10 = 1.04f;          // L10 sonrası her level x1.04 (30. levele ~30.000 XP)

    [Header("Kilit açılımları (level)")]
    public int landExpansionLevel = 3;
    public int trainStationLevel = 5;
    public int helipadLevel = 8;
    public int questBoardLevel = 10;   // köydeki ilan panosu (Hasan Amca'nın günlük görevleri)
    public int millLevel = 15;         // un değirmeni Tohumcu'da satın alınabilir
    public int bakeryLevel = 17;       // köydeki fırın açılır, un almaya başlar (değirmenden 2 level sonra)

    [Header("Un değirmeni ve fırın")]
    public int millPrice = 1000;           // Tohumcu'da değirmenin fiyatı
    public int millWheatInput = 12;        // değirmen: 12 buğday ...
    public int millFlourOutput = 1;        // ... 1 un olur
    public float millSeconds = 300f;       // 5 dakika (oyun zamanı)
    public int millXP = 10;                // değirmene buğday koyunca
    public int flourPrice = 90;            // köydeki fırın unu bu fiyata alır (12 buğday tezgâhta ~48 coin)

    [Header("Balıkçı Fatma Teyze'nin sahili")]
    public int fisherLevel = 30;           // köyden sahile inen yol açılır
    public int fishPerReward = 5;          // her 5 balıkta ...
    public int fishRewardAmount = 2;       // ... 2'si oyuncuya verilir
    public int fishReputation = 40;        // ... ve itibar artar
    [Range(0f, 1f)] public float fishCustomerChance = 0.2f; // sahil açıkken müşterinin balık isteme şansı (balık 70 coin)

    [Header("İtibar")]
    public int startReputation = 50;
    public int reputationOnServe = 2;
    public int reputationOnMiss = 10;
    public float spawnMultiplierAtZeroRep = 2f;    // itibar 0: müşteriler 2 kat seyrek
    public float spawnMultiplierAtFullRep = 0.7f;  // itibar 100: biraz daha sık

    [Header("Müşteriler")]
    public float customerSpawnInterval = 20f;      // oyun saniyesi
    public float customerPatience = 60f;
    public Vector2Int customerAmountRange = new Vector2Int(1, 3);
    public ItemType[] customerItems =
        { ItemType.Wheat, ItemType.Corn, ItemType.Carrot, ItemType.Tomato, ItemType.Strawberry, ItemType.Egg, ItemType.Milk };

    [Header("Hava (büyüme çarpanı) – 1. Kişi kullanır")]
    public float sunnyGrowthMultiplier = 1.0f;
    public float rainyGrowthMultiplier = 1.5f;
    public float dryGrowthMultiplier   = 0.7f;

    [Header("Gübre – 1. Kişi kullanır")]
    public float fertilizerGrowthMultiplier = 2f; // gübrelenmiş parsel bu kat hızlı büyür

    [Header("Hasat – 1. Kişi kullanır")]
    public int harvestAmount = 1; // bir hasatta envantere eklenen ürün sayısı

    [Header("Arazi genişletme – 1. Kişi kullanır")]
    public int[] landPrices = { 200, 400, 700, 1100, 1600 }; // 5 kilitli arazi, sırayla açılır (coin)

    [Header("Üretim binaları – 1. Kişi kullanır (süreler oyun saniyesi)")]
    public int coopWheatInput = 2;         // kümes: 2 buğday ...
    public int coopEggOutput = 1;          // ... 1 yumurta olur
    public float coopSeconds = 30f;
    public int barnCornInput = 2;          // ahır: 2 mısır ...
    public int barnMilkOutput = 1;         // ... 1 süt olur
    public float barnSeconds = 45f;
    public int compostSpoiledInput = 3;    // kompost: 3 bozuk ürün ...
    public int compostFertilizerOutput = 1; // ... 1 gübre olur
    public float compostSeconds = 20f;
    public int animalFeedXP = 5;           // kümes/ahıra girdi koyunca
    public int compostXP = 5;              // komposta bozuk ürün atınca

    // Resources klasöründen bir kez yüklenir. Asset yoksa varsayılan değerlerle geçici bir tane oluşturur.
    static BalanceSettings instance;
    public static BalanceSettings Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<BalanceSettings>("BalanceSettings");
                if (instance == null)
                {
                    Debug.LogWarning("[BalanceSettings] Data/Resources/BalanceSettings.asset bulunamadı, varsayılanlar kullanılıyor.");
                    instance = CreateInstance<BalanceSettings>();
                }
            }
            return instance;
        }
    }
}
