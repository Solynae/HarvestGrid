// SÖZLEŞME – Ses efektlerinin kimliği. Çalmak için: AudioManager.Play(SfxId.X)
//
// Herkes kendi seslerini SADECE kendi aralığına, numarasıyla ekler:
//   1. Kişi: 100–199   2. Kişi: 200–299   3. Kişi: 300–399
// Neden numara? Unity, Inspector'da seçilen enum'u numarasıyla saklar.
// Sabit numara verince birinin eklediği ses, başkasının seslerini kaydırmaz.
// Mevcut bir sesin numarası sonradan DEĞİŞTİRİLMEZ.
//
// 200+ ve 300+ taslak olarak dolduruldu, doc'taki ses listesinden.
// İsmi beğenmezseniz serbestçe değiştirin, numarayı değiştirmeyin.
public enum SfxId
{
    None = 0,

    // --- 1. Kişi: tarla, hava, binalar (100–199) ---
    Dig = 100,          // toprağı sürme ve ekim
    Harvest = 101,      // hasat
    CowMoo = 102,       // inek
    ChickenCluck = 103, // tavuk

    //--- 2. Kişi: ekonomi, müşteri, sipariş (200–299) ---
    CashRegister     = 200, // satış (kasa)
    StorageFull      = 201, // depo dolu uyarısı
    TrainArrive      = 202, // tren düdüğü
    HelicopterArrive = 203, // helikopter
    AngryCustomer    = 204, // kızgın müşteri (sabrı biten)
    OrderComplete = 205, // sipariş teslim edildi sesi

    // --- 3. Kişi: arayüz (300–399) ---
    ButtonClick = 300,  // buton
    Notification = 301, // toast bildirimi
    Rain = 302,         // yağmurlu gün
    Thunder = 303,      // gök gürültüsü
}
