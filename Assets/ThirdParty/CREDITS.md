### P1 Audio (`Assets/_Project/Audio/P1/`)
Dosyalar kısaltıldı (başından ve sonundan kırpıldı, sonuna kısılma eklendi).
- `sfx_dig.wav` — "Shovel_dirt.wav" (#353907) by dr19 (https://freesound.org/people/dr19/sounds/353907/) — License: CC0
- `sfx_harvest.wav` — "leaves.WAV" (#461800) by m.selassie (https://freesound.org/people/m.selassie/sounds/461800/) — License: CC0
- `sfx_chicken_cluck.wav` — "Chicken clucking" (#456803) by Breviceps (https://freesound.org/people/Breviceps/sounds/456803/) — License: CC0
- `sfx_cow_moo.wav` — "COW_MOO" (#867553) by calebmills99 (https://freesound.org/people/calebmills99/sounds/867553/) — License: CC0
- `sfx_pond_drop.wav` — "Water_Paddle_soft_024.wav" (#316597) by EpicWizard (https://freesound.org/people/EpicWizard/sounds/316597/) — License: CC0 — Değiştirilmeden kullanıldı. Oyunda her tıklamada perdesi hafifçe değişir (`PondSplash.cs`).

### P2 Audio (`Assets/_Project/Audio/P2/`)
- `sfx_cash_register.ogg` — Freesound Sound #223343 by jalastram (https://freesound.org/people/jalastram/sounds/223343/) — License: CC0
- `sfx_storage_full.wav` — "Error" (#653813) by EilasSFX (https://freesound.org/people/EilasSFX/sounds/653813/) — License: CC0
- `sfx_order_complete.wav` — Freesound Sound #615099 by MLaudio (https://freesound.org/people/MLaudio/sounds/615099/) — License: CC0
- `sfx_angry_customer.wav` — Freesound Sound #468593 by juliantoquica (https://freesound.org/people/juliantoquica/sounds/468593/) — License: CC0
- `sfx_train_arrive.wav` — Freesound Sound #663758 by TWreckx (https://freesound.org/people/TWreckx/sounds/663758/) — License: CC0
- `sfx_helicopter_arrive.wav` — Freesound Sound #624907 by jedwards8319 (https://freesound.org/people/jedwards8319/sounds/624907/) — License: CC0
- `sfx_walk.wav` — "Walking 2" (#853548) by MarcProoo (https://freesound.org/people/MarcProoo/sounds/853548/) — License: CC0 — Baştaki sessiz kısım kırpıldı ve ses yükseltildi (Claude Code ile yazılan bir Python betiğiyle).
- `bark.wav` — "Small Dog barks" (#317538) by hebrewsheol (https://freesound.org/people/hebrewsheol/sounds/317538/) — License: CC0 — Tek bir havlama kırpılıp ses seviyesi ayarlandı (Claude Code ile yazılan bir Python betiğiyle).
- `fisher_waves.wav` — "Sea Wave" by metaepitome (Freesound), Pixabay'den (https://pixabay.com/sound-effects/nature-sea-wave-34088/) — License: Pixabay Content License — Döngüde dikiş duyulmasın diye sonu başına karıştırıldı, ses seviyesi yükseltildi (Claude Code ile yazılan bir Python betiğiyle).
- `fisher_splash.wav` — "Water Splash" by Universfield (https://pixabay.com/sound-effects/film-special-effects-water-splash-229315/) — License: Pixabay Content License — Baştaki ve sondaki sessizlik kırpıldı (ffmpeg).
- `hasan_laugh.wav` — "Santa Claus Laugh" by Universfield (https://pixabay.com/sound-effects/people-santa-claus-laugh-252035/) — License: Pixabay Content License (ücretsiz kullanım, atıf zorunlu değil) — Sondaki sessizlik kırpıldı, ses seviyesi yükseltildi (Claude Code ile yazılan bir ffmpeg komutuyla).
- `sfx_crowd.wav` — "Mumbling crowd - people talking background sound" (#746444) by imagefilm berlin (https://freesound.org/s/746444/) — License: CC BY 4.0 — Ses seviyesi yükseltildi (Claude Code ile yazılan bir ffmpeg komutuyla).

### P2 Müzik (`Assets/_Project/Audio/Music/`)
- `music_farm.mp3` — "Farm Music" by migfus20 (https://opengameart.org/content/farm-music) — License: OGA-BY 4.0 (yazarın adının belirtilmesi gerekir)

### P2 Modeller (`Assets/_Project/Art/Models/`)
AI ile üretildi: referans görseller ChatGPT (OpenAI) ile çizildi, 3D modeller Tencent Hunyuan 3D ile görselden üretildi (OBJ + PBR doku). Dokular 4096'dan 1024'e küçültüldü, metallic/roughness haritaları kullanılmadı.
Lisans: Tencent Hunyuan 3D Community License (AB, Birleşik Krallık ve Güney Kore'de geçerli değil). AI kullanımı raporda Bölüm 4.7 ve Ek E'de beyan edildi.
- `Villagers/Villager1-3` — köylü müşteriler. Tezgâha gelen köylülerin animasyonlu halleri (`Villagers/Animated/*.fbx`: yürüme, bekleme, mutlu, kızgın) için iskelet ve animasyonlar Adobe Mixamo (https://www.mixamo.com) ile eklendi; Mixamo animasyonları oyunlarda ücretsiz kullanılabilir.
- `Stand` — pazar tezgâhı
- `Train/Empty`, `Train/Full` — boş ve dolu vagonlu tren
- `Station` — tren istasyonu platformu
- `Tunnel` — tren tüneli
- `Helikopter` — kargo helikopteri (pervane Unity'de küplerle yapıldı)
- `Helipad` — helikopter pisti
- `Sign` — kilit tabelası
- `Buildings/CowBarn`, `Buildings/Ambar`, `Buildings/ChickenCoop`, `Buildings/Silo`, `Buildings/CompostBin` — ahır, ambar, kümes, silo, kompost; Esma'nın `Art/Buildings/` resimlerinden (izniyle) Hunyuan 3D ile üretildi
- `Pond` — gölet (su yüzeyi `Art/Materials/StylizedWater.shader` ile, Claude Code ile yazıldı)
- `Dog`, `DogHouse` — çiftlik köpeği ve kulübesi (hareketler `FarmDog.cs` ile koddan)
- `Chest` — level ödül sandığı (sallanma ve açılma hareketleri `RewardChest.cs` ile koddan)
- `Mill/Mill.fbx` — un değirmeni, ChatGPT (OpenAI) ile üretilen resimden Hunyuan 3D ile üretildi. Pervanenin dönebilmesi için model Claude Code ile yazılan bir Blender (bpy) betiğiyle gövde (`Body`) ve pervane (`Sails`) olarak ikiye ayrıldı, doku 1024'e küçültüldü (pervane dönüşü `FlourMill.cs` ile koddan).
- `Thief/thief.obj`, `Sack/sack.obj` — hırsız ve çuvalı. Hırsızın animasyonlu hali (`Thief/Animated/*.fbx`: sinsi yürüyüş, koşu, korkma, etrafa bakınma) için iskelet ve animasyonlar Adobe Mixamo (https://www.mixamo.com) ile eklendi; Mixamo animasyonları oyunlarda ücretsiz kullanılabilir.

### P2 Zemin Görselleri (`Assets/_Project/Art/Ground/`)
- `grass.png` — tekrarlanan çimen dokusu, ChatGPT (OpenAI) ile üretildi; renkleri ve boyutu Claude Code ile yazılan bir betikle ayarlandı.
- `mud.png` — çamur lekesi, ChatGPT (OpenAI) ile üretildi; kenar yumuşatma ve renk ayarı Claude Code ile yazılan bir betikle yapıldı.
- Çitler (`FenceBuilder.cs`) ve kelebekler (`Butterflies.cs`) model kullanmaz, Unity'nin hazır şekillerinden koddan kurulur.

### P2 Koleksiyon Kartları (`Assets/_Project/Art/Cards/`)
- `card_animals.png`, `card_harvest.png`, `card_train.png`, `card_village.png`, `puzzle_piece.png` — ChatGPT (OpenAI) ile üretildi. Köşe yuvarlatma ve şeffaflık Claude Code ile yazılan bir Python betiğiyle yapıldı.

### P2 Köy Görselleri (`Assets/_Project/Art/Village/`)
- `village_bg.png` (meydan), `village_left.png` (köy girişi), `village_right.png` (fırın) — ChatGPT (OpenAI) ile üretildi; 16:9 kırpma Claude Code ile yazılan bir betikle yapıldı.
- `village_right_open.png` — fırının açık hali, `village_right.png` ChatGPT (OpenAI) ile düzenlenerek üretildi. Resmin geri kalanı oynamasın diye yeni resim Claude Code ile yazılan bir Python (OpenCV) betiğiyle eskisine hizalandı, sadece fırının vitrini eski resmin üstüne yerleştirildi.
- `village_pinwheel.png`, `village_pinwheel_bg.png`, `village_flag0-4.png` — `village_bg.png`'den Claude Code ile yazılan bir Python (OpenCV) betiğiyle kesildi; fırıldağın arkası aynı betikle dolduruldu.
- Köydeki duman, fıskiye, kelebek, kuş, yaprak, yağmur, konuşma balonu ve ahşap tabelalar görsel dosyası kullanmaz, `VillageLife.cs` ve `VillagePanel.cs` içinde koddan çizilir.

### P2 Balıkçı Fatma Teyze'nin Sahili (`Assets/_Project/Art/Fisher/`)
- `fisher_house.png` (Fatma'nın evi), `fisher_beach.png` (iskele) — ChatGPT (OpenAI) ile üretildi. `fisher_beach_fade.png`, sahne geçişinde iki resim birbirine karışsın diye `fisher_beach.png`'nin sol kenarı Claude Code ile yazılan bir Python betiğiyle saydamlaştırılarak yapıldı.
- `fisher_boat.png` — kayığın dalgada sallanması için `fisher_beach.png`'den Claude Code ile yazılan bir Python (OpenCV) betiğiyle kesildi. Su parıltıları, martılar, kelebekler ve sıçrayan balık `FisherPanel.cs` içinde koddan çizilir.
- `fisher_beach.png`'deki çizili martılar ve balıklar Claude Code ile yazılan bir Python (OpenCV) betiğiyle resimden silindi; balıklar koddan yüzüyor. `Resources/FisherLife/` içindeki su maskeleri, ağaç yaprakları (rüzgârda sallanma için resimlerden kesildi), su ışığı deseni (`caustic.png`) ve balık gölgesi aynı yolla Claude Code betikleriyle üretildi.
- `fatma_normal.png`, `fatma_happy.png` — Balıkçı Fatma Teyze, ChatGPT (OpenAI) ile üretildi.
- Olta, ip, şamandıra ve su halkası görsel dosyası kullanmaz, `FisherPanel.cs` içinde koddan çizilir.

### P2 Ana Menü Süsleri (`Assets/_Project/Art/Menu/Resources/MenuDecor/`)
- `CherryBombOne.ttf` — açılış ekranının yazı tipi, "Cherry Bomb One" by The Cherry Bomb Project Authors (https://github.com/satsuyako/CherryBomb), Google Fonts'tan — License: SIL Open Font License 1.1 (lisans metni yanında: `CherryBombOne_OFL.txt`).
- `title_bg.png` — açılış ekranının çiftlik resmi, ChatGPT (OpenAI) ile üretildi. Menü kutusu (`menu_panel.png`, ahşap çerçeveli kâğıt) Claude Code ile yazılan bir Python (cairo) betiğiyle koddan çizildi. "Yeni Oyun" yükleme ekranındaki güneş (`loading_sun.png`) ve perdenin dalgalı kenarı (`loading_edge.png`) Claude Code ile yazılan bir Python (cairo) betiğiyle koddan çizildi; çubuk ve animasyon `LoadingScreen.cs` içinde. Pervanesiz kopyası da ChatGPT ile düzenlenerek üretildi; Claude Code ile yazılan bir Python (OpenCV) betiği iki resmi hizalayıp karşılaştırarak pervaneyi `title_sails.png` olarak kesti ve değirmenin tepesini pervanesiz resimle değiştirdi (pervane koddan döner). Üstündeki güneş parıltısı ve uçuşan polen ışıkları `MenuDecor.cs` içinde koddan çizilir.
- `wood_sign.png` (düğme tabelası) — ChatGPT (OpenAI) ile üretildi, Claude Code ile kırpılıp küçültüldü.
- `wood_click.wav` — "UI Click Wooden" by Qvantor (https://freesound.org/people/Qvantor/sounds/878238/) — License: CC0 — Sondaki sessizlik kırpıldı (ffmpeg).
- Gün çubuğundaki güneş `DayClock.cs` içinde koddan çizilir.

### P2 Rehber Karakter Zesna (`Assets/_Project/Art/Characters/`)
- `zesna_normal.png`, `zesna_talk.png`, `zesna_wave.png` — ChatGPT (OpenAI) ile üretildi. Arka plan temizliği ve `zesna_talk.png`'deki ağzın normal resme yerleştirilmesi Claude Code ile yazılan bir Python (OpenCV) betiğiyle yapıldı.
- `zesna_worried.png` — endişeli Zesna, ChatGPT (OpenAI) ile üretildi. Siyah arka planı Claude Code ile yazılan bir Python (OpenCV) betiğiyle silindi.
- `hasan_normal.png`, `hasan_wave.png` — muhtar Hasan Amca, ChatGPT (OpenAI) ile üretildi. Resme çizilmiş dama desenli arka plan Claude Code ile yazılan bir Python (OpenCV) betiğiyle silindi.


### P1 3D Modeller (`Assets/ThirdParty/Quaternius/`)
Paketlerden sadece kullanılan dosyalar alındı.
- `Crops/` — "Ultimate Crops Pack" by Quaternius (https://quaternius.com/packs/ultimatecrops.html) — License: CC0
- `Nature/` — "Ultimate Stylized Nature Pack" by Quaternius (https://quaternius.com/packs/ultimatestylizednature.html) — License: CC0

### P1 Bina Görselleri (`Assets/_Project/Art/Buildings/`)
- `ambar.png`, `ahir.png`, `kumes.png`, `silo.png`, `kompost.png` — ChatGPT (OpenAI) ile üretildi, arka planı Claude Code ile yazılan bir betikle silindi. `kompost.png`'nin renkleri ve çatı kiremitleri de aynı yolla diğer binalara uyduruldu.
- `shadow.png` — Claude Code ile yazılan bir betikle üretildi.

### P1 Ürün İkonları (`Assets/_Project/Art/Icons/`)
- `egg.png`, `milk.png`, `fertilizer.png` — ChatGPT (OpenAI) ile üretildi.
- `wheat.png`, `corn.png`, `carrot.png`, `tomato.png`, `strawberry.png` — ChatGPT (OpenAI) ile üretildi. Beyaz arka planı Claude Code ile yazılan bir Python (Pillow) betiğiyle silindi, 512x512 şeffaf PNG yapıldı.
- `fish.png` — balık ikonu, Claude Code ile yazılan bir Python (cairo) betiğiyle çizildi (2. Kişi).
- `flour.png` — un çuvalı ikonu, Claude Code ile yazılan bir Python (cairo) betiğiyle çizildi (2. Kişi).
- `cow.png`, `chicken.png` — bina bilgi panelindeki hayvan resimleri. ChatGPT (OpenAI) ile üretildi. Dama desenli arka planı Claude Code ile yazılan bir Python (Pillow) betiğiyle silindi, 512x512 şeffaf PNG yapıldı.

### P1 Hava Panosu Görselleri (`Assets/_Project/Art/WeatherBoard/`)
- `weather_board.png`, `weather_sunny.png`, `weather_rainy.png`, `weather_dry.png` — Claude Code ile yazılan bir Python (Pillow) betiğiyle üretildi.

### P1 Parsel Görselleri (`Assets/_Project/Art/Plots/`)
- `plot_locked.png`, `plot_empty.png`, `plot_plowed.png`, `plot_growing.png`, `plot_ready.png`, `plot_hover.png`, `plot_tile.obj` — Claude Code ile yazılan Python betikleriyle üretildi.


### P3 UI ve Ses (`Assets/ThirdParty/Kenney/`)
- `UI/Button_Green.png`, `UI/Panel_Grey.png`, `Sounds/click-a.ogg`, `Sounds/switch-a.ogg` — "UI Pack 2.0" by Kenney (https://kenney.nl/assets/ui-pack) — License: CC0

### P1 Font (`Assets/_Project/Art/Fonts/`)
- `Baloo2-SemiBold.ttf` — "Baloo 2" by Ek Type (https://github.com/EkType/Baloo2) — License: SIL Open Font License 1.1 (`Baloo2-OFL.txt`). Değişken fontun 600 ağırlığı, Claude Code ile yazılan bir Python (fontTools) betiğiyle ayrı bir TTF olarak çıkarıldı. `Baloo2-SemiBold SDF.asset` TextMeshPro font asset'idir.

### P3 Ses (`Assets/_Project/Audio/P3/`)
- `rain-thunder.ogg` — "Rain + Long Thunder" by WuxiaScrub (https://opengameart.org/content/rain-long-thunder) — License: CC0
- Yağmur damlaları hazır görsel kullanmaz: `WeatherVisuals.cs` Unity'nin parçacık sistemini koddan kurar, malzemesi `Art/RainDrop.mat`.

### Tanıtım Fragmanı (`Harvest_Grid_Fragman.mp4`, oyuna dahil değil)
- Müzik: "The Journey of Two Thousand Miles" by Luminewave (https://pixabay.com/users/luminewave-22072693/) — License: Pixabay Content License
- Harvest Grid logosu düşerken: "Dramatic Reveal Riser 15" by aberrantrealities (https://pixabay.com/sound-effects/film-special-effects-dramatic-reveal-riser-15-538567/) — License: Pixabay Content License
- ZESNA logosu gelirken: "Sparkles" by MagiaZ (https://pixabay.com/sound-effects/sparkles-458231/) — License: Pixabay Content License
- "ÇOK YAKINDA..." yazısında: "Shine 6" by benkirb (https://pixabay.com/sound-effects/film-special-effects-shine-6-268910/) — License: Pixabay Content License
- Oyun içi çekimler Unity Recorder ile kaydedildi; kamera hareketleri `TrailerDirector.cs` (Claude Code ile yazıldı) ile koddan yönetildi. Açılış animasyonu, 2D köy sahneleri, yazılar, logo animasyonu, kurgu ve ses miksajı Claude Code ile yazılan Python (OpenCV, Pillow, cairo) betikleri ve ffmpeg ile yapıldı. Logoların arka planı aynı yolla silindi.
