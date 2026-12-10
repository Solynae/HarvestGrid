using UnityEngine;

// Sipariş türünün ayarları. İki asset: Order_Train ve Order_Helicopter.
// Create > HarvestGrid > Order Profile
[CreateAssetMenu(menuName = "HarvestGrid/Order Profile", fileName = "Order_")]
public class OrderProfile : ScriptableObject
{
    [System.Serializable]
    public class LevelItems
    {
        public int minLevel = 6;
        public ItemType[] items;
    }

    public string displayName = "Tren";
    public FeatureId requiredFeature = FeatureId.TrainStation; // bu özellik açılmadan sipariş gelmez

    [Header("Talep")]
    public ItemType[] possibleItems = { ItemType.Wheat, ItemType.Corn, ItemType.Carrot };
    [Tooltip("Level ilerledikçe siparişlere eklenen ürünler (ör. Level 6'dan sonra domates)")]
    public LevelItems[] extraItemsByLevel;
    public int differentItems = 3;                       // siparişte kaç farklı ürün var
    public Vector2Int amountRange = new Vector2Int(5, 10); // her üründen kaç adet

    [Header("Süre (oyun saniyesi)")]
    public float timeLimit = 360f;    // tren: 2 gün, helikopter: kısa (acil)
    public float cooldown = 60f;      // teslim/iptal sonrası yeni siparişe kadar bekleme

    [Header("Ses")]
    public SfxId arriveSound = SfxId.TrainArrive; // helikopter asset'inde HelicopterArrive seç

    [Header("Araç hareketi (sadece görsel)")]
    public float travelDuration = 3f;                    // geliş/gidiş süresi (oyun saniyesi)
    public Vector3 arriveFrom = new Vector3(-17f, 0f, 0f); // araç bekleme yerine göre nereden gelir
    public Vector3 leaveTo   = new Vector3(11f, 0f, 0f);   // nereye gider (tren: devam eder, helikopter: yukarı)

    [Header("Ödül")]
    public float coinMultiplier = 1.5f; // ürünlerin satış fiyatı x bu çarpan
    public int xpReward = 30;
    public int reputationReward = 0;    // helikopter ekstra itibar verir
}
