using UnityEngine;
using UnityEngine.UI;

// Günün ne kadarının geçtiğini gösteren küçük çubuk (2. Kişi, 3. Kişi'nin HUD'ına dokunmadan altına eklenir).
// Üst çubuktaki "Gün 2" yazısının hemen altında: soldan sağa dolan bir çubuk, üstünde ilerleyen bir güneş
// ve "Yeni güne 1:20" yazısı. TimeManager.DayProgress (0-1) kullanılır. VillagePanel bu bileşeni kendi objesine ekler.
public class DayClock : MonoBehaviour
{
    const float Width = 260f;
    RectTransform root, fill, sun;
    TMPro.TextMeshProUGUI label;

    void Start()
    {
        if (UIRoot.Instance == null) return;
        var bg = UIFactory.CreatePanel("DayClock", UIRoot.Instance.HudLayer, new Color(0.12f, 0.1f, 0.08f, 0.55f));
        bg.raycastTarget = false;
        root = bg.rectTransform;
        // Üst çubuk 64 px yüksekliğinde ve "Gün" yazısı ortanın biraz sağında (HUDController'daki yerine göre)
        UIFactory.Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(110f, -80f), new Vector2(Width, 14f));

        var f = UIFactory.CreatePanel("Fill", root, new Color(1f, 0.78f, 0.25f, 0.95f));
        f.raycastTarget = false;
        fill = f.rectTransform;
        fill.anchorMin = new Vector2(0f, 0f); fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;

        var s = UIFactory.CreatePanel("Sun", root, Color.white);
        s.sprite = SunSprite(); s.raycastTarget = false;
        sun = s.rectTransform;
        sun.anchorMin = sun.anchorMax = new Vector2(0f, 0.5f);
        sun.sizeDelta = new Vector2(26f, 26f);

        label = UIFactory.CreateText("Label", root, "", 16f, TMPro.TextAlignmentOptions.Left);
        label.raycastTarget = false;
        UIFactory.Place(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(150f, 24f));
    }

    void OnDestroy() { if (root != null) Destroy(root.gameObject); }

    void Update()
    {
        var tm = TimeManager.Instance;
        if (root == null) return;
        root.gameObject.SetActive(tm != null);
        if (tm == null) return;

        float p = Mathf.Clamp01(tm.DayProgress);
        fill.sizeDelta = new Vector2(Width * p, 0f);
        sun.anchoredPosition = new Vector2(Width * p, Mathf.Sin(p * Mathf.PI) * 6f);   // hafif bir yay çizerek ilerler
        sun.localEulerAngles = new Vector3(0f, 0f, -Time.unscaledTime * 20f);

        // Kalan gerçek süre (zaman hızlandırılınca kısalır, oyun durunca "durdu" yazar)
        float mult = tm.TimeMultiplier;
        if (mult <= 0.001f) { label.text = "Zaman durdu"; return; }
        int left = Mathf.CeilToInt((1f - p) * tm.DayLengthSeconds / mult);
        label.text = $"Yeni güne {left / 60}:{left % 60:00}";
    }

    static Sprite sunSprite;

    // Koddan çizilen küçük güneş: sarı daire ve ışınlar
    static Sprite SunSprite()
    {
        if (sunSprite != null) return sunSprite;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.Clamp01((Mathf.Cos(ang * 8f) - 0.55f) * 4f) * Mathf.Clamp01((0.95f - d) * 10f) * (d > 0.55f ? 1f : 0f);
                float disc = Mathf.Clamp01((0.52f - d) * n / 2f);
                Color c = Color.Lerp(new Color(1f, 0.7f, 0.15f), new Color(1f, 0.93f, 0.4f), Mathf.Clamp01(1f - d * 1.6f));
                c.a = Mathf.Max(disc, ray);
                px[y * n + x] = c;
            }
        tex.SetPixels(px); tex.Apply();
        return sunSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }
}
