using System.Collections;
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
    private GameObject mainView;
    private GameObject settingsView;
    private GameObject howToView;
    private Button resumeButton;
    private Button continueButton;
    private TextMeshProUGUI musicText;
    private TextMeshProUGUI sfxText;
    private TextMeshProUGUI resolutionText;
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
    }

    // ---------- Oyunu başlatma ----------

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

    private void NextResolution()
    {
        GameSettings.NextResolution();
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
        resolutionText.text = $"Çözünürlük: {GameSettings.ResolutionLabel()}";
        fullscreenText.text = $"Tam ekran: {(s.fullscreen ? "Açık" : "Kapalı")}";
    }

    // ---------- Arayüzü oluşturma ----------

    private void Build()
    {
        // Ekranı karartan arka plan (arkadaki oyuna tıklanmasını da engeller)
        Image dim = UIFactory.CreatePanel("Menu", UIRoot.Instance.MenuLayer, new Color(0f, 0f, 0f, 0.6f));
        UIFactory.Stretch(dim.rectTransform);
        root = dim.gameObject;

        Image box = UIFactory.CreatePanel("Box", root.transform, UIFactory.PanelColor);
        UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 660f));

        TextMeshProUGUI title = UIFactory.CreateText("Title", box.transform, "<b>Harvest Grid</b>", 56f);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(520f, 80f));

        mainView = CreateView(box.transform);
        resumeButton = AddButton(mainView, "Devam", Close);
        AddButton(mainView, "Yeni Oyun", OnNewGame);
        continueButton = AddButton(mainView, "Kaldığın Yerden Devam Et", OnContinue);
        AddButton(mainView, "Ayarlar", () => ShowView(settingsView));
        AddButton(mainView, "Nasıl Oynanır", () => ShowView(howToView));
        AddButton(mainView, "Çıkış", OnQuit);

        settingsView = CreateView(box.transform);
        musicText = AddValueRow(settingsView, () => ChangeMusic(-0.1f), () => ChangeMusic(0.1f));
        sfxText = AddValueRow(settingsView, () => ChangeSfx(-0.1f), () => ChangeSfx(0.1f));
        resolutionText = UIFactory.GetLabelText(AddButton(settingsView, "", NextResolution));
        fullscreenText = UIFactory.GetLabelText(AddButton(settingsView, "", ToggleFullscreen));
        AddButton(settingsView, "Geri", () => ShowView(mainView));

        howToView = CreateView(box.transform);
        TextMeshProUGUI help = UIFactory.CreateText("Help", howToView.transform, HowToText, 21f, TextAlignmentOptions.TopLeft);
        help.rectTransform.sizeDelta = new Vector2(0f, 390f);
        AddButton(howToView, "Geri", () => ShowView(mainView));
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
        "<b>Amaç:</b> Çiftliğini büyüt, XP kazanıp level atla.\n\n" +
        "• Boş parsele tıkla: toprak sürülür.\n" +
        "• 1–5 ile tohum seç, sürülmüş parsele tıkla: ekilir.\n" +
        "• Sarı parsele tıkla: hasat. Ürün Silo/Ambar'a girer.\n" +
        "• Kümes buğday, ahır mısır ister. Binaya tıkla.\n" +
        "• Müşterinin istediği ürüne sahipsen ona tıkla: satış.\n" +
        "• Ürünler bayatlar; bozukları komposta at, gübre al.\n" +
        "• 6 ile gübre seç: büyüyen ekin 2 kat hızlanır.\n" +
        "• Hava panosu yarını gösterir: yağmur hızlandırır, kuraklık yavaşlatır.\n\n" +
        "<b>Kontroller:</b> WASD / ekran kenarı: kamera, tekerlek: zoom,\n" +
        "sağ tık: aracı bırak, B: depo, Esc: menü.";
}
