using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 3. Kişi – Depo paneli (Silo + Ambar tek panelde).
// B tuşu ya da sağdaki "Depo (B)" butonu ile açılıp kapanır.
// Her ürün için toplam adet ve tazelik dağılımı renkli gösterilir:
// yeşil = taze, sarı = bayatlıyor (%60 fiyat), kahverengi = bozuk (satılamaz, komposta).
// Veriler InventoryManager'dan (2. Kişi) okunur; panel sadece gösterir, hiçbir şeyi değiştirmez.
public class StoragePanel : MonoBehaviour
{
    private GameObject panel;
    private TextMeshProUGUI content;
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

        Image background = UIFactory.CreatePanel("StoragePanel", layer, UIFactory.PanelColor);
        UIFactory.Place(background.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -150f), new Vector2(440f, 520f));
        panel = background.gameObject;

        content = UIFactory.CreateText("Content", panel.transform, "", 24f, TextAlignmentOptions.TopLeft);
        UIFactory.Stretch(content.rectTransform);
        content.margin = new Vector4(20f, 16f, 20f, 16f);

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
            content.text = "Depo bulunamadı.";
            return;
        }

        // Her ürün türü için taze / bayat / bozuk adetleri
        int typeCount = System.Enum.GetValues(typeof(ItemType)).Length;
        int[,] counts = new int[typeCount, 3];
        foreach (ItemBatch batch in inv.Batches)
        {
            counts[(int)batch.type, (int)inv.GetFreshness(batch)] += batch.amount;
        }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<b>DEPO</b>");
        sb.AppendLine($"Silo: {inv.GetUsed(StorageType.Silo)}/{inv.GetCapacity(StorageType.Silo)}   Ambar: {inv.GetUsed(StorageType.Barn)}/{inv.GetCapacity(StorageType.Barn)}");
        sb.AppendLine();

        bool empty = true;
        for (int t = 0; t < typeCount; t++)
        {
            int fresh = counts[t, (int)Freshness.Fresh];
            int aging = counts[t, (int)Freshness.Aging];
            int spoiled = counts[t, (int)Freshness.Spoiled];
            int total = fresh + aging + spoiled;
            if (total == 0) continue;

            empty = false;
            sb.Append($"{UIFactory.ItemName((ItemType)t)}: {total}   ");
            if (fresh > 0) sb.Append(Colored(UIFactory.FreshColor, $"{fresh} taze  "));
            if (aging > 0) sb.Append(Colored(UIFactory.AgingColor, $"{aging} bayat  "));
            if (spoiled > 0) sb.Append(Colored(UIFactory.SpoiledColor, $"{spoiled} bozuk"));
            sb.AppendLine();
        }

        if (empty) sb.AppendLine("Depo boş.");
        content.text = sb.ToString();
    }

    // TextMeshPro'nun renk etiketi: <color=#RRGGBB>yazı</color>
    private static string Colored(Color color, string text)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
