using System;

// 3. Kişi – Kayıt dosyasının tamamı. SaveSystem bunu tek bir JSON dosyasına yazar.
// Her bölümü kendi sahibi doldurur:
//   farm     -> FarmSaveManager (1. Kişi): gün, hava, araziler, parseller, tohumlar
//   economy  -> EconomyManager (2. Kişi): coin, envanter, XP/level, itibar
//   settings -> GameSettings (3. Kişi): ses seviyeleri, çözünürlük
[Serializable]
public class GameSaveData
{
    public FarmSaveData farm;
    public EconomySaveData economy;
    public SettingsSaveData settings;
}

// Ayarlar. "Yeni Oyun" kayıt dosyasını silse de ayarlar kaybolmasın diye
// ayrıca PlayerPrefs'te de tutulur (bkz. GameSettings).
[Serializable]
public class SettingsSaveData
{
    public float musicVolume = 0.6f;
    public float sfxVolume = 0.8f;
    public int resolutionIndex = -1; // -1 = değiştirilmedi (ekranın kendi çözünürlüğü)
    public bool fullscreen = true;
}
