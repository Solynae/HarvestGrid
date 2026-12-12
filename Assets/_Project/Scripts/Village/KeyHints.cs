using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Kısayollar (2. Kişi): sol altta küçük bir "Kısayollar (H)" düğmesi. Basınca (ya da H ile) bütün tuşların listesi açılır.
// Köyde ve sahilde de çalışır. VillagePanel bu bileşeni kendi objesine ekler, sahneye koymaya gerek yok.
public class KeyHints : MonoBehaviour
{
    static readonly string[][] Sections =
    {
        new[] { "Çiftlik",
            "Sol tık|Ek, topla, binaya tıkla",
            "Sağ tık|Bina bilgisi, aracı bırak",
            "1 – 6|Tohum / gübre seç (0: bırak)",
            "WASD, oklar|Kamerayı kaydır (sağ tıkla sürükle de olur)",
            "Fare tekerleği|Yakınlaş / uzaklaş",
            "B|Depo",
            "C|Koleksiyon albümü",
            "V|Köye git / çiftliğe dön",
            "Esc|Menü" },
        new[] { "Köy ve sahil",
            "A / D, oklar|Sahneler arasında geç",
            "Boşluk|Olta at / çek (sahilde)",
            "V|Köyden çiftliğe dön" },
        new[] { "Konuşmalar",
            "Enter, tık|Devam et" },
    };

    Button openButton;
    GameObject panel;

    void Start()
    {
        if (UIRoot.Instance == null) return;
        openButton = UIFactory.CreateButton("KeyHintsButton", UIRoot.Instance.HudLayer, "Kısayollar (H)", 18f, Toggle);
        UIFactory.Place((RectTransform)openButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(170f, 40f));
    }

    void OnDestroy()
    {
        if (openButton != null) Destroy(openButton.gameObject);
        if (panel != null) Destroy(panel);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.hKey.wasPressedThisFrame && !MenuPanel.IsOpen) Toggle();
        if (panel != null && kb.escapeKey.wasPressedThisFrame) Close();
    }

    void Toggle()
    {
        if (panel != null) Close(); else Open();
    }

    void Close()
    {
        if (panel != null) Destroy(panel);
        panel = null;
    }

    void Open()
    {
        if (UIRoot.Instance == null) return;
        // Menü katmanında: köy ve sahil ekranlarının da üstünde görünsün
        var box = UIFactory.CreateStyledPanel("KeyHints", UIRoot.Instance.MenuLayer);
        panel = box.gameObject;
        panel.transform.SetAsLastSibling();

        int rows = 0;
        foreach (var s in Sections) rows += s.Length + 1;
        float rowH = 30f, height = 70f + rows * rowH;
        UIFactory.Place(box.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 70f), new Vector2(560f, height));

        var title = UIFactory.CreateText("Title", box.transform, "Kısayollar", 26f);
        title.fontStyle = TMPro.FontStyles.Bold;
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(500f, 40f));

        var close = UIFactory.CreateButton("Close", box.transform, "X", 20f, Close);
        UIFactory.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(40f, 36f));

        float y = -60f;
        foreach (var s in Sections)
        {
            var head = UIFactory.CreateText("Section", box.transform, s[0], 20f, TMPro.TextAlignmentOptions.Left);
            head.fontStyle = TMPro.FontStyles.Bold;
            head.color = new Color(1f, 0.85f, 0.45f);
            UIFactory.Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, y - 6f), new Vector2(500f, rowH));
            y -= rowH;
            for (int i = 1; i < s.Length; i++)
            {
                var parts = s[i].Split('|');
                var key = UIFactory.CreateText("Key", box.transform, parts[0], 18f, TMPro.TextAlignmentOptions.Left);
                key.fontStyle = TMPro.FontStyles.Bold;
                UIFactory.Place(key.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(160f, rowH));
                var what = UIFactory.CreateText("What", box.transform, parts[1], 18f, TMPro.TextAlignmentOptions.Left);
                UIFactory.Place(what.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(200f, y), new Vector2(340f, rowH));
                y -= rowH;
            }
        }
    }
}
