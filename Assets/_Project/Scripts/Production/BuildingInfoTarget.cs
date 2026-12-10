using UnityEngine;

// Bina bilgi panelinin açılabileceği binaları işaretler (kümes, ahır, ambar).
// Binaya sağ tıklanınca BuildingInfoPanel bu bileşeni arar ve paneli bununla doldurur.
// Kendisi hiçbir şey yapmaz, sadece Inspector'dan gelen bilgiyi taşır.
public class BuildingInfoTarget : MonoBehaviour
{
    [Header("Kümes / Ahır (aynı nesnede ProductionBuilding varsa)")]
    [Tooltip("Panelde gösterilecek hayvan resmi (Art/Icons/chicken.png, cow.png)")]
    [SerializeField] private Sprite animalIcon;
    [Tooltip("Hayvan resmine tıklanınca çalacak ses")]
    [SerializeField] private SfxId animalSound = SfxId.None;
    [Tooltip("Panelde yan yana kaç hayvan görünsün (sadece görsel, üretimi etkilemez)")]
    [SerializeField, Range(1, 6)] private int animalCount = 4;

    [Header("Depo (ProductionBuilding yoksa)")]
    [Tooltip("Ambar için Barn, silo için Silo")]
    [SerializeField] private StorageType storage = StorageType.Barn;

    public Sprite AnimalIcon => animalIcon;
    public SfxId AnimalSound => animalSound;
    public int AnimalCount => animalCount;
    public StorageType Storage => storage;

    // Üretim binası mı? (Kümes/ahırda dolu, ambarda null)
    public ProductionBuilding Building => GetComponentInParent<ProductionBuilding>();
}
