using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 3. Kişi – Kısa bildirimler (toast).
// Herhangi bir sistem GameEvents.RaiseToast("mesaj") çağırınca ekranın alt ortasında
// birkaç saniye bir mesaj kutusu belirir, bildirim sesi çalar, sonra kaybolur.
// Örnekler: "Depo dolu", "Level 5! Tren istasyonu açıldı", "Önce toprağı sür."
public class ToastNotifier : MonoBehaviour
{
    [SerializeField] private float showSeconds = 2.5f;
    [SerializeField] private float fadeSeconds = 0.4f;

    private CanvasGroup group; // tüm kutunun saydamlığını tek değerle yönetir
    private TextMeshProUGUI text;
    private float timeLeft;
    private string pendingMessage; // UI oluşmadan önce gelen mesaj kaybolmasın

    private void OnEnable() => GameEvents.OnToast += Show;
    private void OnDisable() => GameEvents.OnToast -= Show;

    private void Start()
    {
        Image box = UIFactory.CreatePanel("Toast", UIRoot.Instance.ToastLayer, UIFactory.PanelColor);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(760f, 56f));
        box.raycastTarget = false; // bildirim tıklamayı engellemesin

        text = UIFactory.CreateText("Text", box.transform, "", 26f);
        UIFactory.Stretch(text.rectTransform);

        group = box.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        if (pendingMessage != null) Show(pendingMessage);
    }

    public void Show(string message)
    {
        if (text == null)
        {
            pendingMessage = message;
            return;
        }

        text.text = message;
        timeLeft = showSeconds;
        group.alpha = 1f;

        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.Notification);
    }

    private void Update()
    {
        if (group == null || timeLeft <= 0f) return;

        // Menüdeyken (oyun durmuşken) de kaybolsun diye unscaled zaman
        timeLeft -= Time.unscaledDeltaTime;

        // Son fadeSeconds içinde yavaşça saydamlaşır
        group.alpha = Mathf.Clamp01(timeLeft / fadeSeconds);
    }
}
