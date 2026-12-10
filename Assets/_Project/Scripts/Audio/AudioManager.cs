using System;
using System.Collections.Generic;
using UnityEngine;

// 3. Kişi – Ses yöneticisi. Herkes sesini şöyle çalar:
//   if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.Harvest);
// Hangi SfxId'nin hangi ses dosyası olduğu Inspector'daki "Sounds" listesinde eşleştirilir.
// Listede olmayan ya da klibi boş bir ses çağrılırsa hiçbir şey olmaz (hata vermez).
// Arka plan müziği oyun başında döngüde çalar. Ses seviyeleri Ayarlar'dan gelir (GameSettings).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    // Inspector'da her satır: hangi ses kimliği, hangi klip, ne kadar yüksek
    [Serializable]
    public class SoundEntry
    {
        public SfxId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [SerializeField] private List<SoundEntry> sounds = new List<SoundEntry>();
    [SerializeField] private AudioClip music;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource loopSource;   // sürekli tekrar eden ortam sesi (ör. yağmur)
    private SoundEntry loopEntry;
    private readonly Dictionary<SfxId, SoundEntry> lookup = new Dictionary<SfxId, SoundEntry>();
    private float sfxVolume = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Biri müzik (döngü), biri kısa efektler için iki ses kaynağı
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        // Üçüncü kaynak: bitince baştan çalan ortam sesleri için (yağmurlu gün boyunca yağmur)
        loopSource = gameObject.AddComponent<AudioSource>();
        loopSource.loop = true;
        loopSource.playOnAwake = false;

        // Listeyi hızlı arama için sözlüğe çevir
        foreach (SoundEntry entry in sounds)
        {
            if (entry != null && entry.clip != null) lookup[entry.id] = entry;
        }

        SettingsSaveData settings = GameSettings.Current;
        SetVolumes(settings.musicVolume, settings.sfxVolume);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (music != null)
        {
            musicSource.clip = music;
            musicSource.Play();
        }
    }

    public void Play(SfxId id)
    {
        if (lookup.TryGetValue(id, out SoundEntry entry))
            sfxSource.PlayOneShot(entry.clip, entry.volume * sfxVolume);
    }

    // Sesi durdurulana kadar tekrar tekrar çalar. Zaten aynı ses çalıyorsa baştan başlatmaz.
    public void PlayLoop(SfxId id)
    {
        if (!lookup.TryGetValue(id, out SoundEntry entry)) return;
        if (loopSource.isPlaying && loopEntry == entry) return;

        loopEntry = entry;
        loopSource.clip = entry.clip;
        loopSource.volume = entry.volume * sfxVolume;
        loopSource.Play();
    }

    public void StopLoop()
    {
        loopSource.Stop();
        loopEntry = null;
    }

    // Ayarlar menüsü çağırır (0 = sessiz, 1 = tam ses)
    public void SetVolumes(float musicVolume, float effectsVolume)
    {
        musicSource.volume = Mathf.Clamp01(musicVolume);
        sfxVolume = Mathf.Clamp01(effectsVolume);
        // Çalmakta olan döngü sesi de yeni efekt ses seviyesine uysun
        if (loopSource != null && loopEntry != null) loopSource.volume = loopEntry.volume * sfxVolume;
    }
}
