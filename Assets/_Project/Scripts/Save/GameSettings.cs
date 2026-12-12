using UnityEngine;

// 3. Kişi – Ayarları saklar ve uygular (müzik, efekt sesi, çözünürlük, tam ekran).
// Ayarlar PlayerPrefs'te JSON olarak tutulur: oyun kapanıp açılsa da, "Yeni Oyun" seçilse de korunur.
// Static sınıf: sahnede bir nesneye ihtiyaç duymaz, her yerden GameSettings.Current ile okunur.
public static class GameSettings
{
    private const string PrefsKey = "HarvestGrid_Settings";

    private static SettingsSaveData current;

    public static SettingsSaveData Current
    {
        get
        {
            if (current == null) Load();
            return current;
        }
    }

    private static void Load()
    {
        string json = PlayerPrefs.GetString(PrefsKey, "");
        current = string.IsNullOrEmpty(json) ? new SettingsSaveData() : JsonUtility.FromJson<SettingsSaveData>(json);
    }

    public static void Save()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Current));
        PlayerPrefs.Save();
    }

    // Ayarları oyuna uygular: ses seviyeleri ve ekran
    public static void Apply()
    {
        SettingsSaveData s = Current;

        if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(s.musicVolume, s.sfxVolume);

        Resolution[] resolutions = Screen.resolutions;
        if (s.resolutionIndex >= 0 && s.resolutionIndex < resolutions.Length)
        {
            Resolution r = resolutions[s.resolutionIndex];
            Screen.SetResolution(r.width, r.height, s.fullscreen);
        }
        else
        {
            Screen.fullScreen = s.fullscreen;
        }
    }

    // Menüde gösterilecek çözünürlük yazısı
    public static string ResolutionLabel()
    {
        Resolution[] resolutions = Screen.resolutions;
        int i = Current.resolutionIndex;
        if (i < 0 || i >= resolutions.Length) return $"{Screen.width} x {Screen.height}";
        return $"{resolutions[i].width} x {resolutions[i].height}";
    }

    // Çözünürlük listesinde bir sonrakine geçer (listenin sonundaysa başa döner)
    public static void NextResolution()
    {
        int count = Screen.resolutions.Length;
        if (count == 0) return;
        Current.resolutionIndex = (Current.resolutionIndex + 1) % count;
    }
}
