using UnityEngine;
using UnityEngine.InputSystem;

// 3. Kişi – İzometrik ortografik kamera.
//  - WASD / ok tuşları ile kaydırma
//  - Fare ekran kenarına gelince kaydırma (sadece pencere odaklıyken)
//  - Sağ tuşla sürükleyerek kaydırma (sol tuş seçme/tıklama içindir)
//  - Fare tekerleği ile zoom
//  - Harita sınırları: kameranın baktığı zemin noktası grid'in (0–24) içinde kalır
// Main Camera'ya eklenir. Açısı ve konumu Play'e basınca otomatik ayarlanır.
// Proje sadece yeni Input System kullanıyor (Keyboard.current, Mouse.current).
// Menü açıkken kamera hareket etmez.
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [Header("İzometrik açı")]
    [Tooltip("Kameranın yere bakış açısı. 45–55 arası gökyüzünü ekrandan çıkarır. Play modunda da değiştirilebilir.")]
    [Range(20f, 80f)] [SerializeField] private float pitch = 50f;
    [SerializeField] private float yaw = 45f;
    [SerializeField] private float distance = 40f;
    [Tooltip("Oyun başında kameranın baktığı zemin noktası (24x24 grid'in ortası).")]
    [SerializeField] private Vector3 startFocus = new Vector3(12f, 0f, 12f);

    [Header("Kaydırma")]
    [SerializeField] private float panSpeed = 15f;
    [SerializeField] private bool edgeScroll = true;
    [SerializeField] private float edgeSize = 15f;

    [Header("Zoom (ortografik boyut)")]
    [SerializeField] private float zoomSpeed = 1.5f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 16f;
    [SerializeField] private float startZoom = 12f;

    [Header("Harita sınırları (zemindeki X ve Z)")]
    [SerializeField] private Vector2 minBounds = new Vector2(0f, 0f);
    [SerializeField] private Vector2 maxBounds = new Vector2(24f, 24f);
    [Tooltip("Zoom büyüdükçe sınırlar bu oranda içeri çekilir, böylece ekranın kenarında haritanın dışı görünmez. 0 = kapalı.")]
    [SerializeField] private float boundsMarginPerZoom = 0.7f;

    [Header("Arka plan")]
    [Tooltip("Açıkken gökyüzü yerine düz renk kullanılır; kenarda bir boşluk kalsa bile gök görünmez.")]
    [SerializeField] private bool solidBackground = true;
    [SerializeField] private Color backgroundColor = new Color(0.16f, 0.30f, 0.16f);

    private Camera cam;
    private Vector3 focus;
    private bool dragging;
    private Vector2 lastMouse;
    private Vector2 rightDownPos;
    private bool rightDragged;

    // Sağ tuş sürüklenmeden bırakıldıysa "sağ tık" sayılır (bina bilgisi, aracı bırakma).
    // Sürükleyip kamerayı kaydırınca sağ tık sayılmaz.
    public static bool RightClickThisFrame
    {
        get
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            if (Instance == null) return mouse.rightButton.wasPressedThisFrame;
            return mouse.rightButton.wasReleasedThisFrame && !Instance.rightDragged;
        }
    }

    private void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = startZoom;
        if (solidBackground)
        {
            cam.clearFlags = CameraClearFlags.SolidColor; // gökyüzü yerine düz renk
            cam.backgroundColor = backgroundColor;
        }
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        focus = startFocus;
        ApplyPosition();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void LateUpdate()
    {
        if (MenuPanel.IsOpen) return;

        // Kamera oyun zamanına bağlı değil (pause'da da gezilebilsin): unscaled zaman
        float dt = Time.unscaledDeltaTime;

        Vector2 move = ReadKeyboardMove();
        if (edgeScroll) move += ReadEdgeMove();
        move = Vector2.ClampMagnitude(move, 1f);

        // Kameranın yatay yönleri: W ekranda yukarı, D ekranda sağa gider
        Vector3 right = transform.right; right.y = 0f; right.Normalize();
        Vector3 forward = transform.forward; forward.y = 0f; forward.Normalize();

        // Uzaklaştıkça kaydırma hızlanır, yakınlaştıkça yavaşlar
        float zoomFactor = cam.orthographicSize / startZoom;
        focus += (right * move.x + forward * move.y) * panSpeed * zoomFactor * dt;

        HandleDrag(right, forward);

        float scroll = ReadScroll();
        if (Mathf.Abs(scroll) > 0.01f)
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll * zoomSpeed, minZoom, maxZoom);

        // Uzaklaştıkça ekran daha geniş alan gösterir; sınırları o kadar içeri çekiyoruz
        float margin = cam.orthographicSize * boundsMarginPerZoom;
        focus.x = ClampWithMargin(focus.x, minBounds.x, maxBounds.x, margin);
        focus.z = ClampWithMargin(focus.z, minBounds.y, maxBounds.y, margin);
        ApplyPosition();
    }

    // Sağ tuşa basıp sürükleyince kamera kayar (strateji oyunlarındaki gibi). Sol tuş sadece seçer.
    private void HandleDrag(Vector3 right, Vector3 forward)
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 position = mouse.position.ReadValue();

        if (mouse.rightButton.wasPressedThisFrame)
        {
            // UI'ın üstünde başlayan basış sürükleme değildir
            dragging = !UIRoot.IsPointerOverUI;
            rightDragged = false;
            rightDownPos = position;
            lastMouse = position;
        }

        if (!mouse.rightButton.isPressed) dragging = false;
        if (!dragging) return;

        // Birkaç pikselden fazla kaydıysa bu bir sürüklemedir, bırakınca sağ tık sayılmaz
        if ((position - rightDownPos).sqrMagnitude > 36f) rightDragged = true;

        Vector2 delta = position - lastMouse;
        lastMouse = position;

        // Ekrandaki 1 pikselin dünyada kaç birim olduğu
        float unitsPerPixel = 2f * cam.orthographicSize / Screen.height;

        // Zemin eğik göründüğü için dikey harekette açının sinüsüne bölünür.
        // Eksi işareti: zemin fareyle birlikte hareket etsin diye kamera ters yöne gider
        focus -= right * (delta.x * unitsPerPixel);
        focus -= forward * (delta.y * unitsPerPixel / Mathf.Sin(pitch * Mathf.Deg2Rad));
    }

    // Değeri [min+margin, max-margin] arasında tutar. Pay haritadan büyükse haritanın ortasına sabitler.
    private static float ClampWithMargin(float value, float min, float max, float margin)
    {
        float low = min + margin;
        float high = max - margin;
        if (low > high) return (min + max) * 0.5f;
        return Mathf.Clamp(value, low, high);
    }

    // Kamerayı odak noktasından "distance" kadar geriye, bakış yönünün tersine koyar
    private void ApplyPosition()
    {
        // Açı her karede uygulanır; böylece Play modunda Inspector'dan Pitch değiştirilince hemen görünür
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = focus - transform.forward * distance;
    }

    private Vector2 ReadKeyboardMove()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
    }

    private Vector2 ReadEdgeMove()
    {
        if (!Application.isFocused || Mouse.current == null) return Vector2.zero;

        Vector2 mouse = Mouse.current.position.ReadValue();

        // Fare oyun penceresinin dışındaysa kaydırma yapma
        if (mouse.x < 0f || mouse.y < 0f || mouse.x > Screen.width || mouse.y > Screen.height)
            return Vector2.zero;

        Vector2 move = Vector2.zero;
        if (mouse.x <= edgeSize) move.x = -1f;
        else if (mouse.x >= Screen.width - edgeSize) move.x = 1f;
        if (mouse.y <= edgeSize) move.y = -1f;
        else if (mouse.y >= Screen.height - edgeSize) move.y = 1f;
        return move;
    }

    private float ReadScroll()
    {
        if (Mouse.current == null) return 0f;

        float raw = Mouse.current.scroll.ReadValue().y;
        // Bazı platformlar bir tekerlek adımını 120 olarak verir; -1..1 aralığına çekilir
        if (Mathf.Abs(raw) > 1f) raw /= 120f;
        return Mathf.Clamp(raw, -1f, 1f);
    }

    // Sahne görünümünde harita sınırlarını sarı bir kutu olarak gösterir (kamera seçiliyken)
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((minBounds.x + maxBounds.x) * 0.5f, 0f, (minBounds.y + maxBounds.y) * 0.5f);
        Vector3 size = new Vector3(maxBounds.x - minBounds.x, 0.1f, maxBounds.y - minBounds.y);
        Gizmos.DrawWireCube(center, size);
    }
}
