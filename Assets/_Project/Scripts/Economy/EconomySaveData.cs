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
    public List<int> cardPieces = new List<int>();   // koleksiyon: kart başına toplanan parça
    public List<bool> cardOwned = new List<bool>();  // koleksiyon: albümdeki kartlar
    public int pieceDay = -1;                        // koleksiyon: parçaların çıktığı gün
    public List<UnityEngine.Vector3> piecePositions = new List<UnityEngine.Vector3>(); // toplanmamış parçaların yeri
    public bool guideIntroSeen;                      // rehber Zesna: tanıtım gösterildi mi
    public List<int> guideTipsSeen = new List<int>(); // rehber Zesna: anlatılan özellikler (FeatureId)
    public string playerName = "";                  // oyuncunun adı (Zesna sorar)
    public bool depotLock;                           // köyden depo kilidi alındı mı (hırsız daha seyrek gelir)
    public bool millOwned;                           // un değirmeni satın alındı mı
    public int questDay = -1;                        // ilan panosu: görevlerin asıldığı gün
    public List<QuestBoard.Quest> quests = new List<QuestBoard.Quest>(); // ilan panosu: bugünün görevleri
}
