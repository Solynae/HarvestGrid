using UnityEngine;
using UnityEngine.Events;

// Ekranın ortasında iki seçenekli küçük bir pencere (ör. sandık depoya sığmayınca).
// Zeynep'in UIFactory / UIRoot yardımcılarıyla, menüyle aynı görünümde çizilir.
public static class RewardChoicePopup
{
    static GameObject current;
    static Object owner;

    public static bool IsOpen => current != null;

    public static void Show(string message, string aLabel, UnityAction a, string bLabel, UnityAction b, Object who = null)
    {
        Close();
        if (UIRoot.Instance == null) { a?.Invoke(); return; }   // UI yoksa ilk seçeneği uygula

        var dim = UIFactory.CreatePanel("RewardChoice", UIRoot.Instance.MenuLayer, new Color(0f, 0f, 0f, 0.45f));
        UIFactory.Stretch(dim.rectTransform);
        current = dim.gameObject;
        owner = who;

        var box = UIFactory.CreateStyledPanel("Box", dim.transform);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 310f));

        var text = UIFactory.CreateText("Message", box.transform, message, 26f);
        UIFactory.Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(490f, 180f));

        var ba = UIFactory.CreateButton("OptionA", box.transform, aLabel, 24f, () => { Close(); a?.Invoke(); });
        UIFactory.Place((RectTransform)ba.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-128f, 26f), new Vector2(236f, 64f));

        var bb = UIFactory.CreateButton("OptionB", box.transform, bLabel, 24f, () => { Close(); b?.Invoke(); });
        UIFactory.Place((RectTransform)bb.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(128f, 26f), new Vector2(236f, 64f));
    }

    public static void Close()
    {
        if (current != null) Object.Destroy(current);
        current = null;
        owner = null;
    }

    // Pencereyi açan sandık yok olursa pencere de kapansın
    public static void CloseIfOwner(Object who)
    {
        if (owner != null && owner == who) Close();
    }
}
