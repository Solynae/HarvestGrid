using UnityEngine;

// Çiftlikteki "Köye git" tabelası (2. Kişi). Tıklanınca köy penceresi açılır.
// Kullanım: tabela modeline (ya da boş bir objeye) bu script ve bir Collider eklenir.
[RequireComponent(typeof(Collider))]
public class VillageSign : MonoBehaviour, IInteractable
{
    [SerializeField] float hoverScale = 1.08f;

    Vector3 baseScale;

    void Awake() => baseScale = transform.localScale;

    public void OnPrimaryClick()
    {
        if (VillagePanel.Instance != null) VillagePanel.Instance.Open();
        else GameEvents.RaiseToast("Sahnede VillagePanel yok.");
    }

    public void OnHoverEnter() => transform.localScale = baseScale * hoverScale;
    public void OnHoverExit() => transform.localScale = baseScale;
    public string GetLabel() => "Köye git (V)";
}
