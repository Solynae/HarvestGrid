# Harvest Grid – Claude için proje rehberi

YAM415 Game Programming dersi, G05 (ZESNA) grup projesi. 2.5D izometrik çiftlik yönetim oyunu.
Bu dosya her Claude Code oturumunda okunur. Buradaki kurallar üç ekip üyesinin kodunun birbirine uymasını sağlar.

## Teknik bilgiler
- Unity **6000.3.30f1** (6.3 LTS), URP, C#
- Platform: Windows (PC, klavye + fare)
- Ortografik izometrik kamera, kamera döndürme yok
- Tek sahne: `Farm.unity`. Ana menü ayrı bir sahne değil, Farm sahnesinin üstünde açılan bir panel.

## Klasör yapısı
- `Assets/_Project/Scripts/{Core, Input, Camera, Farming, Weather, Production, Inventory, Economy, Progression, Customers, Orders, UI, Audio, Save, Debug}`
- `Assets/_Project/Data/`: ScriptableObject asset'leri
- `Assets/_Project/Prefabs/`, `Scenes/`, `Art/`, `Audio/`
- Dışarıdan gelen paketler: `Assets/ThirdParty/`

## Ekip ve sahiplik
| Kişi | Alan | Dal öneki |
|---|---|---|
| 1. Kişi | TimeManager, GridManager, FarmPlot, CropGrowthFSM, WeatherSystem, ProductionBuilding, Kümes/Ahır, Kompost, Gübre, Hava panosu, Arazi genişletme, Farm sahnesi | `feature/p1-` |
| 2. Kişi | Inventory, Depo (Silo/Ambar), Tazelik, Fiyat, Economy, Progression, Unlock, İtibar, Müşteriler, OrderSystem (tren/helikopter), UnlockableBuilding, DebugPanel | `feature/p2-` |
| 3. Kişi | Kamera, InteractionManager, ToolMode + hotbar, HUD, menü paneli, ayarlar, StoragePanel, Toast, WorldIcon, RequestBubble, AudioManager, WeatherVisuals, SaveSystem, build | `feature/p3-` |

Başka birinin alanındaki bir script'i değiştirmen gerekiyorsa değiştirme. Bunun yerine kullanıcıya hangi değişikliğin gerektiğini söyle.

## Değişmez kurallar
1. **Sahne sahipliği:** `Farm.unity`'yi sadece 1. Kişi düzenler, `UI_Canvas` prefab'ını sadece 3. Kişi düzenler. Herkes denemelerini kendi `Sandbox_P1/P2/P3.unity` sahnesinde yapar ve sistemini prefab olarak teslim eder.
2. **Zaman:** Tüm zamanlayıcılar (büyüme, üretim, tazelik, sabır, sipariş) `TimeManager.GameDeltaTime` kullanır. `Time.deltaTime` veya `Time.time` doğrudan kullanılmaz. Pause için `Time.timeScale = 0` yapılır. Bir oyun günü 180 saniyedir.
3. **Erişim:** Yöneticilere singleton ile erişilir (`Inventory.Instance`). Prefab'lar sahnedeki yöneticilere Inspector üzerinden değil, kodda `Instance` ile bağlanır.
4. **Olaylar:** Sistemler birbirini mümkün olduğunca `GameEvents` üzerinden dinler.
5. **UI:** UI oyun mantığını değiştirmez, sadece servis metodlarını çağırır.
6. **Sayılar:** Denge değerleri kodda sabit sayı olarak yazılmaz. `CropData`, `ItemData` ya da tek ayar dosyasından okunur.
7. **Basitlik:** Her özellik en basit hâliyle yapılır. Aşağıdaki "kapsam dışı" listesindeki hiçbir şey eklenmez. Yeni fikirler koda değil, v2 listesine yazılır.
8. **Sözleşmeler:** `GameEvents`, enum'lar, arayüzler ve servis imzaları üç kişinin onayı olmadan değiştirilmez.

## Ortak sözleşmeler
```csharp
enum ItemType { Wheat, Corn, Carrot, Tomato, Strawberry, Milk, Egg, Fertilizer }
enum WeatherType { Sunny, Rainy, Dry }
enum FeatureId { LandExpansion, TrainStation, Helipad }
enum ToolMode { None, Seed, Fertilizer }
enum SfxId { /* her kişi kendi seslerini ekler */ }

// ScriptableObject
ItemData: type, displayName, icon, basePrice, xpOnSell, storage (Silo/Barn), freshDays, agingDays
CropData: itemType, seedCost, startingSeeds, totalGrowSeconds, seedPrefab, sproutPrefab, maturePrefab, xpOnPlant, xpOnHarvest

// GameEvents (static C# event'ler)
OnDayStarted(WeatherType today, WeatherType tomorrow), OnItemsChanged, OnStorageFull(storage),
OnCoinsChanged(int), OnXPChanged(int cur, int req), OnLevelUp(int), OnFeatureUnlocked(FeatureId),
OnReputationChanged(int), OnCustomerServed, OnCustomerLeft, OnOrderCompleted, OnToast(string)

interface IInteractable { void OnPrimaryClick(); void OnHoverEnter(); void OnHoverExit(); string GetLabel(); }

// Servisler
Inventory.TryAdd(type, n) / TryRemove(type, n) / GetCount(type) / TakeSpoiled(n)
Economy.TrySpend(n) / AddCoins(n)
Progression.AddXP(n) / IsUnlocked(FeatureId)
AudioManager.Play(SfxId)
TimeManager.GameDeltaTime / SkipDay()
GridManager.TryOccupy(cell, size) / CellToWorld(cell) / WorldToCell(pos)

// Kayıt: her yönetici kendi [Serializable] veri sınıfını tutar
GameSaveData { FarmSaveData farm; EconomySaveData economy; SettingsSaveData settings; }
// Her yönetici: GetSaveData() ve LoadSaveData(data). SaveSystem bunları toplar ve tek JSON'a yazar.
// Otomatik kayıt: her OnDayStarted'da ve çıkışta. Aktif müşteri, sipariş ve bina üretimi kaydedilmez.
```

## Kapsam (yapılacaklar)
5 ekin × 4 aşama (2 ortak model + 5 olgun model), 3 hava türü + yarının tahmini, Silo (50) / Ambar (30),
tazelik (Fresh / Aging %60 fiyat / Spoiled satılamaz, FIFO), kümes (buğday → yumurta), ahır (mısır → süt),
kompost (3 bozuk → 1 gübre, gübre 2× büyüme), müşteriler (en fazla 3, sabır, itibar), XP/level (L3 arazi, L5 tren, L8 helikopter),
5 kilitli arazi, tüm harita grid üzerinde (binalar da hücrelere oturur, sabit konumda), HUD, toast bildirimleri, ses + müzik, otomatik kayıt.
Denge değerleri için plan dokümanının "Başlangıç Denge Değerleri" bölümüne bak.

## Kapsam dışı (yapma)
Ayrı paneller (tohum seçimi, bina, hava tahmini, sipariş panosu), popup'lar, genel tooltip sistemi, binaları taşıma/satın alma,
NavMesh, animator/rig, araç hareketi (araçlar sesle belirip kaybolur), hayvan başına bakım, gece/gündüz, mevsimler,
çevrimdışı ilerleme, depo yükseltme, çoklu kayıt slotu, dil desteği, macOS build.

## Bir özellik ne zaman "bitti" sayılır
`develop`'taki Farm sahnesinde çalışıyor, konsolda hata yok, sayılar veri dosyalarından okunuyor,
görsel ve sesli geri bildirim var, durumu kaydedilip yükleniyor ve sahibi dışında biri denedi.

## Ders AI kuralları (dikkat!)
Dersin AI kullanım kuralları bu projeyi doğrudan bağlar. Bildirilmeyen kullanım intihal sayılır.

| Teslim | İzin verilen seviye | Koşul |
|---|---|---|
| Oyun kodu | 3 – Beyanla serbest kullanım | Her üye commit'lediği kodu **açıklayabilmeli ve değiştirebilmeli** |
| Görsel/ses asset'leri, tanıtım | 3 – Beyanla serbest kullanım | Game Document Bölüm 4.7'de araç ve kullanım koşullarıyla listelenir |
| Game Document (final rapor) | 2 – Düzenleme desteği | Tasarım, teknik ve test içeriği grubun kendisine ait olmalı |
| Sunum soruları | 0 – AI yok | Sorular yüz yüze cevaplanır |

Claude bu yüzden şunlara uyar:
- **Kodu açıklanabilir yaz.** Gereksiz karmaşık yapılar, ileri seviye desenler ve açıklanamayacak "sihirli" kod kullanma. Kullanıcı istediğinde kodu satır satır açıkla. Kullanıcı anlamadığı bir kodu commit'lemek isterse uyar.
- **Final raporun içeriğini yazma.** Rapor için sadece dil, yazım ve düzen desteği ver (seviye 2). Tasarım, teknik ve test içeriğini grup yazar.
- **Asset üretirsen veya önerirsen** kaynağını, aracı ve lisansını (CC0 vb.) belirt, Bölüm 4.7'ye yazılabilsin.
- **Kayıt hatırlatması:** Önemli bir oturumun sonunda kullanıcıya bu sohbeti PDF veya Markdown olarak `AI_Logs` klasörüne kaydetmesini hatırlat. Sohbet linkleri kabul edilmiyor.

Ekibin yapması gerekenler:
- Kullanılan aracın ayarlarında, mümkünse sohbetlerin model eğitiminde kullanılmasını kapatın.
- Her kullanımı Game Document Template'in **Appendix E** tablosuna yazın: ürün adı (örn. Claude Code, ChatGPT), seçilen mod veya ayar, tarih, amaç, nerede kullanıldığı ve çıktının nasıl kontrol edildiği. Model veya sürümü sadece araç gösteriyorsa yazın.
- Önemli sohbetleri PDF veya Markdown olarak dışa aktarıp `AI_Logs` klasörüne koyun.
- Hoca gerekirse sözlü açıklama, taslaklar ve **sürüm geçmişi** isteyebilir. Küçük ve anlamlı commit'ler atın, commit mesajlarını açık yazın.

## Olay yayıncıları (taslak: üçünüz onaylayana kadar geçici)

Bu bölüm, hangi olayı kimin yayınladığını ve kimin dinlediğini gösterir. Plan dokümanındaki 3.1 maddesinden farklı olan kararlar burada yazılıdır.

| Olay | Yayınlayan | Dinleyenler | Durum |
|---|---|---|---|
| `TimeManager.OnNewDay(int gün)` | TimeManager (1. Kişi) | WeatherSystem (1. Kişi) | Sadece TimeManager'ın kendi olayı. `GameEvents`'te değil, sözleşme değişikliği yok. |
| `GameEvents.OnDayStarted(WeatherType today, WeatherType tomorrow)` | WeatherSystem (1. Kişi) | 2. Kişi (ekonomi, tazelik), 3. Kişi (HUD, hava panosu) | **Plan 3.1'den farklı.** Plan, TimeManager'ın yayınlamasını söylüyor. Bu karar üçünüzün onayını bekliyor. |

### Sıra (önemli)
1. TimeManager gün değiştirir ve `OnNewDay` yayınlar.
2. WeatherSystem bu olayı dinler, bugün ve yarının havasını belirler.
3. WeatherSystem `OnDayStarted(today, tomorrow)` yayınlar.

Bu sıra bozulursa 2. ve 3. Kişi yanlış hava bilgisiyle çalışır. Olayları sadece bu sırayla yayınlayın.

### Onaylandığında yapılacaklar
- Plan dokümanındaki 3.1 satırında "gün başında OnDayStarted yayını" ifadesi, yayıncı WeatherSystem olacak şekilde güncellenir.
- Bu bölümdeki "Durum" sütunundaki "onay bekliyor" ifadesi kaldırılır.

## Claude için çalışma şekli
- Bir seferde tek script yaz. Her script'ten sonra Unity'de Inspector'da neyin bağlanacağını ve sahnede neyin kurulacağını kısaca yaz.
- Kodu kısa ve okunur tut. Önemli yerlere kısa Türkçe yorum ekle, çünkü ekip kodu sunumda açıklayacak.
- Yeni bir paket (Package Manager) ekleme veya proje ayarını değiştirme gerekiyorsa önce sor.
- `Library/`, `Temp/`, `Logs/` ve `.meta` dosyalarını elle düzenleme.
- Git: `main` ve `develop`'a doğrudan commit atma. Kullanıcının kendi `feature/pX-...` dalında çalış.
