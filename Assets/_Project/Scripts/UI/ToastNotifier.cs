using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 3. Kişi – Kısa bildirimler (toast).
// Herhangi bir sistem GameEvents.RaiseToast("mesaj") çağırınca ekranın alt ortasında
// birkaç saniye küçük bir mesaj kutusu belirir (mesajda ürün adı varsa yanında resmi), bildirim sesi çalar, sonra kaybolur.
// Örnekler: "Depo dolu", "Level 5! Tren istasyonu açıldı", "Önce toprağı sür."
public class ToastNotifier : MonoBehaviour
{
    [SerializeField] private float showSeconds = 2.5f;
    [SerializeField] private float fadeSeconds = 0.4f;

    private CanvasGroup group; // tüm kutunun saydamlığını tek değerle yönetir
    private TextMeshProUGUI text;
    private Image box;
    private readonly System.Collections.Generic.List<Image> icons = new System.Collections.Generic.List<Image>(); // mesajda geçen ürünlerin resimleri
    private const int MaxIcons = 5;
    private const float Padding = 14f;
    private static readonly Color NormalColor = new Color(0.18f, 0.3f, 0.18f, 0.85f);
    private const float IconSize = 28f;
    private float timeLeft;
    private string pendingMessage; // UI oluşmadan önce gelen mesaj kaybolmasın

    private void OnEnable() => GameEvents.OnToast += Show;
    private void OnDisable() => GameEvents.OnToast -= Show;

    private void Start()
    {
        // Küçük, tek parça, yarı saydam koyu yeşil kutu; genişliği mesaja göre ayarlanır (Show içinde)
        box = UIFactory.CreatePanel("Toast", UIRoot.Instance.ToastLayer, NormalColor);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 182f), new Vector2(300f, 40f));
        box.raycastTarget = false; // bildirim tıklamayı engellemesin

        // En fazla 5 ürün resmi yan yana (ör. sandıktan çıkan ürünler)
        for (int i = 0; i < MaxIcons; i++)
        {
            Image icon = UIFactory.CreatePanel("Icon", box.transform, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Padding + i * (IconSize + 4f), 0f), new Vector2(IconSize, IconSize));
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.gameObject.SetActive(false);
            icons.Add(icon);
        }

        text = UIFactory.CreateText("Text", box.transform, "", 21f, TextAlignmentOptions.Left);
        text.textWrappingMode = TextWrappingModes.NoWrap;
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

        // Hırsızla ilgili mesajlar kırmızı kutuda
        box.color = UIFactory.IsThiefText(message) ? UIFactory.AlertColor : NormalColor;

        // Mesajda bir ürün adı geçiyorsa ("Depoda yeterli Domates yok") yanında o ürünün resmi
        var sprites = UIFactory.FindItemIconsIn(message);

        // Tek ürünlü mesajda, hemen alttaki fare etiketi aynı ürünün resmini zaten gösteriyorsa
        // (örn. kümesin üstündeyken "Yumurta hazır!"), resmi ikinci kez koyma
        if (sprites.Count == 1 && InteractionManager.Instance != null
            && UIFactory.FindItemIconIn(InteractionManager.Instance.HoverLabel) == sprites[0])
            sprites.Clear();

        int shown = Mathf.Min(sprites.Count, MaxIcons);
        for (int i = 0; i < icons.Count; i++)
        {
            icons[i].gameObject.SetActive(i < shown);
            if (i < shown) icons[i].sprite = sprites[i];
        }

        float textStart = shown > 0 ? Padding + shown * (IconSize + 4f) + 2f : Padding;
        text.text = message;
        text.margin = new Vector4(textStart, 0f, 0f, 0f);
        Vector2 size = text.GetPreferredValues(message);
        float width = textStart + size.x + Padding;
        float height = Mathf.Max(40f, size.y + 14f);   // iki satırlı mesajlar da sığsın
        box.rectTransform.sizeDelta = new Vector2(width, height);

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
