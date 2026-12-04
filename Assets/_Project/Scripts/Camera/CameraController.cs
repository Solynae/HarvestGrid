using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Harvest Grid - 3. Kisi
// Izometrik ortografik kamera:
//  - WASD / ok tuslari ile kaydirma
//  - Fare ekran kenarina gelince kaydirma (sadece pencere odakliyken)
//  - Fare tekerlegi ile zoom
//  - Harita sinirlari (kameranin baktigi zemin noktasi sinirlar icinde kalir)
// Main Camera'ya eklenir. Konumu ve acisi Play'e basinca otomatik ayarlanir.
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [Header("Izometrik aci")]
    [SerializeField] private float pitch = 30f;
    [SerializeField] private float yaw = 45f;
    [SerializeField] private float distance = 40f;
    [SerializeField] private Vector3 startFocus = Vector3.zero;

    [Header("Kaydirma")]
    [SerializeField] private float panSpeed = 15f;
    [SerializeField] private bool edgeScroll = true;
    [SerializeField] private float edgeSize = 15f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 1.5f;
    [SerializeField] private float minZoom = 4f;
    [SerializeField] private float maxZoom = 15f;
    [SerializeField] private float startZoom = 8f;

    [Header("Harita sinirlari (zemindeki X ve Z)")]
    [SerializeField] private Vector2 minBounds = new Vector2(-25f, -25f);
    [SerializeField] private Vector2 maxBounds = new Vector2(25f, 25f);

    private Camera cam;
    private Vector3 focus;

    private void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = startZoom;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        focus = startFocus;
        ApplyPosition();
    }

    private void LateUpdate()
    {
        // Pause'da (timeScale = 0) da calissin diye unscaled zaman kullanilir.
        float dt = Time.unscaledDeltaTime;

        Vector2 move = ReadKeyboardMove();
        if (edgeScroll) move += ReadEdgeMove();
        move = Vector2.ClampMagnitude(move, 1f);

        // Kameranin yatay yonleri: W ekranda yukari, D ekranda saga gider.
        Vector3 right = transform.right; right.y = 0f; right.Normalize();
        Vector3 forward = transform.forward; forward.y = 0f; forward.Normalize();

        // Uzaklastikca kaydirma hizlanir, yakinlastikca yavaslar.
        float zoomFactor = cam.orthographicSize / startZoom;
        focus += (right * move.x + forward * move.y) * panSpeed * zoomFactor * dt;

        float scroll = ReadScroll();
        if (Mathf.Abs(scroll) > 0.01f)
        {
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll * zoomSpeed, minZoom, maxZoom);
        }

        focus.x = Mathf.Clamp(focus.x, minBounds.x, maxBounds.x);
        focus.z = Mathf.Clamp(focus.z, minBounds.y, maxBounds.y);
        ApplyPosition();
    }

    private void ApplyPosition()
    {
        transform.position = focus - transform.forward * distance;
    }

    private Vector2 ReadKeyboardMove()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;
        float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    private Vector2 ReadEdgeMove()
    {
        if (!Application.isFocused) return Vector2.zero;

        Vector2 mouse;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return Vector2.zero;
        mouse = Mouse.current.position.ReadValue();
#else
        mouse = Input.mousePosition;
#endif
        // Fare oyun penceresinin disindaysa kaydirma yapma.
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
        float raw;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return 0f;
        raw = Mouse.current.scroll.ReadValue().y;
#else
        raw = Input.mouseScrollDelta.y;
#endif
        // Bazi platformlar bir tekerlek adimini 120 olarak verir; -1..1 araligina cekilir.
        if (Mathf.Abs(raw) > 1f) raw /= 120f;
        return Mathf.Clamp(raw, -1f, 1f);
    }

    // Sahne gorunumunde harita sinirlarini sari bir kutu olarak gosterir.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((minBounds.x + maxBounds.x) * 0.5f, 0f, (minBounds.y + maxBounds.y) * 0.5f);
        Vector3 size = new Vector3(maxBounds.x - minBounds.x, 0.1f, maxBounds.y - minBounds.y);
        Gizmos.DrawWireCube(center, size);
    }
}
