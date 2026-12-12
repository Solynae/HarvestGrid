using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 3. Kişi – Depo paneli (Silo + Ambar tek panelde).
// B tuşu ya da sağdaki "Depo (B)" butonu ile açılıp kapanır.
// Her ürün için resmi, toplam adedi ve tazelik dağılımı renkli gösterilir:
// yeşil = taze, sarı = bayatlıyor (%60 fiyat), kahverengi = bozuk (satılamaz, komposta).
// Veriler InventoryManager'dan (2. Kişi) okunur; panel sadece gösterir, hiçbir şeyi değiştirmez.
public class StoragePanel : MonoBehaviour
{
    private GameObject panel;
    private RectTransform panelRect;
    private TextMeshProUGUI header;   // başlık ve doluluk
    private TextMeshProUGUI emptyText;

    // Her ürün türü için bir satır: solda ürün resmi, yanında adet ve tazelik yazısı
    private GameObject[] rows;
    private Image[] rowIcons;
    private TextMeshProUGUI[] rowTexts;

    private const float HeaderHeight = 100f;
    private const float RowHeight = 46f;
    private const float IconSize = 34f;
    private bool dirty = true;

    private void OnEnable()
    {
        GameEvents.OnItemsChanged += MarkDirty;
        GameEvents.OnDayStarted += HandleDay; // yeni günde tazelik değişir
    }

    private void OnDisable()
    {
        GameEvents.OnItemsChanged -= MarkDirty;
        GameEvents.OnDayStarted -= HandleDay;
    }

    private void MarkDirty() => dirty = true;
    private void HandleDay(WeatherType today, WeatherType tomorrow) => dirty = true;

    private void Start()
    {
        Transform layer = UIRoot.Instance.HudLayer;

        // Açma/kapama butonu: sağ kenarda
        Button toggle = UIFactory.CreateButton("StorageButton", layer, "Depo (B)", 22f, Toggle);
        UIFactory.Place((RectTransform)toggle.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -90f), new Vector2(150f, 48f));

        Image background = UIFactory.CreateStyledPanel("StoragePanel", layer);
        UIFactory.Place(background.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -150f), new Vector2(460f, 520f));
        panel = background.gameObject;
        panelRect = background.rectTransform;

        header = UIFactory.CreateText("Header", panel.transform, "", 24f, TextAlignmentOptions.TopLeft);
        UIFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(420f, HeaderHeight - 16f));
        header.rectTransform.pivot = new Vector2(0f, 1f);

        emptyText = UIFactory.CreateText("Empty", panel.transform, "Depo boş.", 22f, TextAlignmentOptions.TopLeft);
        UIFactory.Place(emptyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -HeaderHeight), new Vector2(420f, RowHeight));
        emptyText.rectTransform.pivot = new Vector2(0f, 1f);

        // Her ürün türü için satırı baştan bir kez oluştur; Refresh'te sadece göster/gizle ve yerleştir
        int typeCount = System.Enum.GetValues(typeof(ItemType)).Length;
        rows = new GameObject[typeCount];
        rowIcons = new Image[typeCount];
        rowTexts = new TextMeshProUGUI[typeCount];
        for (int t = 0; t < typeCount; t++)
        {
            RectTransform row = UIFactory.CreateRect($"Row_{(ItemType)t}", panel.transform);
            UIFactory.Place(row, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, RowHeight));
            row.pivot = new Vector2(0f, 1f);

            Image icon = UIFactory.CreatePanel("Icon", row, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(IconSize, IconSize));
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);

            TextMeshProUGUI text = UIFactory.CreateText("Text", row, "", 22f, TextAlignmentOptions.Left);
            UIFactory.Stretch(text.rectTransform);
            text.margin = new Vector4(IconSize + 10f, 0f, 0f, 0f);

            rows[t] = row.gameObject;
            rowIcons[t] = icon;
            rowTexts[t] = text;
            row.gameObject.SetActive(false);
        }

        panel.SetActive(false);
    }

    private void Update()
    {
        if (!MenuPanel.IsOpen && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame) Toggle();

        if (panel != null && panel.activeSelf && dirty)
        {
            dirty = false;
            Refresh();
        }
    }

    public void Toggle()
    {
        if (panel == null) return;
        panel.SetActive(!panel.activeSelf);
        dirty = true;
    }

    private void Refresh()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null)
        {
            header.text = "Depo bulunamadı.";
            return;
        }

        // Her ürün türü için taze / bayat / bozuk adetleri
        int typeCount = rows.Length;
        int[,] counts = new int[typeCount, 3];
        foreach (ItemBatch batch in inv.Batches)
        {
            counts[(int)batch.type, (int)inv.GetFreshness(batch)] += batch.amount;
        }

        header.text = "<b>DEPO</b>\n" +
            $"Silo: {inv.GetUsed(StorageType.Silo)}/{inv.GetCapacity(StorageType.Silo)}   Ambar: {inv.GetUsed(StorageType.Barn)}/{inv.GetCapacity(StorageType.Barn)}";

        // Ürünü olan satırları alt alta diz, olmayanları gizle
        int shown = 0;
        for (int t = 0; t < typeCount; t++)
        {
            int fresh = counts[t, (int)Freshness.Fresh];
            int aging = counts[t, (int)Freshness.Aging];
            int spoiled = counts[t, (int)Freshness.Spoiled];
            int total = fresh + aging + spoiled;

            rows[t].SetActive(total > 0);
            if (total == 0) continue;

            ItemType type = (ItemType)t;
            Sprite sprite = UIFactory.ItemIcon(type);
            rowIcons[t].sprite = sprite;
            rowIcons[t].enabled = sprite != null;

            StringBuilder sb = new StringBuilder();
            sb.Append($"<b>{UIFactory.ItemName(type)}: {total}</b>   ");
            if (fresh > 0) sb.Append(Colored(UIFactory.FreshColor, $"{fresh} taze  "));
            if (aging > 0) sb.Append(Colored(UIFactory.AgingColor, $"{aging} bayat  "));
            if (spoiled > 0) sb.Append(Colored(UIFactory.SpoiledColor, $"{spoiled} bozuk"));
            rowTexts[t].text = sb.ToString();

            ((RectTransform)rows[t].transform).anchoredPosition = new Vector2(20f, -HeaderHeight - shown * RowHeight);
            shown++;
        }

        emptyText.gameObject.SetActive(shown == 0);

        // Panel, satır sayısına göre uzayıp kısalır
        int lines = Mathf.Max(shown, 1);
        panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, HeaderHeight + lines * RowHeight + 20f);
    }

    // TextMeshPro'nun renk etiketi: <color=#RRGGBB>yazı</color>
    private static string Colored(Color color, string text)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
