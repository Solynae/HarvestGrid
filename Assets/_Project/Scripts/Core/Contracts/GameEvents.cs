using System;

// SÖZLEŞME – Sistemlerin birbirini doğrudan tanımadan haberleştiği ortak olaylar.
//
// Dinlemek (abone olmak):
//   void OnEnable()  => GameEvents.OnCoinsChanged += HandleCoins;
//   void OnDisable() => GameEvents.OnCoinsChanged -= HandleCoins;
//   Abonelik mutlaka OnDisable'da bırakılır. Yoksa yok edilen nesne çağrılmaya devam eder.
//
// Yayınlamak: sadece "Yayınlayan" yazan sistem çağırır.
//   GameEvents.RaiseCoinsChanged(coins);
//
// Neden Raise metodu? C#'ta bir event'i sadece tanımlandığı sınıf tetikleyebilir.
// Raise metodları, yayıncıya tetikleme izni verir; "event" kelimesi de dışarıdan
// birinin "=" ile bütün aboneleri silmesini engeller.
public static class GameEvents
{
    // ---------- Zaman ve hava ----------

    // Yayınlayan: WeatherSystem (1. Kişi), TimeManager.OnNewDay'den sonra.
    public static event Action<WeatherType, WeatherType> OnDayStarted; // (bugün, yarın)
    public static void RaiseDayStarted(WeatherType today, WeatherType tomorrow) => OnDayStarted?.Invoke(today, tomorrow);

    // ---------- Envanter ----------

    // Yayınlayan: InventoryManager (2. Kişi)
    public static event Action OnItemsChanged;
    public static void RaiseItemsChanged() => OnItemsChanged?.Invoke();

    // Yayınlayan: InventoryManager (2. Kişi)
    public static event Action<StorageType> OnStorageFull;
    public static void RaiseStorageFull(StorageType storage) => OnStorageFull?.Invoke(storage);

    // ---------- Ekonomi ve ilerleme ----------

    // Yayınlayan: EconomyManager (2. Kişi)
    public static event Action<int> OnCoinsChanged; // (yeni toplam)
    public static void RaiseCoinsChanged(int coins) => OnCoinsChanged?.Invoke(coins);

    // Yayınlayan: ProgressionManager (2. Kişi). Level için: OnLevelUp veya ProgressionManager.Instance.Level
    public static event Action<int, int> OnXPChanged; // (mevcut XP, gereken XP)
    public static void RaiseXPChanged(int current, int required) => OnXPChanged?.Invoke(current, required);

    // Yayınlayan: ProgressionManager (2. Kişi)
    public static event Action<int> OnLevelUp; // (yeni level)
    public static void RaiseLevelUp(int level) => OnLevelUp?.Invoke(level);

    // Yayınlayan: UnlockManager (2. Kişi)
    public static event Action<FeatureId> OnFeatureUnlocked;
    public static void RaiseFeatureUnlocked(FeatureId feature) => OnFeatureUnlocked?.Invoke(feature);

    // ---------- Müşteri ve sipariş ----------

    // Yayınlayan: ReputationManager (2. Kişi)
    public static event Action<int> OnReputationChanged; // (yeni itibar)
    public static void RaiseReputationChanged(int reputation) => OnReputationChanged?.Invoke(reputation);

    // Yayınlayan: Customer (2. Kişi)
    public static event Action OnCustomerServed;
    public static void RaiseCustomerServed() => OnCustomerServed?.Invoke();

    // Yayınlayan: Customer (2. Kişi), sabrı bitip ayrılınca
    public static event Action OnCustomerLeft;
    public static void RaiseCustomerLeft() => OnCustomerLeft?.Invoke();

    // Yayınlayan: OrderSystem (2. Kişi). Liste değişimi OrderSystem.OnOrdersChanged'da kalır.
    public static event Action OnOrderCompleted;
    public static void RaiseOrderCompleted() => OnOrderCompleted?.Invoke();

    // ---------- Arayüz ----------

    // Yayınlayan: herkes. Dinleyen: Toast (3. Kişi)
    public static event Action<string> OnToast; // (gösterilecek mesaj)
    public static void RaiseToast(string message) => OnToast?.Invoke(message);
}
