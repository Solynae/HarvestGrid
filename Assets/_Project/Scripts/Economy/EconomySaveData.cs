using System;
using System.Collections.Generic;

// 2. Kişi'nin kayıt verisi. SaveSystem bunu GameSaveData.economy alanına koyar.
// Açık özellikler (tren, heliped) ayrıca kaydedilmez: level'den yeniden hesaplanır.
// Aktif müşteriler ve siparişler kaydedilmez (CLAUDE.md).
[Serializable]
public class EconomySaveData
{
    public int coins;
    public int level = 1;
    public int xp;
    public int reputation;
    public List<ItemBatch> items = new List<ItemBatch>(); // depo partileri (ürün, adet, eklendiği gün)
    public int siloBonus;        // depo büyütmeden gelen ek kapasite
    public int barnBonus;
    public bool marketOpen;      // pazar açık mı
}
