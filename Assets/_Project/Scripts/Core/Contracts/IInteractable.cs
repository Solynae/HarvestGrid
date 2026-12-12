// SÖZLEŞME – Fareyle tıklanabilen her dünya nesnesi bu arayüzü uygular.
// InteractionManager (3. Kişi) üzerine gelinen nesneyi bu arayüz üzerinden çağırır.
// Örnek: FarmPlot, ProductionBuilding, Customer, OrderStation.
public interface IInteractable
{
    // Sol tık: nesnenin asıl işi (ek, hasat et, ürün topla...).
    void OnPrimaryClick();

    // Fare nesnenin üstüne geldi: vurgulama açılır.
    void OnHoverEnter();

    // Fare nesneden ayrıldı: vurgulama kapanır.
    void OnHoverExit();

    // Üzerine gelince gösterilecek kısa metin (örn. "Buğday – 2 dk").
    string GetLabel();
}
