using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Rehber karakter Zesna (2. Kişi). Yeni oyunda sol altta belirip oyunu anlatır.
// Anlattığı şeye kamera yumuşakça gider ve yakınlaşır, bitince eski yerine döner.
// Anlatım sırasında oyun zamanı durur (TimeManager çarpanı 0), görsel efektler devam eder.
// Enter / Boşluk / tıklama: sonraki cümle (yazı akarken basılırsa cümle hemen tamamlanır). "Tanıtımı geç": hepsini atlar.
// Köye ilk gelişte köyü gezdirir; tren ve heliped ilk açıldığında tekrar gelip onları anlatır. Görülenler kayda yazılır (EconomySaveData).
// Zeynep'in kamera ve menü dosyalarına dokunmaz: tanıtım sırasında CameraController'ı kısa süre kapatıp kamerayı kendisi yönetir.
public class ZesnaGuide : MonoBehaviour
{
    public static ZesnaGuide Instance { get; private set; }
    public static bool IsShowing { get; private set; }

    [Header("Zesna'nın resimleri (Art/Characters)")]
    [SerializeField] Sprite normalSprite;   // gülümseyen
    [SerializeField] Sprite talkSprite;     // ağzı açık gülen (heyecanlı cümlelerde)
    [SerializeField] Sprite waveSprite;     // el sallayan (selamlaşma ve vedalaşma)
    [SerializeField] Sprite worriedSprite;  // endişeli (hırsız, depo doldu). Boşsa normal yüz kullanılır

    [Header("Balıkçı Fatma Teyze (sahil ekranında)")]
    [SerializeField] Sprite fatmaNormalSprite;  // sepetini tutan, gülümseyen
    [SerializeField] Sprite fatmaHappySprite;   // sepetini kaldırıp gülen

    [Header("Muhtar Hasan Amca (Zesna'yla sohbet ederken)")]
    [SerializeField] Sprite hasanNormalSprite;  // defter kolunun altında, gülümseyen
    [SerializeField] Sprite hasanWaveSprite;    // kasketini kaldırıp selam veren
    [Tooltip("Hasan Amca'nın gülme sesi (ho ho ho gibi). Her karşılaşmada bir kez, ilk konuştuğunda çalar")]
    [SerializeField] AudioClip hasanLaugh;
    [Range(0f, 1f)] [SerializeField] float hasanLaughVolume = 0.8f;

    [Header("Ayarlar")]
    [SerializeField] float charsPerSecond = 28f;  // yazının akış hızı (harf / saniye)
    [SerializeField] float startDelay = 1.2f;   // oyun başladıktan kaç saniye sonra gelsin
    [SerializeField] float zoomScale = 1f;      // yakınlaşmaların hepsini birlikte ayarlar (küçük = daha yakın)

    enum Focus { None, Field, Weather, Stand, Storage, Animals, Compost, Dog, Village, Train, Helipad, VillageEntrance, VillageSquare, VillageBakery, Thief, Chest, Mill, FisherHouse, FisherBeach }

    struct Line
    {
        public string text; public Focus focus; public bool wave, askName, worried, hasan, fatma;
        public Line(string text, Focus focus = Focus.None, bool wave = false, bool askName = false, bool worried = false, bool hasan = false, bool fatma = false)
        { this.text = text; this.focus = focus; this.wave = wave; this.askName = askName; this.worried = worried; this.hasan = hasan; this.fatma = fatma; }
    }

    // Balıkçı Fatma Teyze'nin cümlesi (sahil ekranında)
    static Line Fatma(string text, Focus focus = Focus.FisherHouse, bool happy = false) => new Line(text, focus, happy, fatma: true);

    // Hasan Amca'nın cümlesi (konuşma kutusunda onun yüzü ve adı görünür)
    static Line Hasan(string text, Focus focus = Focus.VillageEntrance, bool wave = false) => new Line(text, focus, wave, hasan: true);

    // ---------- Konuşmalar ----------
    static readonly Line[] Intro =
    {
        new Line("Merhaba! Ben Zesna, köyün fırıncısıyım. Bu güzel çiftlik artık senin! Ama önce tanışalım, senin adın ne?", Focus.None, true, true),
        new Line("Memnun oldum {ad}! Çiftliğin biraz bakım istiyor ama birlikte onu köyün en bereketli çiftliği yapabiliriz. Hadi sana etrafı göstereyim!", Focus.None),
        new Line("Şu tarlalar senin altın madenin. Önce toprağı sür, sonra alttaki çubuktan bir tohum seçip ek. Ekinler olgunlaşınca üstlerine tıklayıp hasat edebilirsin. Her ekim ve hasat sana deneyim kazandırır.", Focus.Field),
        new Line("Şu panoya her sabah bir göz at, yarının havasını o söyler. Yağmurlu günlerde ekinler bir buçuk kat hızlı büyür, kurak günlerde ise yavaşlar. Ekimini havaya göre planlarsan hasadın çok daha erken gelir!", Focus.Weather),
        new Line("Burası tezgâhın. Üstüne tıklayıp pazarı açınca köylüler birer birer gelir, ne istediklerini başlarının üstünde görürsün. Çabuk verirsen bahşiş de kazanırsın, ama çok bekletirsen küsüp giderler ve itibarın düşer.", Focus.Stand),
        new Line("Ama merak etme, ilk müşterilerin benden! Köylülere seni ben anlattım, ilk üç gün biri beklemekten sıkılıp gitse bile itibarın düşmez. Rahat rahat öğren!", Focus.Stand),
        new Line("Hasadın silo ve ambarda saklanır: tahıllar siloya, diğer her şey ambara gider. Ürünler zamanla bayatlar ve ucuzlar, en iyisi taze taze satmak. Yer daralırsa depoya tıklayıp büyütebilirsin.", Focus.Storage),
        new Line("Ambarın içinde ne var merak edersen üstüne sağ tıkla. Hangi üründen kaç tane olduğunu ve ne kadar yer kaldığını hemen görürsün.", Focus.Storage),
        new Line("Kümesteki tavuklar yumurta, ahırdaki inek de süt verir. Bunları toplayıp tezgâhta satabilir ya da ileride gelecek tren siparişlerinde kullanabilirsin.", Focus.Animals),
        new Line("Kümese ya da ahıra sağ tıklarsan içeri bakabilirsin! Hayvanlarını, ne yediklerini ve ürünün ne zaman hazır olacağını orada görürsün. Hayvanlara tıklarsan seni selamlarlar.", Focus.Animals),
        new Line("Bozulan ürünleri sakın çöpe atma! Kompost kutusuna koyarsan gübreye dönüşür. Gübrelediğin ekinler iki kat hızlı büyür.", Focus.Compost),
        new Line("Bu da Simit, çiftliğin neşeli bekçisi! Adını ben koydum, fırından hiç eksik olmaz!", Focus.Dog),
        new Line("Bazı günler etrafa yapboz parçaları saklanır, gözünü dört aç. Parçaları topladıkça kartların tamamlanır, albümüne C tuşuyla bakabilirsin. Ama itibarın düşükse parçaları alamazsın, köylülere iyi davran!", Focus.Dog),
        new Line("Köye gitmek istediğinde V tuşuna basman yeterli. Köyde tohum alabilir, kartlarını satabilir ve beni fırında ziyaret edebilirsin!", Focus.None),
        new Line("Şimdilik anlatacaklarım bu kadar {ad}. Yeni bir şey açıldığında yine yanına geleceğim. Bol bereketli hasatlar!", Focus.None, true)
    };

    // Köye ilk gelişte (köy penceresinin sahneleri sırayla gösterilir)
    static readonly Line[] VillageTour =
    {
        new Line("Köye hoş geldin {ad}! Burası köyün girişi. Gel, sana etrafı göstereyim.", Focus.VillageEntrance, true),
        new Line("Bu ilan panosuna köylüler isteklerini asacak. Yakında buradan küçük görevler alıp ödüller kazanabileceksin. Yanındaki yön tabelası ise seni istediğin zaman çiftliğe geri götürür.", Focus.VillageEntrance),
        new Line("İşte köyün kalbi, meydan! Soldaki Koleksiyoncu, tamamladığın yapboz kartlarını çok iyi paraya alır. Ortadaki Tohumcu'da ise paket paket indirimli tohum ve gübre bulursun.", Focus.VillageSquare),
        new Line("Fıskiyeye bir coin atıp dilek tutmayı unutma, kim bilir belki tutar! Sağdaki süs dükkânı şimdilik kapalı, çok tecrübeli bir çiftçi olunca kapılarını açacak.", Focus.VillageSquare),
        new Line("Burası da benim fırınım! Henüz açılmadı ama hazırlıklar sürüyor, yakında bütün köy mis gibi ekmek kokacak. Bu arada kuyunun suyu buz gibidir, bir yudum içmeden gitme.", Focus.VillageBakery),
        new Line("Köyde gezinmek için ekranın kenarlarındaki tabelaları kullanabilirsin. İyi alışverişler, yine bekleriz!", Focus.VillageBakery, true)
    };
    const int VillageTourId = 100; // kayıtta "köy turu görüldü" işareti

    // Tren açıldıktan sonraki günden itibaren köye ilk gidişte: Zesna, muhtar Hasan Amca'yla tanıştırır
    static readonly Line[] HasanIntro =
    {
        new Line("Dur bir dakika {ad}! Köyün muhtarı Hasan Amca'yla daha tanışmadın, değil mi? Gel, seni hemen tanıştırayım!", Focus.VillageEntrance),
        new Line("Merhaba Hasan Amca! Bak, sana bahsettiğim yeni çiftçi bu, adı {ad}.", Focus.VillageEntrance, true),
        Hasan("Hoş geldin {ad}! Ben bu köyün muhtarı Hasan. Zesna seni öyle çok anlattı ki, artık fırında ekmekten çok senin hasadın konuşuluyor!", wave: true),
        new Line("Hasan Amca, abartma ama!", Focus.VillageEntrance),
        Hasan("Abartmıyorum kızım. Tren istasyonunu açtırdığını duydum, köyümüz uzun zamandır böyle çalışkan bir çiftçi görmedi. Hepimiz çok sevindik."),
        Hasan("Şu gördüğün ilan panosuna köylülerin isteklerini ben asacağım. Ama önce çiftliğin biraz daha büyüsün. Hazır olduğunda seni çağırırım, sana göre işlerim var!"),
        new Line("Duydun {ad}! Hasan Amca'nın işleri hep güzel ödüllüdür, şimdiden hazırlan!", Focus.VillageEntrance, true)
    };
    const int HasanIntroId = 104;

    // İlan panosu açılınca (BalanceSettings.questBoardLevel) köye ilk gidişte: Hasan Amca görevleri anlatır
    static readonly Line[] HasanBoard =
    {
        Hasan("Seni bekliyordum {ad}! Çiftliğin öyle güzel büyüdü ki, artık sana iş verme zamanı geldi.", wave: true),
        Hasan("Bak, ilan panosu artık açık. Her sabah buraya köylülerin isteklerinden üç iş asacağım: satış yapmak, ürün toplamak, bana bir şeyler getirmek gibi."),
        Hasan("İşlerin çoğu sen çalıştıkça kendiliğinden ilerler. \"Getir\" yazanları ise buraya gelip teslim edersin. Bitirdiğin işin ödülünü de panodan alırsın."),
        Hasan("En zor işin ödülü bir kart parçası, gerisi coin, deneyim ya da ürün. Gün bitince yeni işler gelir. Ödülünü almayı unutursan da merak etme, ben sana gönderirim!")
    };
    const int HasanBoardId = 105;

    // Değirmen alınınca, çiftliğe dönüşte bir kez
    static readonly Line[] MillLines =
    {
        new Line("Müjde {ad}! Değirmenin çiftliğine kuruldu, şuna bir bak!", Focus.Mill, true),
        new Line("İçine 12 buğday koyarsan beş dakikada bir çuval un öğütür. Çalışırken pervanesi döner, üstündeki çubuktan ne kadar kaldığını görürsün. Un hazır olunca üstüne tıklayıp alırsın.", Focus.Mill),
        new Line("Benim fırınım da çok yakında açılıyor, birkaç seviye sonra! Un bozulmaz, sen şimdiden biriktir. Fırın açılınca hepsini getir, sana iyi para veririm!", Focus.Mill)
    };
    const int MillTipId = 106;

    // Değirmen Tohumcu'da satılmaya başlayınca (BalanceSettings.millLevel) köye ilk gidişte
    static readonly Line[] MillForSaleLines =
    {
        new Line("{ad}, bir müjdem var! Tohumcu artık un değirmeni satıyor. Buğdaylarını una çevirirsen çok daha kazançlı olur.", Focus.VillageSquare, true),
        new Line("Değirmen biraz pahalı ama değer. Birkaç seviye sonra benim fırınım da açılacak, unlarını bana satarsın!", Focus.VillageSquare)
    };
    const int MillForSaleTipId = 110;

    // Sahil açılınca (BalanceSettings.fisherLevel) köye ilk gidişte, köy girişinde
    static readonly Line[] FisherTipLines =
    {
        new Line("{ad}, sana bir şey söyleyeceğim. Sahildeki balıkçı Fatma Teyze'yi tanır mısın? Köyün en tatlı teyzesidir, benim de çocukluğumdan beri komşum.", Focus.VillageEntrance),
        new Line("Son zamanlarda dizleri ağrıyor, oltayı eskisi gibi tutamıyor. Biraz yardıma ihtiyacı var.", Focus.VillageEntrance, worried: true),
        new Line("Şu toprak yol sahile iner. İstediğin zaman gidip ona yardım edebilirsin, eminim sana çok iyi bakacaktır!", Focus.VillageEntrance, true)
    };
    const int FisherTipId = 109;

    // Sahile ilk gelişte Fatma Teyze kendini tanıtır
    static readonly Line[] FatmaIntro =
    {
        Fatma("Hoş geldin evladım! Ben Fatma, bu sahilde yıllardır balık tutarım. Zesna seni çok anlattı, {ad} sen misin?", Focus.FisherHouse, true),
        Fatma("Dizlerim eskisi gibi değil, oltayı tutmak zorlaşıyor. Bana yardım edersen çok sevinirim."),
        Fatma("Gel, iskeleye gidelim. Oltayı at, şamandıra suya batınca hemen çek. Geç kalırsan balık kaçar, erken çekersen de ürker!", Focus.FisherBeach),
        Fatma("Tuttuğun her beş balıktan ikisi senin. Köylüler balığa bayılır, tezgâhta iyi para eder. Yardımını da bütün köye anlatırım, itibarın artar.", Focus.FisherBeach),
        Fatma("Hadi bakalım, rastgele!", Focus.FisherBeach, true)
    };
    const int FatmaIntroId = 108;

    // Fatma Teyze'nin kapısına tıklayınca (biri rastgele)
    static readonly string[] FatmaChat =
    {
        "Bugün deniz çok sakin, balıklar kıyıya yakın. Tam olta günü!",
        "Gençken bir lüfer tutmuştum, kolum kadar! Kimse inanmadı ama.",
        "Zesna'nın ekmeğiyle balık, bundan güzel sofra olmaz evladım.",
        "Şamandıra batınca hemen çek, balık beklemez!",
        "Gel otur biraz, çay demledim. Sonra iskeleye inersin."
    };

    // Fırın açılınca (BalanceSettings.bakeryLevel) köye ilk gidişte, fırının önünde
    static readonly Line[] BakeryLines =
    {
        new Line("{ad}! Sonunda oldu, fırınım açıldı! Bak, kepenkleri kaldırdım, vitrin mis gibi ekmeklerle doldu.", Focus.VillageBakery, true),
        new Line("Bundan sonra ekmeklerimi senin unundan yapmak istiyorum! Değirmende öğüttüğün unu bana getir, her çuvalına iyi para veririm. Fırına tıklaman yeterli.", Focus.VillageBakery),
        new Line("Senin taze ununla yaptığım ekmekler bütün köyün sofrasına gidecek. Şimdiden çok teşekkür ederim!", Focus.VillageBakery, true)
    };
    const int BakeryTipId = 107;
    int trainUnlockedDay;   // trenin açıldığı gün (Hasan Amca ertesi günden itibaren görünür)

    // İlk hırsız geldiğinde
    static readonly Line[] ThiefLines =
    {
        new Line("Aman {ad}! Bir hırsız depona doğru sinsice yaklaşıyor! Simit onu çoktan fark etti.", Focus.Thief, worried: true),
        new Line("Hemen üstüne tıkla, korkup çaldıklarını bırakır ve kaçar! Yetişemezsen deponden birkaç ürün götürür. Tohumcu'dan depo kilidi alırsan hırsızlar daha seyrek gelir.", Focus.Thief, worried: true)
    };
    const int ThiefTipId = 101;

    // İlk ödül sandığı gelince (RewardChestSpawner çağırır)
    static readonly Line[] ChestLines =
    {
        new Line("Tebrikler {ad}, seviye atladın! Bak, emeğinin karşılığı olarak sana bir ödül sandığı geldi.", Focus.Chest, true),
        new Line("Sandığın üstüne tıkla, içinden çıkan ürünler doğrudan deponu dolduracak, bazen yanında biraz coin de olur. Depon doluysa önce biraz yer açman gerekebilir. Her yeni seviyede yeni bir sandık gelecek!", Focus.Chest)
    };
    const int ChestTipId = 102;

    // Depo ilk kez dolunca bir kez
    static readonly Line[] StorageFullLines =
    {
        new Line("Aa {ad}, depon ağzına kadar doldu! Böyle kalırsa yeni hasadını koyacak yer bulamazsın.", Focus.Storage, worried: true),
        new Line("Depoya tıklarsan coin karşılığı büyütebilirsin, her büyütmede daha fazla ürün sığar. Ya da tezgâhta biraz satış yapıp yer aç, bayatlamadan satmak zaten en kârlısı!", Focus.Storage)
    };
    const int StorageFullTipId = 103;

    static readonly Line[] TrainLines =
    {
        new Line("Müjde {ad}! Tren yolu açıldı! Artık çiftliğine düzenli olarak yük treni uğrayacak.", Focus.Train, true),
        new Line("Tren istasyona gelince istediği ürünleri gösterir. Hepsini yüklersen tezgâhtan çok daha fazla coin ve bolca deneyim kazanırsın. Ama dikkat, tren sonsuza kadar beklemez, süresi dolarsa boş gider!", Focus.Train)
    };

    static readonly Line[] HelipadLines =
    {
        new Line("Vay canına, helikopter pisti açıldı! Artık uzak şehirlerden acil siparişler gelecek.", Focus.Helipad, true),
        new Line("Helikopter siparişlerinin süresi kısadır, ama ödülleri iki katıdır ve itibarını da artırır. Depoda hep biraz ürün bulundurursan bu fırsatları kaçırmazsın!", Focus.Helipad)
    };

    // ---------- Kayıt ----------
    bool introSeen;
    string playerName = "";

    // Oyuncunun adı (Zesna sorar). Diğer yerler de kullanabilir, örn. "Teşekkürler {ad}!"
    public static string PlayerName => Instance != null && !string.IsNullOrEmpty(Instance.playerName) ? Instance.playerName : "Çiftçi";
    readonly List<int> tipsSeen = new List<int>(); // gösterilmiş FeatureId'ler

    public void GetSaveData(out bool intro, out List<int> tips, out string name)
    {
        intro = introSeen; tips = new List<int>(tipsSeen); name = playerName;
    }

    public void LoadSaveData(bool intro, List<int> tips, string name)
    {
        introSeen = intro;
        playerName = name ?? "";
        tipsSeen.Clear();
        if (tips != null) tipsSeen.AddRange(tips);
        // Yüklenen kayıtta zaten gösterilmişleri sıradan çıkar
        if (introSeen) pending.RemoveAll(p => p.lines == Intro);
        pending.RemoveAll(p => p.feature >= 0 && tipsSeen.Contains(p.feature));
    }

    // ---------- Sıra ----------
    class Pending { public Line[] lines; public int feature = -1; public bool village, fisher; }
    readonly List<Pending> pending = new List<Pending>();
    bool ready;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) { Instance = null; IsShowing = false; }
    }

    void OnEnable() { GameEvents.OnFeatureUnlocked += HandleUnlock; GameEvents.OnStorageFull += HandleStorageFull; GameEvents.OnItemsChanged += CheckStorageFull; }
    void OnDisable() { GameEvents.OnFeatureUnlocked -= HandleUnlock; GameEvents.OnStorageFull -= HandleStorageFull; GameEvents.OnItemsChanged -= CheckStorageFull; }

    void Start()
    {
        // Tanıtım sıraya girer; "Devam Et" ile kayıt yüklenirse ve daha önce görülmüşse LoadSaveData onu sıradan çıkarır
        if (!introSeen) pending.Insert(0, new Pending { lines = Intro });
        ready = true;
        menuClosedAt = Time.unscaledTime;
    }

    float menuClosedAt;

    // VillagePanel çağırır: köy ilk kez açıldığında tur
    // ThiefSpawner çağırır: ilk hırsızda ne yapılacağını anlat (anlatım sırasında oyun zamanı durur, hırsız da bekler)
    public void OnThiefAppeared()
    {
        if (tipsSeen.Contains(ThiefTipId) || pending.Exists(p => p.feature == ThiefTipId)) return;
        pending.Insert(0, new Pending { lines = ThiefLines, feature = ThiefTipId });
        menuClosedAt = Time.unscaledTime - startDelay; // beklemeden başla
    }

    // RewardChestSpawner çağırır: ilk sandıkta ne yapılacağını anlat
    public void OnChestAppeared()
    {
        if (tipsSeen.Contains(ChestTipId) || pending.Exists(p => p.feature == ChestTipId)) return;
        pending.Add(new Pending { lines = ChestLines, feature = ChestTipId });
    }

    // Depo ağzına kadar dolunca da (sığmayan ürün gelmeden) anlat
    void CheckStorageFull()
    {
        var inv = InventoryManager.Instance;
        if (inv == null || tipsSeen.Contains(StorageFullTipId)) return;
        if (inv.GetFreeSpace(StorageType.Silo) <= 0) HandleStorageFull(StorageType.Silo);
        else if (inv.GetFreeSpace(StorageType.Barn) <= 0) HandleStorageFull(StorageType.Barn);
    }

    // Depo ilk kez dolunca büyütülebildiğini anlat
    void HandleStorageFull(StorageType type)
    {
        if (tipsSeen.Contains(StorageFullTipId) || pending.Exists(p => p.feature == StorageFullTipId)) return;
        pending.Add(new Pending { lines = StorageFullLines, feature = StorageFullTipId });
    }

    // VillagePanel çağırır: değirmen alındı (anlatım çiftliğe dönünce gelir)
    // FisherPanel çağırır: sahile ilk gelişte Fatma Teyze tanıtır
    public void OnFisherOpened()
    {
        if (tipsSeen.Contains(FatmaIntroId) || pending.Exists(p => p.feature == FatmaIntroId)) return;
        pending.Add(new Pending { lines = FatmaIntro, feature = FatmaIntroId, fisher = true });
        menuClosedAt = Time.unscaledTime - startDelay + 0.3f;
    }

    // Fatma Teyze'nin kapısına tıklayınca kısa bir sohbet (kaydedilmez, her seferinde)
    public void TalkToFatma()
    {
        if (IsShowing || pending.Exists(p => p.fisher)) return;
        pending.Add(new Pending { lines = new[] { Fatma(FatmaChat[Random.Range(0, FatmaChat.Length)], Focus.FisherHouse, true) }, fisher = true });
        menuClosedAt = Time.unscaledTime - startDelay;
    }

    public void OnMillBought()
    {
        if (tipsSeen.Contains(MillTipId) || pending.Exists(p => p.feature == MillTipId)) return;
        pending.Add(new Pending { lines = MillLines, feature = MillTipId });
    }

    public void OnVillageOpened()
    {
        bool added = false;
        if (!tipsSeen.Contains(VillageTourId) && !pending.Exists(p => p.feature == VillageTourId))
        {
            pending.Add(new Pending { lines = VillageTour, feature = VillageTourId, village = true });
            added = true;
        }
        // Hasan Amca: tren açıldıktan sonraki günden itibaren (köy turundan sonra sıraya girer)
        var unlocks = UnlockManager.Instance;
        int day = TimeManager.Instance != null ? TimeManager.Instance.CurrentDay : 0;
        if (unlocks != null && unlocks.IsUnlocked(FeatureId.TrainStation) && day > trainUnlockedDay
            && !tipsSeen.Contains(HasanIntroId) && !pending.Exists(p => p.feature == HasanIntroId))
        {
            pending.Add(new Pending { lines = HasanIntro, feature = HasanIntroId, village = true });
            added = true;
        }
        // Değirmen satılmaya başladıysa Zesna haber verir (henüz alınmadıysa)
        int lvl = ProgressionManager.Instance != null ? ProgressionManager.Instance.Level : 1;
        if (BalanceSettings.Instance != null && lvl >= BalanceSettings.Instance.millLevel && !FlourMill.Owned
            && !tipsSeen.Contains(MillForSaleTipId) && !pending.Exists(p => p.feature == MillForSaleTipId))
        {
            pending.Add(new Pending { lines = MillForSaleLines, feature = MillForSaleTipId, village = true });
            added = true;
        }

        // Sahil açıldıysa Zesna, Fatma Teyze'nin yardıma ihtiyacı olduğunu anlatır
        if (FisherPanel.IsUnlocked && !tipsSeen.Contains(FisherTipId) && !pending.Exists(p => p.feature == FisherTipId))
        {
            pending.Add(new Pending { lines = FisherTipLines, feature = FisherTipId, village = true });
            added = true;
        }

        // Fırın açıldıysa Zesna fırınının önünde karşılar
        int level = ProgressionManager.Instance != null ? ProgressionManager.Instance.Level : 1;
        if (BalanceSettings.Instance != null && level >= BalanceSettings.Instance.bakeryLevel
            && !tipsSeen.Contains(BakeryTipId) && !pending.Exists(p => p.feature == BakeryTipId))
        {
            pending.Add(new Pending { lines = BakeryLines, feature = BakeryTipId, village = true });
            added = true;
        }

        // İlan panosu açıldıysa Hasan Amca görevleri anlatır (tanışmadan sonra sıraya girer)
        if (QuestBoard.IsUnlocked && !tipsSeen.Contains(HasanBoardId) && !pending.Exists(p => p.feature == HasanBoardId))
        {
            pending.Add(new Pending { lines = HasanBoard, feature = HasanBoardId, village = true });
            added = true;
        }
        if (added) menuClosedAt = Time.unscaledTime - startDelay + 0.3f; // köy açılır açılmaz kısa bir beklemeyle başla
    }

    void HandleUnlock(FeatureId f)
    {
        int id = (int)f;
        if (f == FeatureId.TrainStation && TimeManager.Instance != null) trainUnlockedDay = TimeManager.Instance.CurrentDay;
        if (tipsSeen.Contains(id) || pending.Exists(p => p.feature == id)) return;
        if (f == FeatureId.TrainStation) pending.Add(new Pending { lines = TrainLines, feature = id });
        else if (f == FeatureId.Helipad) pending.Add(new Pending { lines = HelipadLines, feature = id });
    }

    void Update()
    {
        // Konuşma sürerken Esc ile menü açılırsa konuşma kutusu gizlenir (menünün üstünü kapatıp tıklamaları yutmasın),
        // menü kapanınca kaldığı yerden geri gelir
        if (root != null) root.SetActive(!MenuPanel.IsOpen);
        if (MenuPanel.IsOpen || CollectionAlbum.IsOpen || LoadingScreen.IsShowing) { menuClosedAt = Time.unscaledTime; return; } // başka pencere açıkken bekle
        if (!ready || IsShowing || pending.Count == 0) return;
        if (Time.unscaledTime - menuClosedAt < startDelay) return; // pencere kapandıktan biraz sonra gelsin

        // Köy açıkken sadece köy turu, çiftlikteyken sadece çiftlik anlatımları
        int index = pending.FindIndex(p => p.fisher ? FisherPanel.IsOpen : !FisherPanel.IsOpen && p.village == VillagePanel.IsOpen);
        if (index < 0) return;
        var next = pending[index];
        pending.RemoveAt(index);
        StartCoroutine(Play(next));
    }

    // Test için: Inspector'da bileşenin ⋮ menüsünden
    [ContextMenu("Test/Tanıtımı baştan göster")]
    void TestIntro() { introSeen = false; pending.Insert(0, new Pending { lines = Intro }); ready = true; }

    [ContextMenu("Test/Tren anlatımını göster")]
    void TestTrain() => pending.Add(new Pending { lines = TrainLines, feature = (int)FeatureId.TrainStation });

    // Hasan Amca'nın gülmesi. VillagePanel da çağırır (ilan panosu açılınca)
    public void PlayHasanLaugh()
    {
        if (hasanLaugh == null) return;
        if (voiceSource == null) { voiceSource = gameObject.AddComponent<AudioSource>(); voiceSource.playOnAwake = false; }
        voiceSource.PlayOneShot(hasanLaugh, hasanLaughVolume * GameSettings.Current.sfxVolume);
    }

    [ContextMenu("Test/Hasan Amca tanışmasını göster (köydeyken)")]
    void TestHasan() => pending.Add(new Pending { lines = HasanIntro, feature = HasanIntroId, village = true });

    [ContextMenu("Test/Hasan Amca pano anlatımını göster (köydeyken)")]
    void TestHasanBoard() => pending.Add(new Pending { lines = HasanBoard, feature = HasanBoardId, village = true });

    // ---------- Oynatma ----------
    GameObject root;
    RectTransform portrait, box;
    Image portraitImage;
    CanvasGroup group;
    TMPro.TextMeshProUGUI text, hint, nameText;
    RectTransform namePlate;
    bool skipAll;
    bool laughedThisTalk;   // Hasan Amca bu konuşmada güldü mü (her karşılaşmada bir kez)
    AudioSource voiceSource;

    IEnumerator Play(Pending p)
    {
        if (UIRoot.Instance == null) yield break;
        IsShowing = true;
        skipAll = false;
        laughedThisTalk = false;

        // Oyun zamanı durur (ekinler büyümez, gün ilerlemez) ama yağmur, köpek gibi görsel şeyler hareket etmeye devam eder.
        // Bu yüzden Time.timeScale yerine TimeManager'ın zaman çarpanı sıfırlanır. Kamera bizde.
        var timeManager = TimeManager.Instance;
        float oldMultiplier = timeManager != null ? timeManager.TimeMultiplier : 1f;
        if (timeManager != null) timeManager.SetTimeMultiplier(0f);
        var cam = Camera.main;
        var controller = cam != null ? cam.GetComponent<CameraController>() : null;
        if (controller != null) controller.enabled = false;
        Vector3 camStart = cam != null ? cam.transform.position : Vector3.zero;
        float sizeStart = cam != null ? cam.orthographicSize : 0f;

        BuildUI();
        // Konuşmayı Zesna değil başkası açıyorsa ilk anda onun yüzü ve adı görünsün (Zesna bir an belirmesin)
        if (p.lines.Length > 0)
        {
            Line first = p.lines[0];
            if (first.fatma && fatmaNormalSprite != null) { portraitImage.sprite = fatmaNormalSprite; nameText.text = "Balıkçı Fatma Teyze"; namePlate.sizeDelta = new Vector2(290f, namePlate.sizeDelta.y); }
            else if (first.hasan && hasanNormalSprite != null) { portraitImage.sprite = hasanNormalSprite; nameText.text = "Muhtar Hasan Amca"; namePlate.sizeDelta = new Vector2(270f, namePlate.sizeDelta.y); }
        }
        yield return Fade(0f, 1f, 0.35f);

        Coroutine move = null;
        for (int i = 0; i < p.lines.Length && !skipAll; i++)
        {
            Line line = p.lines[i];

            // Sahildeyken: Fatma'nın evi ya da iskele
            if (p.fisher)
            {
                if (FisherPanel.Instance != null) FisherPanel.Instance.ShowScene(line.focus == Focus.FisherBeach ? 1 : 0);
            }
            // Köydeyken kamera yerine köyün o sahnesine geçilir
            else if (p.village)
            {
                int villageScene = line.focus == Focus.VillageEntrance ? 0 : line.focus == Focus.VillageSquare ? 1 : 2;
                if (VillagePanel.Instance != null) VillagePanel.Instance.ShowScene(villageScene);
            }
            // Kamera anlatılan şeye gider (bulunamazsa başlangıç yerine döner)
            else if (cam != null)
            {
                Vector3 targetPos = camStart; float targetSize = sizeStart;
                if (TryFindFocus(line.focus, out Vector3 point))
                {
                    targetPos = CenterOn(cam, camStart, point);
                    targetSize = Mathf.Min(sizeStart, ZoomFor(line.focus) * zoomScale);
                }
                if (move != null) StopCoroutine(move);
                move = StartCoroutine(MoveCamera(cam, targetPos, targetSize, 1.4f));
            }

            yield return Say(line);
        }

        // Kapanış: kamera eski yerine, oyun devam
        if (cam != null && !p.village && !p.fisher)
        {
            if (move != null) StopCoroutine(move);
            yield return MoveCamera(cam, camStart, sizeStart, 1f);
        }
        yield return Fade(1f, 0f, 0.3f);
        if (root != null) Destroy(root);

        if (controller != null) controller.enabled = true;
        if (timeManager != null) timeManager.SetTimeMultiplier(oldMultiplier > 0f ? oldMultiplier : 1f);

        if (p.lines == Intro) introSeen = true;
        if (p.feature >= 0 && !tipsSeen.Contains(p.feature)) tipsSeen.Add(p.feature);
        IsShowing = false;
    }

    // Bir cümle: yazı harf harf akar, Zesna konuşur; Enter ile devam
    IEnumerator Say(Line line)
    {
        string said = line.text.Replace("{ad}", PlayerName);
        text.text = said;
        text.maxVisibleCharacters = 0;
        hint.alpha = 0f;
        int total = said.Length;
        float shown = 0f;
        StartCoroutine(Hop());

        // Yüz ifadesi: el sallama, heyecanlı (ünlemli) cümlede güler yüz, diğerlerinde tatlı gülümseme
        // Hasan Amca bu karşılaşmada ilk kez konuşuyorsa güler
        if (line.hasan && !laughedThisTalk) { laughedThisTalk = true; PlayHasanLaugh(); }

        // Konuşan kişi: isim plakası ve yüz
        bool hasan = line.hasan && hasanNormalSprite != null;
        bool fatma = line.fatma && fatmaNormalSprite != null;
        nameText.text = hasan ? "Muhtar Hasan Amca" : fatma ? "Balıkçı Fatma Teyze" : "Zesna";
        namePlate.sizeDelta = new Vector2(hasan ? 270f : fatma ? 290f : 150f, namePlate.sizeDelta.y);
        Sprite face = hasan ? (line.wave && hasanWaveSprite != null ? hasanWaveSprite : hasanNormalSprite)
                    : fatma ? ((line.wave || said.Contains("!")) && fatmaHappySprite != null ? fatmaHappySprite : fatmaNormalSprite)
                    : line.worried && worriedSprite != null ? worriedSprite
                    : line.wave && waveSprite != null ? waveSprite
                    : said.Contains("!") && talkSprite != null ? talkSprite
                    : normalSprite;
        portraitImage.sprite = face;
        // Fatma'nın sepeti resmin sağına taşıyor: yazı biraz daha sağdan başlasın
        text.rectTransform.offsetMin = new Vector2(fatma ? 95f : 34f, text.rectTransform.offsetMin.y);

        // Yazı akarken
        while (shown < total && !skipAll)
        {
            if (!MenuPanel.IsOpen)
            {
                shown += Time.unscaledDeltaTime * charsPerSecond;
                if (NextPressed()) shown = total;   // basınca cümle hemen tamamlanır
            }
            text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));

            // Konuşurken hafifçe sallanır (ağız oynatmak yerine)
            portrait.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(Time.unscaledTime * 5f) * 1.2f); // alt ortadan döner, alt kenar ekran dışında kalır
            yield return null;
        }
        text.maxVisibleCharacters = total;
        portrait.localEulerAngles = Vector3.zero;

        if (line.askName) { yield return AskName(); yield break; }

        // Devam için bekle
        while (!skipAll)
        {
            hint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f); // "Enter" yazısı yanıp söner
            if (!MenuPanel.IsOpen && NextPressed()) break;
            yield return null;
        }
    }

    // Kutunun içinde isim yazma alanı çıkar; Enter ya da "Tamam" ile onaylanır (boş bırakılırsa "Çiftçi")
    IEnumerator AskName()
    {
        asking = true;
        bool done = false;

        var field = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(TMPro.TMP_InputField));
        field.transform.SetParent(box, false);
        var bg = field.GetComponent<Image>();
        bg.sprite = boxSprite; bg.type = Image.Type.Sliced;
        bg.color = new Color(1f, 0.92f, 0.78f);
        UIFactory.Place((RectTransform)field.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 22f), new Vector2(420f, 58f));

        var area = UIFactory.CreateRect("TextArea", field.transform);
        UIFactory.Stretch(area);
        area.offsetMin = new Vector2(20f, 6f); area.offsetMax = new Vector2(-20f, -6f);
        area.gameObject.AddComponent<RectMask2D>();

        var placeholder = UIFactory.CreateText("Placeholder", area, "Adını yaz...", 26f, TMPro.TextAlignmentOptions.Left);
        placeholder.color = new Color(0.55f, 0.42f, 0.3f, 0.7f);
        placeholder.fontStyle = TMPro.FontStyles.Italic;
        UIFactory.Stretch(placeholder.rectTransform);
        var typed = UIFactory.CreateText("Text", area, "", 26f, TMPro.TextAlignmentOptions.Left);
        typed.color = new Color(0.3f, 0.18f, 0.08f);
        UIFactory.Stretch(typed.rectTransform);

        var input = field.GetComponent<TMPro.TMP_InputField>();
        input.textViewport = area;
        input.textComponent = typed;
        input.placeholder = placeholder;
        input.characterLimit = 16;
        input.lineType = TMPro.TMP_InputField.LineType.SingleLine;
        input.onSubmit.AddListener(_ => done = true);
        input.ActivateInputField();

        var ok = UIFactory.CreateButton("Ok", box, "Tamam", 22f, () => done = true);
        UIFactory.Place((RectTransform)ok.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(470f, 26f), new Vector2(140f, 50f));

        while (!done && !skipAll) yield return null;

        playerName = input.text.Trim();
        if (playerName.Length == 0) playerName = "Çiftçi";
        Destroy(field);
        Destroy(ok.gameObject);
        yield return null;   // onaylayan Enter bir sonraki cümleyi de geçmesin
        asking = false;
        clickedBox = false;
    }

    bool asking; // isim yazılırken Enter/boşluk/tıklama "devam" sayılmaz
    bool clickedBox;
    bool NextPressed()
    {
        if (asking || MenuPanel.IsOpen) return false;   // menü açıkken Enter/boşluk konuşmayı ilerletmesin
        var kb = Keyboard.current;
        bool pressed = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
        if (clickedBox) { clickedBox = false; pressed = true; }
        return pressed;
    }

    // Konuşmaya başlarken küçük bir zıplama
    IEnumerator Hop()
    {
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            if (portrait == null) yield break;
            float k = t / 0.25f;
            portrait.anchoredPosition = new Vector2(portrait.anchoredPosition.x, PortraitBottom + Mathf.Sin(k * Mathf.PI) * 14f);
            yield return null;
        }
        if (portrait != null) portrait.anchoredPosition = new Vector2(portrait.anchoredPosition.x, PortraitBottom);
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(from, to, t / duration);
            group.alpha = k;
            portrait.anchoredPosition = new Vector2(Mathf.Lerp(portraitOut, portraitIn, k), portrait.anchoredPosition.y); // soldan kayarak girer
            yield return null;
        }
        group.alpha = to;
        portrait.anchoredPosition = new Vector2(Mathf.Lerp(portraitOut, portraitIn, to), portrait.anchoredPosition.y);
    }

    // ---------- Kamera ----------
    // Kameranın şu an baktığı yeri (zemindeki orta nokta) hedefe kaydıracak kamera konumu
    static Vector3 CenterOn(Camera cam, Vector3 camPos, Vector3 target)
    {
        Vector3 f = cam.transform.forward;
        if (Mathf.Abs(f.y) < 0.01f) return camPos;
        float t = (target.y - camPos.y) / f.y;
        Vector3 lookingAt = camPos + f * t;
        return camPos + (target - lookingAt);
    }

    IEnumerator MoveCamera(Camera cam, Vector3 pos, float size, float duration)
    {
        Vector3 p0 = cam.transform.position; float s0 = cam.orthographicSize;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            cam.transform.position = Vector3.Lerp(p0, pos, k);
            cam.orthographicSize = Mathf.Lerp(s0, size, k);
            yield return null;
        }
        cam.transform.position = pos;
        cam.orthographicSize = size;
    }

    // Her şey için ayrı yakınlık: küçük şeylere (köpek, pano) çok, geniş alanlara (tarla) daha az yakınlaşılır
    static float ZoomFor(Focus focus)
    {
        switch (focus)
        {
            case Focus.Dog: return 2.8f;
            case Focus.Thief: return 3.5f;
            case Focus.Chest: return 3.2f;
            case Focus.Mill: return 4.5f;
            case Focus.Weather: return 3.2f;
            case Focus.Compost: return 3.2f;
            case Focus.Stand: return 3.6f;
            case Focus.Storage: return 5f;
            case Focus.Animals: return 5f;
            case Focus.Field: return 5.5f;
            case Focus.Train: return 5f;
            case Focus.Helipad: return 4.5f;
            default: return 5f;
        }
    }

    // Anlatılan şeyin sahnedeki yeri (Farm sahnesine elle bir şey bağlamaya gerek kalmasın diye koddan bulunur)
    bool TryFindFocus(Focus focus, out Vector3 point)
    {
        point = Vector3.zero;
        switch (focus)
        {
            case Focus.Field: return Average(FindObjectsByType<FarmPlot>(FindObjectsSortMode.None), out point);
            case Focus.Stand:
                if (SalesStand.Instance == null) return false;
                point = SalesStand.Instance.transform.position; return true;
            case Focus.Storage: return Average(FindObjectsByType<StorageUpgrade>(FindObjectsSortMode.None), out point);
            case Focus.Weather: return One(FindAnyObjectByType<WeatherBoard>(), out point);
            case Focus.Compost: return One(FindAnyObjectByType<CompostBin>(), out point);
            case Focus.Animals:
            {
                var coop = FindAnyObjectByType<ChickenCoop>();
                var barn = FindAnyObjectByType<CowBarn>();
                if (coop != null && barn != null) { point = (coop.transform.position + barn.transform.position) * 0.5f; return true; }
                return One(coop != null ? (Component)coop : barn, out point);
            }
            case Focus.Dog: return One(FindAnyObjectByType<FarmDog>(), out point);
            case Focus.Thief: return One(FindAnyObjectByType<Thief>(), out point);
            case Focus.Chest: return One(FindAnyObjectByType<RewardChest>(), out point);
            case Focus.Mill: return One(FlourMill.Instance != null && FlourMill.Instance.gameObject.activeInHierarchy ? FlourMill.Instance : null, out point);
            case Focus.Village: return One(FindAnyObjectByType<VillageSign>(), out point);
            case Focus.Train: return Station(FeatureId.TrainStation, out point);
            case Focus.Helipad: return Station(FeatureId.Helipad, out point);
        }
        return false;
    }

    static bool One(Component c, out Vector3 point)
    {
        point = c != null ? c.transform.position : Vector3.zero;
        return c != null;
    }

    static bool Average<T>(T[] items, out Vector3 point) where T : Component
    {
        point = Vector3.zero;
        int n = 0;
        foreach (var i in items) if (i != null && i.gameObject.activeInHierarchy) { point += i.transform.position; n++; }
        if (n == 0) return false;
        point /= n;
        return true;
    }

    static bool Station(FeatureId feature, out Vector3 point)
    {
        foreach (var s in FindObjectsByType<OrderStation>(FindObjectsSortMode.None))
            if (s.Feature == feature) { point = s.transform.position; return true; }
        point = Vector3.zero;
        return false;
    }

    // ---------- Arayüz ----------
    void BuildUI()
    {
        var layer = UIRoot.Instance.MenuLayer;

        // Tam ekran görünmez perde: tanıtım sırasında çiftliğe tıklanmasın
        var blocker = UIFactory.CreatePanel("ZesnaGuide", layer, new Color(0f, 0f, 0f, 0.3f));
        UIFactory.Stretch(blocker.rectTransform);
        root = blocker.gameObject;
        group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // Konuşma kutusu: ekranın altında, neredeyse ekran boyunca
        if (boxSprite == null) boxSprite = MakeBoxSprite();
        var boxImg = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        boxImg.transform.SetParent(root.transform, false);
        boxImg.sprite = boxSprite;
        boxImg.type = Image.Type.Sliced;
        box = boxImg.rectTransform;
        box.anchorMin = new Vector2(0f, 0f); box.anchorMax = new Vector2(1f, 0f);
        box.pivot = new Vector2(0.5f, 0f);
        box.offsetMin = new Vector2(400f, 28f); box.offsetMax = new Vector2(-40f, 238f);
        boxImg.gameObject.AddComponent<Button>().onClick.AddListener(() => clickedBox = true); // kutuya tıklamak = Enter

        text = UIFactory.CreateText("Text", box, "", 28f, TMPro.TextAlignmentOptions.TopLeft);
        text.color = new Color(0.3f, 0.18f, 0.08f);
        text.enableAutoSizing = true;     // uzun cümleler kutuya sığsın diye yazı gerekirse küçülür
        text.fontSizeMin = 20f;
        text.fontSizeMax = 28f;
        UIFactory.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(34f, 40f);
        text.rectTransform.offsetMax = new Vector2(-34f, -34f);

        hint = UIFactory.CreateText("Hint", box, "Enter ile devam", 18f, TMPro.TextAlignmentOptions.BottomRight);
        hint.color = new Color(0.45f, 0.3f, 0.15f);
        UIFactory.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 12f), new Vector2(300f, 30f));

        // İsim plakası (kutunun sol üst kenarına oturur)
        var plate = UIFactory.CreatePanel("NamePlate", box, new Color(0.78f, 0.25f, 0.2f));
        UIFactory.Place(plate.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(150f, 42f));
        plate.sprite = boxSprite; plate.type = Image.Type.Sliced;
        plate.raycastTarget = false;
        namePlate = plate.rectTransform;
        nameText = UIFactory.CreateText("Name", plate.transform, "Zesna", 24f);
        nameText.color = new Color(1f, 0.95f, 0.85f);
        nameText.fontStyle = TMPro.FontStyles.Bold;
        UIFactory.Stretch(nameText.rectTransform);

        // Geç butonu (kutunun sağ üst kenarında)
        var skip = UIFactory.CreateButton("Skip", box, "Tanıtımı geç", 18f, () => skipAll = true);
        UIFactory.Place((RectTransform)skip.transform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(170f, 38f));

        // Zesna: sol altta, kutunun önünde
        portraitImage = new GameObject("Zesna", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        portraitImage.transform.SetParent(root.transform, false);
        portraitImage.sprite = normalSprite;
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;
        portrait = portraitImage.rectTransform;
        float aspect = normalSprite != null ? normalSprite.rect.width / normalSprite.rect.height : 0.9f;
        float w = PortraitHeight * aspect;
        portraitIn = w / 2f + 10f;      // ekranda (alt orta noktası)
        portraitOut = -w / 2f - 30f;    // ekranın solunda gizli
        // Resim beldeyken kesiliyor: alt kenarı ekranın biraz altında kalsın ki sallanırken/zıplarken kesik yer görünmesin
        UIFactory.Place(portrait, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(portraitOut, PortraitBottom), new Vector2(w, PortraitHeight));
    }

    const float PortraitHeight = 500f, PortraitBottom = -70f;
    float portraitIn, portraitOut;

    // Krem renkli, kahve kenarlı, yuvarlak köşeli kutu (koddan çizilir, 9-slice ile esner)
    static Sprite boxSprite;
    static Sprite MakeBoxSprite()
    {
        const int n = 96; const float r = 30f;
        Color fill = new Color(1f, 0.97f, 0.9f), line = new Color(0.45f, 0.28f, 0.12f);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - 1f - r);
                float qy = Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - 1f - r);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                Color c = Color.Lerp(fill, line, Mathf.Clamp01(d + 4.5f));
                c.a = Mathf.Clamp01(0.5f - d);
                px[y * n + x] = c;
            }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(34f, 34f, 34f, 34f));
    }
}
