using UnityEngine;

// Pervane gibi parçaları kendi ekseni etrafında döndürür (helikopterin ana pervanesi).
// onlyWhileMoving açıksa: araç hareket ederken döner, durunca yavaşlayıp durur,
// tekrar hareket etmeye başlayınca hızlanır. Oyun hızına bağlı (TimeManager.GameDeltaTime).
public class Spinner : MonoBehaviour
{
    [SerializeField] Vector3 axis = Vector3.up;       // ana pervane: Y
    [SerializeField] float degreesPerSecond = 900f;   // tam hızda saniyede kaç derece

    [Header("Sadece hareket ederken dön")]
    [SerializeField] bool onlyWhileMoving = true;
    [SerializeField] float spinUpTime = 0.5f;         // durmuşken tam hıza çıkma süresi
    [SerializeField] float spinDownTime = 1.5f;       // tam hızdan durma süresi

    float speedFactor = 1f;   // 0 = duruyor, 1 = tam hız
    Vector3 lastPos;

    void OnEnable()
    {
        lastPos = transform.position;
        speedFactor = 1f;     // araç her seferinde havadan, dönerek gelir
    }

    void Update()
    {
        float dt = TimeManager.GameDeltaTime;
        if (dt <= 0f) return; // oyun duraklatıldı

        if (onlyWhileMoving)
        {
            bool moving = (transform.position - lastPos).sqrMagnitude > 0.000001f;
            float target = moving ? 1f : 0f;
            float time = moving ? spinUpTime : spinDownTime;
            speedFactor = Mathf.MoveTowards(speedFactor, target, dt / Mathf.Max(0.01f, time));
        }
        else speedFactor = 1f;

        lastPos = transform.position;
        transform.Rotate(axis, degreesPerSecond * speedFactor * dt, Space.Self);
    }
}
