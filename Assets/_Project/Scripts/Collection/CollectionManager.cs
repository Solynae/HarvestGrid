using System;
using System.Collections.Generic;
using UnityEngine;

// Koleksiyon kartları: her yeni gün çiftliğin boş bir yerine yapboz parçaları saklanır.
// Parça toplanınca rastgele tamamlanmamış bir karta eklenir; kart dolunca albüme girer.
// İtibar düşükse parça alınamaz. Tamamlanan kart Koleksiyoncu'da satılabilir (Sell).
// Durum EconomySaveData ile kaydedilir. Albüm: CollectionAlbum (C tuşu).
public class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance { get; private set; }
    public static event Action OnChanged;   // albüm yenilensin

    [Serializable]
    public class Card
    {
        public string title = "Kart";
        public Sprite image;
    }

    [Header("Kartlar")]
    public Card[] cards;
    public int piecesPerCard = 5;
    public int sellPrice = 500;

    [Header("Parçalar")]
    [SerializeField] Sprite pieceSprite;
    [Tooltip("Her gün şansa bu aralıkta parça saklanır (ikisi dahil)")]
    [SerializeField] int minPiecesPerDay = 0;
    [SerializeField] int maxPiecesPerDay = 2;
    [Tooltip("İtibar bunun altındaysa parça alınamaz")]
    [SerializeField] int minReputation = 40;
    [SerializeField] float pieceSize = 0.35f;     // dünyadaki boyu (birim)
    [SerializeField] float pieceHeight = 0.05f;   // tabanının yerden yüksekliği

    [Header("Saklanacak alan (GridManager yoksa)")]
    [SerializeField] Vector2 areaMin = new Vector2(1f, 1f);
    [SerializeField] Vector2 areaMax = new Vector2(23f, 15f);
    [Tooltip("Buraya parça konmaz (müşteri yolu)")]
    [SerializeField] Rect keepOut = new Rect(12.5f, -20f, 3f, 30f);

    int[] pieces;      // kart başına toplanan parça
    bool[] owned;      // kart albümde mi
    readonly List<PuzzlePiece> active = new List<PuzzlePiece>();
    TimeManager time;
    int spawnedDay = -1;   // parçaların en son çıktığı gün (kayıtla birlikte tutulur)

    public int MinReputation => minReputation;
    public int GetPieces(int card) => pieces != null && card >= 0 && card < pieces.Length ? pieces[card] : 0;
    public bool IsOwned(int card) => owned != null && card >= 0 && card < owned.Length && owned[card];

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        int n = cards != null ? cards.Length : 0;
        pieces = new int[n];
        owned = new bool[n];
    }

    void Start()
    {
        time = TimeManager.Instance;
        if (time != null) time.OnNewDay += HandleNewDay;
        SpawnDaily();   // oyun başında da bugünün parçaları olsun
    }

    void OnDestroy()
    {
        if (time != null) time.OnNewDay -= HandleNewDay;
        if (Instance == this) Instance = null;
    }

    void HandleNewDay(int day) => SpawnDaily();

    int Today => time != null ? time.CurrentDay : 1;

    // Dünkü bulunmamış parçalar kaybolur, yerlerine yenileri saklanır. Aynı gün ikinci kez çalışmaz.
    void SpawnDaily()
    {
        if (spawnedDay == Today) return;
        spawnedDay = Today;
        ClearPieces();
        if (!AnyIncomplete()) return;   // bütün kartlar albümdeyse parça yok
        int count = UnityEngine.Random.Range(minPiecesPerDay, maxPiecesPerDay + 1); // bazı günler hiç çıkmaz
        for (int i = 0; i < count; i++) SpawnPiece();
    }

    void ClearPieces()
    {
        foreach (var p in active) if (p != null) Destroy(p.gameObject);
        active.Clear();
    }

    // Debug paneli için de kullanılır
    public void SpawnPiece()
    {
        if (!TryFindSpot(out Vector3 pos)) return;
        SpawnAt(pos);
    }

    void SpawnAt(Vector3 pos)
    {
        if (pieceSprite == null) { Debug.LogWarning("[Koleksiyon] Parça görseli atanmamış."); return; }
        var go = new GameObject("PuzzlePiece");
        go.transform.position = pos + Vector3.up * pieceHeight;
        var piece = go.AddComponent<PuzzlePiece>();
        piece.Init(this, pieceSprite, pieceSize);
        active.Add(piece);
    }

    bool TryFindSpot(out Vector3 pos)
    {
        var grid = GridManager.Instance;
        CollectTallObjects();
        for (int t = 0; t < 60; t++)
        {
            if (grid != null)
            {
                var cell = new Vector2Int(UnityEngine.Random.Range(0, grid.Width), UnityEngine.Random.Range(0, grid.Height));
                if (!grid.IsAreaFree(cell, Vector2Int.one)) continue;
                pos = grid.CellToWorld(cell);
            }
            else
            {
                pos = new Vector3(UnityEngine.Random.Range(areaMin.x, areaMax.x), 0f, UnityEngine.Random.Range(areaMin.y, areaMax.y));
            }
            if (keepOut.Contains(new Vector2(pos.x, pos.z))) continue;
            bool tooClose = false;
            foreach (var p in active) if (p != null && (p.transform.position - pos).sqrMagnitude < 4f) tooClose = true;
            if (tooClose) continue;
            pos.y = 0f;
            if (IsHidden(pos)) continue;   // ağaç, bina vb. arkasında ya da altında kalmasın
            return true;
        }
        pos = Vector3.zero;
        return false;
    }

    // ---- Görünmeyen yerlere saklanmasın ----
    readonly List<Bounds> tallObjects = new List<Bounds>();

    // Sahnedeki boyu 0.6 birimden uzun her şey (ağaç, bina, çit, kulübe...). Zemin gibi düz ya da çok geniş şeyler sayılmaz.
    void CollectTallObjects()
    {
        tallObjects.Clear();
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || r is ParticleSystemRenderer || r.GetComponentInParent<PuzzlePiece>() != null) continue;
            var b = r.bounds;
            if (b.size.x > 12f || b.size.z > 12f) continue;   // zemin, arazi gibi çok geniş şeyler sayılmaz
            if (b.size.y > 0.6f) tallObjects.Add(b);
        }
    }

    bool IsHidden(Vector3 ground)
    {
        Vector3 top = ground + Vector3.up * (pieceHeight + pieceSize);

        // 1) Bir objenin içinde ya da hemen dibinde mi (ağacın gövdesi, binanın duvarı)
        foreach (var b in tallObjects)
        {
            var near = b;
            near.Expand(new Vector3(0.8f, 0f, 0.8f));
            if (ground.x > near.min.x && ground.x < near.max.x && ground.z > near.min.z && ground.z < near.max.z) return true;
        }

        // 2) Kameradan bakınca önünde bir şey var mı
        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 dir = cam.orthographic ? cam.transform.forward : (top - cam.transform.position).normalized;
            Vector3 origin = top - dir * 60f;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 59.7f) && hit.collider.bounds.size.y > 0.4f) return true;
            foreach (var b in tallObjects)
                if (b.IntersectRay(new Ray(origin, dir), out float dist) && dist < 59.7f) return true;
        }
        return false;
    }

    // PuzzlePiece tıklanınca çağırır. true dönerse parça alınmıştır.
    public bool TryCollect(PuzzlePiece piece)
    {
        int rep = ReputationManager.Instance != null ? ReputationManager.Instance.Reputation : 100;
        if (rep < minReputation)
        {
            GameEvents.RaiseToast($"Kartı tamamlamak için itibarını yükselt! (İtibar: {rep}/{minReputation})");
            return false;
        }

        // Rastgele tamamlanmamış bir karta ekle
        var open = new List<int>();
        for (int i = 0; i < cards.Length; i++) if (!owned[i]) open.Add(i);
        if (open.Count == 0) { GameEvents.RaiseToast("Bütün kartlar albümünde!"); return true; }

        int c = open[UnityEngine.Random.Range(0, open.Count)];
        pieces[c]++;
        active.Remove(piece);
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.OrderComplete);

        if (pieces[c] >= piecesPerCard)
        {
            owned[c] = true;
            pieces[c] = piecesPerCard;
            GameEvents.RaiseToast($"🎉 \"{cards[c].title}\" kartı tamamlandı! Albüme eklendi (C)");
        }
        else GameEvents.RaiseToast($"Parça bulundu! {cards[c].title} {pieces[c]}/{piecesPerCard}");

        OnChanged?.Invoke();
        return true;
    }

    // Koleksiyoncu çağırır: kartı satar, albümden çıkarır, parçaları sıfırlar
    public bool Sell(int card)
    {
        if (!IsOwned(card)) return false;
        owned[card] = false;
        pieces[card] = 0;
        EconomyManager.Instance?.AddCoins(sellPrice);
        DaySummary.AddCoins(sellPrice);
        GameEvents.RaiseToast($"\"{cards[card].title}\" kartını {sellPrice} coin'e sattın");
        OnChanged?.Invoke();
        if (active.Count == 0 && AnyIncomplete() && maxPiecesPerDay > 0) SpawnPiece(); // hepsi dolduğu için bugün parça yoksa bir tane çıksın
        return true;
    }

    public bool HasIncompleteCard => AnyIncomplete();

    // İlan panosu ödülü: rastgele tamamlanmamış bir karta bir parça (itibar şartı aranmaz, görevle kazanıldı)
    public void GivePiece()
    {
        var open = new List<int>();
        for (int i = 0; i < cards.Length; i++) if (!owned[i]) open.Add(i);
        if (open.Count == 0) { GameEvents.RaiseToast("Bütün kartlar albümünde!"); return; }
        int c = open[UnityEngine.Random.Range(0, open.Count)];
        pieces[c]++;
        if (pieces[c] >= piecesPerCard)
        {
            owned[c] = true;
            pieces[c] = piecesPerCard;
            GameEvents.RaiseToast($"🎉 \"{cards[c].title}\" kartı tamamlandı! Albüme eklendi (C)");
        }
        else GameEvents.RaiseToast($"Kart parçası: {cards[c].title} {pieces[c]}/{piecesPerCard}");
        OnChanged?.Invoke();
    }

    bool AnyIncomplete()
    {
        if (owned == null) return false;
        foreach (bool o in owned) if (!o) return true;
        return false;
    }

    // ---- Kayıt ----
    public void GetSaveData(out List<int> savedPieces, out List<bool> savedOwned, out int savedDay, out List<Vector3> savedPositions)
    {
        savedPieces = new List<int>(pieces);
        savedOwned = new List<bool>(owned);
        savedDay = spawnedDay;
        savedPositions = new List<Vector3>();
        foreach (var p in active)
            if (p != null) { var pos = p.transform.position; pos.y = 0f; savedPositions.Add(pos); }
    }

    public void LoadSaveData(List<int> savedPieces, List<bool> savedOwned, int savedDay, List<Vector3> savedPositions)
    {
        // Kayıttaki günün toplanmamış parçaları aynı yerlerinde geri gelir; o gün yeni parça çıkmaz
        ClearPieces();
        spawnedDay = savedDay;
        if (savedPositions != null)
            foreach (var pos in savedPositions) SpawnAt(pos);
        if (savedDay < 0) SpawnDaily();   // koleksiyondan önceki eski kayıt: bugünün parçaları çıksın

        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i] = savedPieces != null && i < savedPieces.Count ? Mathf.Clamp(savedPieces[i], 0, piecesPerCard) : 0;
            owned[i] = savedOwned != null && i < savedOwned.Count && savedOwned[i];
        }
        OnChanged?.Invoke();
    }
}
