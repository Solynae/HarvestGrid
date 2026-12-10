using UnityEngine;

// Çiftlikte saklanan yapboz parçası. Kameraya döner, hafifçe süzülüp parlar.
// Tıklanınca CollectionManager'a sorar; alınırsa küçülüp kaybolur, alınamazsa titrer.
public class PuzzlePiece : MonoBehaviour, IInteractable
{
    CollectionManager owner;
    Transform visual;
    float baseScale;
    float halfSize;    // parçanın yarı boyu: tabanı hep yerin üstünde kalsın
    float t, shakeT = -1f, collectT = -1f;

    public void Init(CollectionManager manager, Sprite sprite, float size)
    {
        owner = manager;
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        var sr = visual.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        float spriteSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        baseScale = size / Mathf.Max(0.01f, spriteSize);
        halfSize = size * 0.5f;
        visual.localScale = Vector3.one * baseScale;

        var col = gameObject.AddComponent<SphereCollider>();
        col.radius = size * 0.6f;
        t = Random.value * 10f;
    }

    void Update()
    {
        float dt = TimeManager.GameDeltaTime;
        t += dt;
        var cam = Camera.main;
        if (cam != null) visual.rotation = cam.transform.rotation;   // hep kameraya dönük

        float pulse = 1f + Mathf.Sin(t * 3f) * 0.08f;                         // nefes alır gibi parlama
        float scale = baseScale * pulse;
        // Tabanı yerin altına inmesin: merkez en az yarı boy kadar yukarıda, süzülme sadece yukarı doğru
        Vector3 pos = Vector3.up * (halfSize * pulse + (Mathf.Sin(t * 2f) + 1f) * 0.04f);

        if (shakeT >= 0f)
        {
            shakeT += dt;
            if (shakeT > 0.4f) shakeT = -1f;
            else pos += (cam != null ? cam.transform.right : Vector3.right) * Mathf.Sin(shakeT * 60f) * 0.06f;
        }

        if (collectT >= 0f)
        {
            collectT += dt;
            float k = collectT / 0.35f;
            if (k >= 1f) { Destroy(gameObject); return; }
            pos += Vector3.up * k * 0.6f;
            scale *= 1f - k;
        }

        visual.localPosition = pos;
        visual.localScale = Vector3.one * scale;
    }

    public void OnPrimaryClick()
    {
        if (collectT >= 0f || owner == null) return;
        if (owner.TryCollect(this)) collectT = 0f;
        else shakeT = 0f;
    }

    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel() => "Yapboz parçası";
}
