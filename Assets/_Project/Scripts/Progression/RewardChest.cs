using System.Collections.Generic;
using UnityEngine;

// Level ödül sandığı. RewardChestSpawner oluşturur.
// Belirince küçükten büyüyerek gelir, beklerken arada bir sallanıp zıplar (içinden bir şey çıkacakmış gibi).
// Tıklanınca açılır: ödülleri depoya koyar, bildirimle gösterir, zıplayıp kaybolur.
// Kurulum: kök obje (bu script + collider) > Visual (sandık modeli).
[RequireComponent(typeof(Collider))]
public class RewardChest : MonoBehaviour, IInteractable
{
    [SerializeField] Transform visual;

    [Header("Bekleme sallantısı")]
    [SerializeField] Vector2 wobbleEvery = new Vector2(1.5f, 3f);  // kaç saniyede bir sallansın
    [SerializeField] float wobbleDuration = 0.6f;
    [SerializeField] float wobbleAngle = 9f;
    [SerializeField] float wobbleHop = 0.12f;

    RewardTable table;
    List<RewardTable.ItemReward> rewards;
    int coins;
    System.Action<RewardChest> onOpened;

    Vector3 baseScale;
    Quaternion baseRot;
    Vector3 basePos;
    float appear;        // 0 → 1 belirme
    float wobbleTimer, wobbleT = -1f;
    float openT = -1f;   // açılma animasyonu

    public void Init(RewardTable t, int level, System.Action<RewardChest> opened)
    {
        table = t;
        rewards = t.Roll(level, out coins);
        onOpened = opened;
    }

    void Start()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        baseScale = visual.localScale;
        baseRot = visual.localRotation;
        basePos = visual.localPosition;
        visual.localScale = Vector3.zero;
        wobbleTimer = Random.Range(0.5f, 1f);
    }

    void Update()
    {
        float dt = TimeManager.GameDeltaTime;
        Vector3 pos = basePos;
        Quaternion rot = baseRot;
        Vector3 scale = baseScale;

        if (openT >= 0f)   // açılıyor: ezilip zıplar, döner, küçülüp kaybolur
        {
            openT += dt;
            float k = openT / 0.7f;
            if (k >= 1f) { Destroy(gameObject); return; }
            pos.y += Mathf.Sin(Mathf.Min(k * 1.4f, 1f) * Mathf.PI) * 0.6f;
            rot = Quaternion.Euler(0f, k * 360f, 0f) * rot;
            float s = k < 0.15f ? 1f + k * 2f : Mathf.Lerp(1.3f, 0f, (k - 0.15f) / 0.85f);
            scale *= s;
        }
        else
        {
            // Belirme: küçükten biraz büyüyüp yerine oturur
            if (appear < 1f)
            {
                appear = Mathf.Min(1f, appear + dt / 0.5f);
                float over = 1f + Mathf.Sin(appear * Mathf.PI) * 0.25f;
                scale *= appear * over;
            }

            // Arada bir sallan
            if (wobbleT < 0f)
            {
                wobbleTimer -= dt;
                if (wobbleTimer <= 0f) wobbleT = 0f;
            }
            else
            {
                wobbleT += dt;
                float k = wobbleT / wobbleDuration;
                if (k >= 1f) { wobbleT = -1f; wobbleTimer = Random.Range(wobbleEvery.x, wobbleEvery.y); }
                else
                {
                    float fade = 1f - k;
                    rot = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 6f) * wobbleAngle * fade) * rot;
                    pos.y += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * wobbleHop * fade;
                }
            }
        }

        visual.localPosition = pos;
        visual.localRotation = rot;
        visual.localScale = scale;
    }

    // ---- Açma ----
    void TryOpen()
    {
        if (openT >= 0f || rewards == null) return;
        var inv = InventoryManager.Instance;
        if (inv == null) return;

        // Hepsi depoya sığıyor mu?
        int silo = 0, barn = 0;
        foreach (var r in rewards)
        {
            var d = inv.GetData(r.item);
            if (d == null) continue;
            if (d.storage == StorageType.Silo) silo += r.amount; else barn += r.amount;
        }
        int needSilo = silo - inv.GetFreeSpace(StorageType.Silo);
        int needBarn = barn - inv.GetFreeSpace(StorageType.Barn);
        if (needSilo <= 0 && needBarn <= 0) { Give(); return; }

        // Hiçbir ödül sığmıyorsa sorma: sandık beklesin
        bool anyFits = false;
        foreach (var r in rewards)
        {
            var d = inv.GetData(r.item);
            if (d != null && inv.GetFreeSpace(d.storage) > 0) { anyFits = true; break; }
        }
        if (!anyFits && table.whenStorageFull != RewardTable.FullStorageMode.GiveWhatFits)
        {
            GameEvents.RaiseToast("Depo tamamen dolu, sandığı açmak için yer aç");
            wobbleT = 0f;
            return;
        }

        string missing = "";
        if (needSilo > 0) missing += $"Siloda {needSilo}";
        if (needBarn > 0) missing += (needSilo > 0 ? ", " : "") + $"Ambarda {needBarn}";

        switch (table.whenStorageFull)
        {
            case RewardTable.FullStorageMode.GiveWhatFits:
                Give();
                break;

            case RewardTable.FullStorageMode.WaitForSpace:
                GameEvents.RaiseToast($"Sandık depoya sığmıyor: {missing} yer aç");
                wobbleT = 0f;   // "açılmıyorum" diye bir kez sallan
                break;

            default: // AskPlayer
                RewardChoicePopup.Show(
                    $"Sandık depoya tam sığmıyor\n<size=80%>({missing} yer eksik)</size>\n\nSığanı şimdi alabilir ya da depoda yer açıp sonra açabilirsin.",
                    "Sığanı al", GivePartial,
                    "Sonra açarım", () => wobbleT = 0f, this);
                break;
        }
    }

    // Sığanı ve coin'i verir; sığmayanlar sandıkta kalır, sandık yer açılınca tekrar açılabilir
    void GivePartial()
    {
        if (openT >= 0f) return;
        var inv = InventoryManager.Instance;
        if (inv == null) return;

        var given = new List<string>();
        var left = new List<RewardTable.ItemReward>();
        foreach (var r in rewards)
        {
            var d = inv.GetData(r.item);
            if (d == null) continue;
            int fit = Mathf.Min(r.amount, Mathf.Max(0, inv.GetFreeSpace(d.storage)));
            if (fit > 0 && inv.TryAdd(r.item, fit)) given.Add($"{fit} {UIFactory.ItemName(r.item)}");
            else fit = 0;
            if (fit < r.amount) left.Add(new RewardTable.ItemReward { item = r.item, amount = r.amount - fit });
        }
        if (coins > 0) { EconomyManager.Instance?.AddCoins(coins); given.Add($"{coins} coin"); coins = 0; }

        if (given.Count > 0) GameEvents.RaiseToast("Sandıktan: " + string.Join(", ", given));
        if (left.Count == 0) { openT = 0f; onOpened?.Invoke(this); return; }   // hepsi alındı, sandık açılır

        rewards = left;
        GameEvents.RaiseToast("Kalanlar sandıkta bekliyor, yer açınca tekrar tıkla");
        wobbleT = 0f;
    }

    // Ödülleri depoya koyar (sığmayan kaybolur ve söylenir), sandığı açar
    void Give()
    {
        if (openT >= 0f) return;
        var inv = InventoryManager.Instance;
        if (inv == null) return;

        var given = new List<string>();
        var missed = new List<string>();
        foreach (var r in rewards)
        {
            var d = inv.GetData(r.item);
            if (d == null) continue;
            int fit = Mathf.Min(r.amount, Mathf.Max(0, inv.GetFreeSpace(d.storage)));
            if (fit > 0 && inv.TryAdd(r.item, fit)) given.Add($"{fit} {UIFactory.ItemName(r.item)}");
            if (fit < r.amount) missed.Add($"{r.amount - fit} {UIFactory.ItemName(r.item)}");
        }
        if (coins > 0) { EconomyManager.Instance?.AddCoins(coins); given.Add($"{coins} coin"); }

        GameEvents.RaiseToast(given.Count > 0 ? "Sandıktan: " + string.Join(", ", given) : "Sandık boş çıktı");
        if (missed.Count > 0) GameEvents.RaiseToast("Depo dolu, sığmadı: " + string.Join(", ", missed));
        if (AudioManager.Instance != null) AudioManager.Instance.Play(SfxId.OrderComplete);

        openT = 0f;
        onOpened?.Invoke(this);
    }

    void OnDestroy() => RewardChoicePopup.CloseIfOwner(this);

    // ---- IInteractable ----
    public void OnPrimaryClick() => TryOpen();
    public void OnHoverEnter() { }
    public void OnHoverExit() { }
    public string GetLabel() => "Ödül sandığı (açmak için tıkla)";
}
