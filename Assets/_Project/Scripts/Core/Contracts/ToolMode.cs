// SÖZLEŞME – Oyuncunun elindeki araç (hotbar'dan seçilir).
// ToolMode + hotbar 3. Kişi'nin, araçla tıklanınca ne olacağı tıklanan nesnenin işi.
// Örnek: Seed modunda boş tarlaya tıklamak ekim yapar.
public enum ToolMode
{
    None,       // Araç yok: normal tıklama (hasat, ürün toplama, müşteri)
    Seed,       // Tohum ekme
    Fertilizer  // Gübre verme
}
