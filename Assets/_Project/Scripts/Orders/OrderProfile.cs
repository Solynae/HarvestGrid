using UnityEngine;

// Sipariş türünün ayarları. İki asset: Order_Train ve Order_Helicopter.
// Create > HarvestGrid > Order Profile
[CreateAssetMenu(menuName = "HarvestGrid/Order Profile", fileName = "Order_")]
public class OrderProfile : ScriptableObject
{
    public string displayName = "Tren";
    public FeatureId requiredFeature = FeatureId.TrainStation; // bu özellik açılmadan sipariş gelmez

    [Header("Talep")]
    public ItemType[] possibleItems = { ItemType.Wheat, ItemType.Corn, ItemType.Carrot };
    public int differentItems = 3;                       // siparişte kaç farklı ürün var
    public Vector2Int amountRange = new Vector2Int(5, 10); // her üründen kaç adet

    [Header("Süre (oyun saniyesi)")]
    public float timeLimit = 360f;    // tren: 2 gün, helikopter: kısa (acil)
    public float cooldown = 60f;      // teslim/iptal sonrası yeni siparişe kadar bekleme

    [Header("Ödül")]
    public float coinMultiplier = 1.5f; // ürünlerin satış fiyatı x bu çarpan
    public int xpReward = 30;
    public int reputationReward = 0;    // helikopter ekstra itibar verir
}
