using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 3. Kişi – Arayüzün kökü.
// Oyun başlarken ekranı kaplayan tek bir Canvas oluşturur. Diğer UI script'leri
// (HUD, Toast, Depo paneli, Menü, baloncuklar) kendi parçalarını bu Canvas'ın katmanlarına ekler.
// Katmanların sırası çizim sırasıdır: sonra eklenen üstte görünür.
public class UIRoot : MonoBehaviour
{
    public static UIRoot Instance { get; private set; }

    [Header("Tema (boş bırakılırsa düz renkler kullanılır)")]
    [Tooltip("Tüm arayüz yazılarının fontu (TextMeshPro Font Asset).")]
    [SerializeField] private TMP_FontAsset font;
    [Tooltip("Panellerin arka plan görseli. Sprite Editor'da kenarlıkları (Border) ayarlanmış olmalı.")]
    [SerializeField] private Sprite panelSprite;
    [Tooltip("Butonların görseli. Sprite Editor'da kenarlıkları (Border) ayarlanmış olmalı.")]
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private Color textColor = Color.white;
    [Tooltip("Panel görselinin boyanacağı renk (açık gri görsel bu renge döner).")]
    [SerializeField] private Color panelTint = new Color(0.20f, 0.30f, 0.20f, 0.92f);

    public Canvas Canvas { get; private set; }
    public RectTransform WorldLayer { get; private set; } // dünya üstü baloncuklar (en altta)
    public RectTransform HudLayer { get; private set; }   // HUD, hotbar, depo paneli
    public RectTransform ToastLayer { get; private set; } // bildirimler
    public RectTransform MenuLayer { get; private set; }  // menü (en üstte)

    // Fare bir UI elemanının üstünde mi? InteractionManager buna bakıp dünyaya tıklamayı engeller.
    public static bool IsPointerOverUI =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Tema ayarlarını UIFactory'ye ver: bundan sonra oluşturulan her panel/yazı bunları kullanır
        UIFactory.Font = font;
        UIFactory.PanelSprite = panelSprite;
        UIFactory.ButtonSprite = buttonSprite;
        UIFactory.TextColor = textColor;
        UIFactory.PanelTint = panelTint;

        RemoveStaleChildren();
        CreateCanvas();
        CreateEventSystemIfMissing();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Güvenlik: prefab yanlışlıkla Play modundayken kaydedilirse, kodun oluşturduğu
    // Canvas ve EventSystem prefab'ın içinde kalır ve ekranda iki kopya görünür.
    // Bu yüzden başlarken eski kopyaları siliyoruz; arayüzü her zaman kod yeniden kurar.
    private void RemoveStaleChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.name == "UI_Canvas" || child.name == "EventSystem")
                DestroyImmediate(child);
        }
    }

    private void CreateCanvas()
    {
        GameObject go = new GameObject("UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        Canvas = go.GetComponent<Canvas>();
        Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        Canvas.sortingOrder = 10;

        // 1920x1080'e göre tasarlanır, farklı çözünürlüklerde orantılı büyür/küçülür
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        WorldLayer = CreateLayer("WorldLayer");
        HudLayer = CreateLayer("HudLayer");
        ToastLayer = CreateLayer("ToastLayer");
        MenuLayer = CreateLayer("MenuLayer");
    }

    private RectTransform CreateLayer(string name)
    {
        RectTransform layer = UIFactory.CreateRect(name, Canvas.transform);
        UIFactory.Stretch(layer);
        return layer;
    }

    // Butonların tıklanabilmesi için sahnede bir EventSystem olmalı.
    // Proje yeni Input System kullandığı için InputSystemUIInputModule eklenir.
    private void CreateEventSystemIfMissing()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.transform.SetParent(transform, false);
    }
}
