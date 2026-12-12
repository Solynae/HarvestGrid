using UnityEngine;

// Gölete tıklanınca kısa bir "şıp" su sesi çalar.
// Göletteki su nesnesine (Water) eklenir; tıklanabilmesi için aynı nesnede bir Collider olmalı.
// AudioManager'a dokunmaz: kendi AudioSource'u vardır, ses seviyesi Ayarlar'daki efekt sesine bağlıdır.
// Her tıklamada perde (pitch) biraz değişir, böylece aynı ses art arda çalınca tekrar gibi duyulmaz.
public class PondSplash : MonoBehaviour, IInteractable
{
    [SerializeField] private AudioClip clip;               // Audio/P1/sfx_pond_drop.wav
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.15f;

    private AudioSource source;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D: oyuncunun kendi tıklaması, her yerden aynı duyulur
    }

    public void OnPrimaryClick()
    {
        if (clip == null) return;

        source.pitch = Random.Range(minPitch, maxPitch);
        source.PlayOneShot(clip, volume * GameSettings.Current.sfxVolume);
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel() => "Gölet";
}
