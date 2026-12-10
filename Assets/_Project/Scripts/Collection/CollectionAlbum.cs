using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Koleksiyon albümü: C tuşuyla açılıp kapanır. Kartlar yan yana; toplanmayan parçalar karanlık.
// Zeynep'in UIFactory / UIRoot yardımcılarıyla, menüyle aynı görünümde çizilir.
public class CollectionAlbum : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] Vector2 cardSize = new Vector2(210f, 280f);
    [SerializeField] float spacing = 28f;

    GameObject root;

    void OnEnable() => CollectionManager.OnChanged += Refresh;
    void OnDisable() => CollectionManager.OnChanged -= Refresh;

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.cKey.wasPressedThisFrame) return;
        if (MenuPanel.IsOpen || ZesnaGuide.IsShowing) return; // Zesna konuşurken (isim yazarken C basılabilir) açılmasın
        if (IsOpen) Close(); else Open();
    }

    public void Open()
    {
        if (UIRoot.Instance == null || CollectionManager.Instance == null) return;
        IsOpen = true;
        Build();
    }

    public void Close()
    {
        IsOpen = false;
        if (root != null) Destroy(root);
        root = null;
    }

    void Refresh() { if (IsOpen) Build(); }

    void Build()
    {
        if (root != null) Destroy(root);
        var cm = CollectionManager.Instance;
        int n = cm.cards != null ? cm.cards.Length : 0;

        var dim = UIFactory.CreatePanel("CollectionAlbum", UIRoot.Instance.MenuLayer, new Color(0f, 0f, 0f, 0.5f));
        UIFactory.Stretch(dim.rectTransform);
        root = dim.gameObject;

        float width = n * cardSize.x + (n + 1) * spacing;
        var box = UIFactory.CreateStyledPanel("Box", dim.transform);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Mathf.Max(width, 500f), cardSize.y + 260f));

        var title = UIFactory.CreateText("Title", box.transform, "Koleksiyon Albümü", 34f);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(600f, 50f));

        for (int i = 0; i < n; i++)
        {
            float x = -width / 2f + spacing + i * (cardSize.x + spacing) + cardSize.x / 2f;
            BuildCard(box.transform, cm, i, new Vector2(x, 40f));
        }

        var hint = UIFactory.CreateText("Hint", box.transform,
            $"Bazı günler çiftlikte yapboz parçaları saklanıyor (günde 0-2). İtibarın en az {cm.MinReputation} olmalı. Tamamlanan kartları köydeki Koleksiyoncu'ya satabilirsin.", 18f);
        UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(Mathf.Max(width, 500f) - 60f, 44f));

        var close = UIFactory.CreateButton("Close", box.transform, "Kapat (C)", 22f, Close);
        UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(180f, 44f));
    }

    void BuildCard(Transform parent, CollectionManager cm, int i, Vector2 pos)
    {
        var card = cm.cards[i];
        int have = cm.GetPieces(i), need = cm.piecesPerCard;
        bool owned = cm.IsOwned(i);

        var frame = UIFactory.CreateRect("Card" + i, parent);
        UIFactory.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, cardSize);

        var img = frame.gameObject.AddComponent<Image>();
        img.sprite = card.image;
        img.preserveAspect = true;
        img.color = owned || have > 0 ? Color.white : new Color(0.35f, 0.35f, 0.35f, 1f);

        // Eksik parçaların üstüne karanlık örtü: üstte 3, altta 2 parça (5 parça için); genel olarak 2 sıra
        if (!owned)
        {
            int top = Mathf.CeilToInt(need / 2f), bottom = need - top;
            for (int p = have; p < need; p++)
            {
                bool isTop = p < top;
                int cols = isTop ? top : bottom;
                int col = isTop ? p : p - top;
                var cover = UIFactory.CreatePanel("Missing" + p, frame, new Color(0.08f, 0.1f, 0.08f, 0.82f));
                var rt = cover.rectTransform;
                rt.anchorMin = new Vector2(col / (float)cols, isTop ? 0.5f : 0f);
                rt.anchorMax = new Vector2((col + 1) / (float)cols, isTop ? 1f : 0.5f);
                rt.offsetMin = new Vector2(1f, 1f);
                rt.offsetMax = new Vector2(-1f, -1f);
                var q = UIFactory.CreateText("Q", cover.transform, "?", 40f);
                UIFactory.Stretch(q.rectTransform);
            }
        }

        string status = owned ? "<color=#8FE08F>Tamamlandı ✓</color>" : $"{have}/{need}";
        var label = UIFactory.CreateText("Label", frame, $"{card.title}\n<size=80%>{status}</size>", 20f);
        UIFactory.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(cardSize.x + 20f, 56f));
    }
}
