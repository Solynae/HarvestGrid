// TASLAK SÖZLEŞME – Gün 1 ortak oturumda birlikte onaylanacak.
public enum ItemType
{
    Wheat, Corn, Carrot, Tomato, Strawberry, // 5 ekin
    Egg, Milk,                               // hayvan ürünleri
    Fertilizer,                              // kompost çıktısı
    Flour,                                   // değirmen çıktısı (köydeki fırına satılır) – sona eklendi, eski kayıtlar bozulmasın
    Fish                                     // Fatma Teyze'nin sahilinde tutulur, müşteriler alır
}

public enum StorageType { Silo, Barn }       // Silo: tahıl, Ambar: diğerleri

public enum Freshness { Fresh, Aging, Spoiled }
