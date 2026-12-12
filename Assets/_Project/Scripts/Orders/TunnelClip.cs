using UnityEngine;

// Tren tünele girince kaybolsun, tünelden çıkınca görünsün diye iki sınır belirler.
// Sol ve sağ sınır, tünel ağızlarına konan boş objelerdir. Bu iki X değerinin dışında kalan
// tren parçaları çizilmez (HarvestGrid/TunnelClipLit shader'ı ile çalışır).
// ExecuteAlways: editörde de çalışır, Scene'de sonucu hemen görürsün.
[ExecuteAlways]
public class TunnelClip : MonoBehaviour
{
    [SerializeField] Transform leftEdge;   // sol tünelin ağzı
    [SerializeField] Transform rightEdge;  // sağ tünelin ağzı

    static readonly int ClipId = Shader.PropertyToID("_TunnelClipX");

    void Update()
    {
        if (leftEdge == null || rightEdge == null) { Shader.SetGlobalVector(ClipId, Vector4.zero); return; }
        float a = leftEdge.position.x, b = rightEdge.position.x;
        Shader.SetGlobalVector(ClipId, new Vector4(Mathf.Min(a, b), Mathf.Max(a, b), 1f, 0f));
    }

    void OnDisable()
    {
        Shader.SetGlobalVector(ClipId, Vector4.zero); // kapatılınca hiçbir şey kesilmesin
    }
}
