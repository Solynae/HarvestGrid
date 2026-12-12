using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 3. Kişi – Ana menü (ayrı sahne değil, Farm sahnesinin üstünde açılan panel).
// Oyun açılınca menü görünür ve oyun durur (Time.timeScale = 0).
// Butonlar: Devam (oyun içindeyken), Yeni Oyun, Kaldığın Yerden Devam Et, Ayarlar, Nasıl Oynanır, Çıkış.
// Oyun sırasında Esc aynı paneli açar ve kapatır.
// Menü açıkken kamera, tıklama ve hotbar çalışmaz (onlar MenuPanel.IsOpen'a bakar).
public class MenuPanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // Oyun sırasında "Yeni Oyun" / "Devam Et" seçilirse sahne baştan yüklenir.
    // static değişken sahne yeniden yüklenince silinmez, böylece yeni sahne ne istendiğini hatırlar.
    private enum StartRequest { None, NewGame, Continue }
    private static StartRequest pendingRequest = StartRequest.None;

    private bool gameStarted;

    private GameObject root;        // tüm menü (karartılmış arka plan)
    private RectTransform box;      // menü kutusu (yüksekliği açık sayfaya göre ayarlanır)
    private GameObject mainView;
    private GameObject settingsView;
    private GameObject howToView;
    private TextMeshProUGUI helpText;   // Nasıl Oynanır yazısı (yüksekliği içeriğe göre ayarlanır)
    private Button resumeButton;
    private Button continueButton;
    private TextMeshProUGUI musicText;
    private TextMeshProUGUI sfxText;
    private TextMeshProUGUI fullscreenText;

    private void Start()
    {
        Build();
        GameSettings.Apply();

        if (pendingRequest != StartRequest.None)
        {
            StartRequest request = pendingRequest;
            pendingRequest = StartRequest.None;
            IsOpen = false;
            root.SetActive(false);
            StartCoroutine(BeginAfterSceneReady(request));
        }
        else
        {
            Open();
        }
    }

    private void OnDestroy()
    {
        IsOpen = false;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (!IsOpen) Open();
        else if (!mainView.activeSelf) ShowView(mainView);  // alt sayfadan ana menüye dön
        else if (gameStarted) Close();                       // oyun başlamadıysa menü kapanmaz
    }

    // ---------- Aç / kapat ----------

    public void Open()
    {
        IsOpen = true;
        Time.timeScale = 0f; // oyun durur (tüm zamanlayıcılar GameDeltaTime kullandığı için)
        root.SetActive(true);
        ShowView(mainView);
    }

    public void Close()
    {
        IsOpen = false;
        Time.timeScale = 1f;
        root.SetActive(false);
    }

    private void ShowView(GameObject view)
    {
        mainView.SetActive(view == mainView);
        settingsView.SetActive(view == settingsView);
        howToView.SetActive(view == howToView);

        if (view == mainView)
        {
            resumeButton.gameObject.SetActive(gameStarted);
            continueButton.interactable = SaveSystem.HasSave;
        }
        if (view == settingsView) RefreshSettingsTexts();
        FitBoxToView((RectTransform)view.transform);
    }

    // Kutuyu açık sayfanın içeriğine göre uzatıp kısaltır (altta boşluk kalmasın)
    private void FitBoxToView(RectTransform view)
    {
        // "Nasıl Oynanır" metni uzun olduğu için o sayfada kutu daha geniş
        float width = view.gameObject == howToView ? 900f : 560f;
        box.sizeDelta = new Vector2(width, box.sizeDelta.y);
        view.sizeDelta = new Vector2(width - 40f, view.sizeDelta.y);

        // Yazı ne kadar uzunsa alanı o kadar uzun olsun (alt satırlar kesilmesin).
        // 20 = görünümün sol ve sağ iç boşluğu (10 + 10)
        if (helpText != null && view.gameObject == howToView)
        {
            float textHeight = helpText.GetPreferredValues(helpText.text, width - 40f - 20f, 0f).y;
            helpText.rectTransform.sizeDelta = new Vector2(helpText.rectTransform.sizeDelta.x, textHeight + 8f);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(view);
        float contentHeight = LayoutUtility.GetPreferredHeight(view);
        view.sizeDelta = new Vector2(view.sizeDelta.x, contentHeight);
        box.sizeDelta = new Vector2(box.sizeDelta.x, 110f + contentHeight + 20f);
    }

    // ---------- Oyunu başlatma ----------

    // Kayıt varken onay sorusunu 2. Kişi'nin MenuDecor'u soruyor ("Evet" denince bu metodu çağırıyor).
    // Burada ayrıca sorulursa oyuncu aynı soruyu iki kez görür, bu yüzden doğrudan başlatıyoruz.
    private void OnNewGame() => StartOrReload(StartRequest.NewGame);
    private void OnContinue() => StartOrReload(StartRequest.Continue);

    private void StartOrReload(StartRequest request)
    {
        if (!gameStarted)
        {
            // İlk açılış: sahne zaten temiz, doğrudan başla
            Begin(request);
            return;
        }

        // Oyun sırasında: her şey sıfırlansın diye sahneyi baştan yükle, istek static'te saklı
        pendingRequest = request;
        ReloadScene();
    }

    // Sahne yeniden yüklenince yöneticiler Start'larında kurulur (parseller, ilk gün...).
    // Kaydı ancak onlar hazır olunca yükleyebiliriz, bu yüzden iki kare bekliyoruz.
    private IEnumerator BeginAfterSceneReady(StartRequest request)
    {
        yield return null;
        yield return null;
        Begin(request);
    }

    private void Begin(StartRequest request)
    {
        if (SaveSystem.Instance != null)
        {
            if (request == StartRequest.Continue)
            {
                if (!SaveSystem.Instance.Load())
                {
                    SaveSystem.Instance.StartNewGame();
                    GameEvents.RaiseToast("Kayıt bulunamadı, yeni oyun başladı.");
                }
            }
            else
            {
                SaveSystem.Instance.StartNewGame();
            }
        }

        gameStarted = true;
        Close();
    }

    private static void ReloadScene()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        // Editörde sahne Build Settings'te olmasa da yüklensin (Sandbox sahneleri için)
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            SceneManager.GetActiveScene().path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
    }

    private void OnQuit()
    {
        if (gameStarted && SaveSystem.Instance != null) SaveSystem.Instance.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // editörde Play modunu durdurur
#else
        Application.Quit();
#endif
    }

    // ---------- Ayarlar ----------

    private void ChangeMusic(float delta)
    {
        GameSettings.Current.musicVolume = Mathf.Clamp01(Mathf.Round((GameSettings.Current.musicVolume + delta) * 10f) / 10f);
        ApplySettings();
    }

    private void ChangeSfx(float delta)
    {
        GameSettings.Current.sfxVolume = Mathf.Clamp01(Mathf.Round((GameSettings.Current.sfxVolume + delta) * 10f) / 10f);
        ApplySettings();
    }

    // Açılır listeden çözünürlük seçilince
    private void OnResolutionChanged(int index)
    {
        GameSettings.Current.resolutionIndex = index;
        ApplySettings();
    }

    private void ToggleFullscreen()
    {
        GameSettings.Current.fullscreen = !GameSettings.Current.fullscreen;
        ApplySettings();
    }

    private void ApplySettings()
    {
        GameSettings.Apply();
        GameSettings.Save();
        RefreshSettingsTexts();
    }

    private void RefreshSettingsTexts()
    {
        SettingsSaveData s = GameSettings.Current;
        musicText.text = $"Müzik: %{Mathf.RoundToInt(s.musicVolume * 100f)}";
        sfxText.text = $"Efektler: %{Mathf.RoundToInt(s.sfxVolume * 100f)}";
        fullscreenText.text = $"Tam ekran: {(s.fullscreen ? "Açık" : "Kapalı")}";
    }

    // ---------- Arayüzü oluşturma ----------

    private void Build()
    {
        // Ekranı karartan arka plan (arkadaki oyuna tıklanmasını da engeller)
        Image dim = UIFactory.CreatePanel("Menu", UIRoot.Instance.MenuLayer, new Color(0f, 0f, 0f, 0.6f));
        UIFactory.Stretch(dim.rectTransform);
        root = dim.gameObject;

        Image boxImage = UIFactory.CreateStyledPanel("Box", root.transform);
        box = boxImage.rectTransform;
        UIFactory.Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 660f));

        TextMeshProUGUI title = UIFactory.CreateText("Title", box, "<b>Harvest Grid</b>", 56f);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(520f, 80f));

        mainView = CreateView(box);
        resumeButton = AddButton(mainView, "Devam", Close);
        AddButton(mainView, "Yeni Oyun", OnNewGame);
        continueButton = AddButton(mainView, "Kaldığın Yerden Devam Et", OnContinue);
        AddButton(mainView, "Ayarlar", () => ShowView(settingsView));
        AddButton(mainView, "Nasıl Oynanır", () => ShowView(howToView));
        AddButton(mainView, "Çıkış", OnQuit);

        settingsView = CreateView(box);
        musicText = AddValueRow(settingsView, () => ChangeMusic(-0.1f), () => ChangeMusic(0.1f));
        sfxText = AddValueRow(settingsView, () => ChangeSfx(-0.1f), () => ChangeSfx(0.1f));
        TextMeshProUGUI resolutionTitle = UIFactory.CreateText("ResolutionTitle", settingsView.transform, "Çözünürlük", 24f);
        resolutionTitle.rectTransform.sizeDelta = new Vector2(0f, 30f);
        CreateResolutionDropdown(settingsView);
        fullscreenText = UIFactory.GetLabelText(AddButton(settingsView, "", ToggleFullscreen));
        AddButton(settingsView, "Geri", () => ShowView(mainView));

        howToView = CreateView(box);
        TextMeshProUGUI help = UIFactory.CreateText("Help", howToView.transform, HowToText, 18f, TextAlignmentOptions.TopLeft);
        help.rectTransform.sizeDelta = new Vector2(0f, 520f);
        helpText = help;
        AddButton(howToView, "Geri", () => ShowView(mainView));
    }

    // Çözünürlük açılır listesi (TMP_Dropdown). TextMeshPro'nun hazır dropdown'ı koddan oluşturulur,
    // sonra menüye uysun diye yazıları ve satırları büyütülür.
    private void CreateResolutionDropdown(GameObject view)
    {
        GameObject go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
        go.name = "ResolutionDropdown";
        go.transform.SetParent(view.transform, false);
        ((RectTransform)go.transform).sizeDelta = new Vector2(0f, 56f);
        TMP_Dropdown dropdown = go.GetComponent<TMP_Dropdown>();

        // Varsayılan dropdown çok küçük: yazıları ve liste satırlarını büyüt
        foreach (TMP_Text text in go.GetComponentsInChildren<TMP_Text>(true))
        {
            text.fontSize = 24f;
            if (UIFactory.Font != null) text.font = UIFactory.Font;
        }
        RectTransform template = dropdown.template;
        template.sizeDelta = new Vector2(template.sizeDelta.x, 300f);
        RectTransform content = (RectTransform)template.Find("Viewport/Content");
        RectTransform item = (RectTransform)template.Find("Viewport/Content/Item");
        if (content != null) content.sizeDelta = new Vector2(content.sizeDelta.x, 44f);
        if (item != null) item.sizeDelta = new Vector2(item.sizeDelta.x, 44f);

        // Seçenekler: ekranın desteklediği çözünürlükler
        Resolution[] resolutions = Screen.resolutions;
        List<string> options = new List<string>();
        foreach (Resolution r in resolutions)
            options.Add($"{r.width} x {r.height}  ({Mathf.RoundToInt((float)r.refreshRateRatio.value)} Hz)");
        if (options.Count == 0) options.Add($"{Screen.width} x {Screen.height}");

        dropdown.ClearOptions();
        dropdown.AddOptions(options);

        // Kayıtlı seçim yoksa şu anki ekran çözünürlüğünü seçili göster
        int current = GameSettings.Current.resolutionIndex;
        if (current < 0 || current >= resolutions.Length) current = FindCurrentResolution(resolutions);
        dropdown.SetValueWithoutNotify(current);
        dropdown.RefreshShownValue();

        dropdown.onValueChanged.AddListener(OnResolutionChanged);
    }

    private static int FindCurrentResolution(Resolution[] resolutions)
    {
        for (int i = 0; i < resolutions.Length; i++)
        {
            if (resolutions[i].width == Screen.width && resolutions[i].height == Screen.height) return i;
        }
        return Mathf.Max(0, resolutions.Length - 1);
    }

    private GameObject CreateView(Transform parent)
    {
        RectTransform view = UIFactory.CreateRect("View", parent);
        UIFactory.Place(view, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(520f, 540f));
        UIFactory.AddVerticalLayout(view.gameObject, 14f, 10);
        return view.gameObject;
    }

    private Button AddButton(GameObject view, string label, UnityEngine.Events.UnityAction onClick)
    {
        Button button = UIFactory.CreateButton(label, view.transform, label, 28f, onClick);
        ((RectTransform)button.transform).sizeDelta = new Vector2(0f, 62f);
        return button;
    }

    // "[-]  Müzik: %60  [+]" satırı. Ortadaki yazı döndürülür, ayar değişince güncellenir.
    private TextMeshProUGUI AddValueRow(GameObject view, UnityEngine.Events.UnityAction minus, UnityEngine.Events.UnityAction plus)
    {
        RectTransform row = UIFactory.CreateRect("Row", view.transform);
        row.sizeDelta = new Vector2(0f, 62f);

        Button minusButton = UIFactory.CreateButton("Minus", row, "-", 34f, minus);
        UIFactory.Place((RectTransform)minusButton.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(80f, 62f));

        Button plusButton = UIFactory.CreateButton("Plus", row, "+", 34f, plus);
        UIFactory.Place((RectTransform)plusButton.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(80f, 62f));

        TextMeshProUGUI text = UIFactory.CreateText("Value", row, "", 28f);
        UIFactory.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 62f));
        return text;
    }

    private const string HowToText =
        "<b>Amaç:</b> Çiftliğini büyüt, XP kazanıp level atla, koleksiyon kartlarını tamamla.\n\n" +
        "<b>Çiftlik</b>\n" +
        "• Boş parsele tıkla: sür. 1–5 ile tohum seç, parsele tıkla: ek. Tohum bitince ekim coin ister.\n" +
        "• Sarı parsele tıkla: hasat. Ürünler Silo/Ambar'a girer; depoya tıklayıp coin'le büyütebilirsin.\n" +
        "• Kümes buğday, ahır mısır ister. Binalara sağ tıkla: hayvanlar ve bilgi paneli.\n" +
        "• Ürünler bayatlar (%60 fiyat), sonra bozulur. Bozukları komposta götür: gübre olur.\n" +
        "• 6 ile gübre seç, büyüyen ekine tıkla: 2 kat hızlı büyür.\n" +
        "• Hava panosu yarını gösterir: yağmur hızlandırır, kuraklık yavaşlatır.\n" +
        "• Hırsız gelirse üstüne tıkla: yakalarsın, çaldıklarını geri bırakır.\n\n" +
        "<b>Satış</b>\n" +
        "• Pazarı açmak için tezgâha tıkla. Köylünün istediği ürün sende varsa köylüye tıkla. Hızlı servise bahşiş!\n" +
        "• Level 3: yeni arazi. Level 5 tren, Level 8 helikopter: toplu siparişi teslim et.\n\n" +
        "<b>Köy (V)</b>\n" +
        "• Tohumcu'dan tohum ve gübre al, Koleksiyoncu'ya kart sat.\n" +
        "• Level 10 ilan panosu (Hasan Amca'nın görevleri), Level 15 un değirmeni, Level 17 fırın,\n" +
        "  Level 30 sahil (Fatma Teyze ile balık tut).\n\n" +
        "<b>Koleksiyon (C)</b>\n" +
        "• Bazı günler çiftliğe yapboz parçaları saklanır: bul ve tıkla. Kart dolunca albüme girer.\n" +
        "  İtibarın düşükse parça alınamaz. Level atlayınca gelen sandığa da tıkla: ödül.\n\n" +
        "<b>Kontroller:</b> WASD / sağ tıkla sürükle: kamera, tekerlek: zoom, sağ tık: aracı bırak,\n" +
        "B: depo, C: albüm, V: köy, H: kısayollar, Esc: menü.";
}
