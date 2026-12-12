using System;
using System.Collections.Generic;
using UnityEngine;

// 1. Kişi'nin kayıt verisi. SaveSystem (3. Kişi) bunu GameSaveData.farm alanına koyar.
// Sadece düz veri tutar: JsonUtility ile JSON'a çevrilir. Aktif üretim kaydedilmez (CLAUDE.md).
[Serializable]
public class FarmSaveData
{
    public int day = 1;
    public WeatherType today;
    public WeatherType tomorrow;
    public int landsUnlocked;                                  // kaç genişletme arazisi açık
    public List<PlotSaveData> plots = new List<PlotSaveData>(); // her parselin durumu
    public List<SeedSaveData> seeds = new List<SeedSaveData>(); // kalan ücretsiz tohumlar
}

// Tek parselin durumu. Ekin yoksa crop/stage/stageTimer kullanılmaz.
[Serializable]
public class PlotSaveData
{
    public Vector2Int cell;
    public PlotState state;
    public ItemType crop;      // ekilen ekinin ürünü (CropData.itemType)
    public CropStage stage;
    public float stageTimer;   // bu aşamada biriken büyüme
    public bool fertilized;
}

[Serializable]
public class SeedSaveData
{
    public ItemType crop;
    public int count;
}
