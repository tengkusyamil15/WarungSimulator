using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Main Menu Panels")]
    [SerializeField] private GameObject panelMainMenu;
    [SerializeField] private GameObject panelBukaWarung;
    [SerializeField] private GameObject panelLanjutkan;
    [SerializeField] private GameObject panelStartOptions;
    [SerializeField] private GameObject panelTutorial;
    [SerializeField] private GameObject panelSettings;
    [SerializeField] private GameObject panelExitConfirm;
    [SerializeField] private GameObject panelLoading;

    [Header("Popup Buka Warung")]
    [SerializeField] private TMP_InputField inputNamaWarung;
    [SerializeField] private TMP_Text txtBukaWarungError;
    [SerializeField] private Button btnKonfirmasiBukaWarung;
    [SerializeField] private Button btnKembaliBukaWarung;
    [SerializeField] private GameObject panelOverwriteConfirm;
    [SerializeField] private Button btnOverwriteYes;
    [SerializeField] private Button btnOverwriteNo;

    [Header("Popup Lanjutkan")]
    [SerializeField] private TMP_Text txtLanjutkanInfo;
    [SerializeField] private Button btnKonfirmasiLanjutkan;
    [SerializeField] private Button btnKembaliLanjutkan;

    [Header("Popup Pengaturan")]
    [SerializeField] private Slider sliderMusicVolume;
    [SerializeField] private Slider sliderSFXVolume;

    [Header("Popup Keluar")]
    [SerializeField] private Button btnExitYes;
    [SerializeField] private Button btnExitNo;

    [Header("Loading Screen")]
    [SerializeField] private Slider loadingProgressBar;
    [SerializeField] private TMP_Text txtLoadingStatus;

    [Header("Menu Buttons")]
    [SerializeField] private Button btnLanjutkan;

    [Header("Game Scene")]
    [SerializeField] private string gameSceneName = "MainScene";

    private static readonly CultureInfo Indo = new CultureInfo("id-ID");

    private Button tutorialNext;
    private Button tutorialPrevious;
    private TMP_Text tutorialTitle;
    private TMP_Text tutorialDescription;
    private int tutorialPage;

    private Coroutine loadingRoutine;

    private static readonly string[] TutorialTitles =
    {
        "Bergerak di Warung", "Mengambil Barang", "Melayani Pelanggan"
    };

    private static readonly string[] TutorialDescriptions =
    {
        "WASD untuk bergerak, mouse untuk melihat, Shift untuk berlari, Ctrl untuk jongkok, dan Spasi untuk melompat.",
        "Arahkan crosshair ke produk lalu tekan E. Buka pintu kulkas atau showcase dengan klik kiri sebelum mengambil isinya. Tekan R untuk mengembalikan barang yang belum terjual.",
        "Periksa semua barang pada bubble pesanan. Ambil jenis dan jumlah yang persis sama, lalu arahkan crosshair ke pelanggan dan tekan F. Tekan B untuk membuka produk terkunci jika uang cukup."
    };

    private void OnEnable()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start()
    {
        AudioListener.volume = 1f;

        SetupBukaWarungPopup();
        SetupLanjutkanPopup();
        SetupExitConfirmPopup();
        SetupTutorial();
        SetupVolume();
        AttachButtonAudioToAllMenuButtons();
        ShowMainMenu();
    }

    private void Update()
    {
        if (loadingRoutine != null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        if (panelOverwriteConfirm != null && panelOverwriteConfirm.activeSelf)
            CancelOverwriteConfirm();
        else if (panelExitConfirm != null && panelExitConfirm.activeSelf)
            ShowMainMenu();
        else if (panelLanjutkan != null && panelLanjutkan.activeSelf)
            ShowMainMenu();
        else if (panelBukaWarung != null && panelBukaWarung.activeSelf)
            ShowMainMenu();
        else if (panelSettings != null && panelSettings.activeSelf)
            BackFromSettings();
        else if (panelTutorial != null && panelTutorial.activeSelf)
            BackFromTutorial();
        else if (panelStartOptions != null && panelStartOptions.activeSelf)
            ShowMainMenu();
    }

    private void AttachButtonAudioToAllMenuButtons()
    {
        Canvas rootCanvas = panelMainMenu != null
            ? panelMainMenu.GetComponentInParent<Canvas>()
            : FindFirstObjectByType<Canvas>();

        if (rootCanvas == null) return;

        foreach (Button btn in rootCanvas.GetComponentsInChildren<Button>(true))
        {
            if (btn.GetComponent<MenuButtonSFX>() == null)
                btn.gameObject.AddComponent<MenuButtonSFX>();
        }
    }

    private void SetupTutorial()
    {
        if (panelTutorial == null) return;
        Transform root = panelTutorial.transform;
        tutorialNext = root.Find("BTN_Next")?.GetComponent<Button>();
        tutorialPrevious = root.Find("BTN_Previous")?.GetComponent<Button>();
        tutorialTitle = root.Find("TXT_TutorialTitle")?.GetComponent<TMP_Text>();
        tutorialDescription = root.Find("TXT_Description")?.GetComponent<TMP_Text>();

        if (tutorialNext != null) tutorialNext.onClick.AddListener(NextTutorialPage);
        if (tutorialPrevious != null) tutorialPrevious.onClick.AddListener(PreviousTutorialPage);
        RefreshTutorialPage();
    }

    private void SetupVolume()
    {
        if (panelSettings == null) return;

        // Pastikan label TMP_Text di dalam panel Pengaturan tidak memblokir drag slider.
        foreach (TMP_Text label in panelSettings.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.GetComponentInParent<Button>() == null)
                label.raycastTarget = false;
        }

        Slider[] sliders = panelSettings.GetComponentsInChildren<Slider>(true);
        if (sliderMusicVolume == null)
            sliderMusicVolume = FindSliderByName(sliders, "Slider_Music") ?? (sliders.Length > 0 ? sliders[0] : null);
        if (sliderSFXVolume == null)
            sliderSFXVolume = FindSliderByName(sliders, "Slider_SFX") ?? (sliders.Length > 1 ? sliders[1] : null);

        float initialMusic = AudioManager.Instance != null
            ? AudioManager.Instance.MusicVolume
            : PlayerPrefs.GetFloat(AudioManager.KeyMusicVolume, 0.3f);

        float initialSFX = AudioManager.Instance != null
            ? AudioManager.Instance.SFXVolume
            : PlayerPrefs.GetFloat(AudioManager.KeySFXVolume, 0.7f);

        if (sliderMusicVolume != null)
        {
            EnsureSliderInteractive(sliderMusicVolume);
            sliderMusicVolume.SetValueWithoutNotify(initialMusic);
            sliderMusicVolume.onValueChanged.AddListener(SetMusicVolume);
        }

        if (sliderSFXVolume != null)
        {
            EnsureSliderInteractive(sliderSFXVolume);
            sliderSFXVolume.SetValueWithoutNotify(initialSFX);
            sliderSFXVolume.onValueChanged.AddListener(SetSFXVolume);
        }
    }

    private static Slider FindSliderByName(Slider[] sliders, string targetName)
    {
        foreach (Slider s in sliders)
        {
            if (s != null && s.name == targetName)
                return s;
        }
        return null;
    }

    private static void EnsureSliderInteractive(Slider slider)
    {
        slider.interactable = true;
        if (slider.handleRect != null)
        {
            Graphic handleGraphic = slider.handleRect.GetComponent<Graphic>();
            if (handleGraphic != null)
                handleGraphic.raycastTarget = true;
        }
    }

    private void SetMusicVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(AudioManager.KeyMusicVolume, clamped);
        PlayerPrefs.Save();

        if (AudioManager.Instance != null)
            AudioManager.Instance.SetMusicVolume(clamped);
    }

    private void SetSFXVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(AudioManager.KeySFXVolume, clamped);
        PlayerPrefs.Save();

        if (AudioManager.Instance != null)
            AudioManager.Instance.SetSFXVolume(clamped);
    }

    private void NextTutorialPage()
    {
        tutorialPage = Mathf.Min(tutorialPage + 1, TutorialTitles.Length - 1);
        RefreshTutorialPage();
    }

    private void PreviousTutorialPage()
    {
        tutorialPage = Mathf.Max(tutorialPage - 1, 0);
        RefreshTutorialPage();
    }

    private void RefreshTutorialPage()
    {
        if (tutorialTitle != null) tutorialTitle.text = TutorialTitles[tutorialPage];
        if (tutorialDescription != null) tutorialDescription.text = TutorialDescriptions[tutorialPage];
        if (tutorialPrevious != null) tutorialPrevious.interactable = tutorialPage > 0;
        if (tutorialNext != null) tutorialNext.interactable = tutorialPage < TutorialTitles.Length - 1;
    }

    private void SetupBukaWarungPopup()
    {
        if (btnKonfirmasiBukaWarung != null)
            btnKonfirmasiBukaWarung.onClick.AddListener(OnConfirmBukaWarungClicked);

        if (btnKembaliBukaWarung != null)
            btnKembaliBukaWarung.onClick.AddListener(ShowMainMenu);

        if (btnOverwriteYes != null)
            btnOverwriteYes.onClick.AddListener(ConfirmOverwriteAndStart);

        if (btnOverwriteNo != null)
            btnOverwriteNo.onClick.AddListener(CancelOverwriteConfirm);

        if (inputNamaWarung != null)
            inputNamaWarung.onValueChanged.AddListener(OnWarungNameChanged);

        if (panelOverwriteConfirm != null)
            panelOverwriteConfirm.SetActive(false);

        ClearBukaWarungError();
    }

    private void SetupLanjutkanPopup()
    {
        if (btnLanjutkan != null)
        {
            btnLanjutkan.interactable = true;
            btnLanjutkan.onClick.RemoveListener(OpenLanjutkanPopup);
            btnLanjutkan.onClick.AddListener(OpenLanjutkanPopup);
        }

        if (btnKonfirmasiLanjutkan != null)
            btnKonfirmasiLanjutkan.onClick.AddListener(OnConfirmLanjutkanClicked);

        if (btnKembaliLanjutkan != null)
            btnKembaliLanjutkan.onClick.AddListener(ShowMainMenu);
    }

    private void SetupExitConfirmPopup()
    {
        if (btnExitYes != null)
            btnExitYes.onClick.AddListener(ExecuteQuitGame);

        if (btnExitNo != null)
            btnExitNo.onClick.AddListener(ShowMainMenu);
    }

    private void OnWarungNameChanged(string _)
    {
        ClearBukaWarungError();
    }

    private void ClearBukaWarungError()
    {
        if (txtBukaWarungError == null) return;
        txtBukaWarungError.text = string.Empty;
        txtBukaWarungError.gameObject.SetActive(false);
    }

    private void ShowBukaWarungError(string message)
    {
        if (txtBukaWarungError == null) return;
        txtBukaWarungError.text = message;
        txtBukaWarungError.gameObject.SetActive(true);
    }

    private void OnConfirmBukaWarungClicked()
    {
        string rawName = inputNamaWarung != null ? inputNamaWarung.text : string.Empty;
        string trimmedName = rawName != null ? rawName.Trim() : string.Empty;

        if (string.IsNullOrEmpty(trimmedName))
        {
            ShowBukaWarungError("Nama warung tidak boleh kosong!");
            if (inputNamaWarung != null)
                inputNamaWarung.ActivateInputField();
            return;
        }

        if (WarungSaveData.HasSaveData() && panelOverwriteConfirm != null)
        {
            panelOverwriteConfirm.SetActive(true);
            return;
        }

        ProceedWithNewWarung(trimmedName);
    }

    private void ConfirmOverwriteAndStart()
    {
        string trimmedName = inputNamaWarung != null && inputNamaWarung.text != null
            ? inputNamaWarung.text.Trim()
            : string.Empty;

        if (string.IsNullOrEmpty(trimmedName))
        {
            CancelOverwriteConfirm();
            ShowBukaWarungError("Nama warung tidak boleh kosong!");
            return;
        }

        if (panelOverwriteConfirm != null)
            panelOverwriteConfirm.SetActive(false);

        ProceedWithNewWarung(trimmedName);
    }

    private void CancelOverwriteConfirm()
    {
        if (panelOverwriteConfirm != null)
            panelOverwriteConfirm.SetActive(false);
    }

    private void ProceedWithNewWarung(string warungName)
    {
        WarungSaveData.StartNewGame(warungName);
        Debug.Log("[MAIN MENU] Memulai warung baru: " + warungName);
        StartGame();
    }

    private void OnConfirmLanjutkanClicked()
    {
        if (!WarungSaveData.HasSaveData())
        {
            RefreshLanjutkanPopup();
            return;
        }

        StartGame();
    }

    private void RefreshLanjutkanPopup()
    {
        bool hasSave = WarungSaveData.HasSaveData();

        if (txtLanjutkanInfo != null)
        {
            if (hasSave)
            {
                string nama = WarungSaveData.GetWarungName();
                int uang = WarungSaveData.GetSavedMoney();
                txtLanjutkanInfo.text =
                    $"Warung: <b>{nama}</b>\nKas Tersimpan: Rp {uang.ToString("N0", Indo)}";
            }
            else
            {
                txtLanjutkanInfo.text =
                    "Belum ada permainan tersimpan.\nPilih <b>Buka Warung</b> untuk memulai permainan baru.";
            }
        }

        if (btnKonfirmasiLanjutkan != null)
            btnKonfirmasiLanjutkan.interactable = hasSave;
    }

    private void SwitchPanel(GameObject activePanel, bool keepMainMenuVisible = true)
    {
        bool showMainMenu = activePanel == panelMainMenu ||
            (keepMainMenuVisible && activePanel != panelLoading);

        if (panelMainMenu != null)
            panelMainMenu.SetActive(showMainMenu);

        if (panelBukaWarung != null)
            panelBukaWarung.SetActive(panelBukaWarung == activePanel);

        if (panelOverwriteConfirm != null)
            panelOverwriteConfirm.SetActive(false);

        if (panelLanjutkan != null)
            panelLanjutkan.SetActive(panelLanjutkan == activePanel);

        if (panelStartOptions != null)
            panelStartOptions.SetActive(panelStartOptions == activePanel);

        if (panelTutorial != null)
            panelTutorial.SetActive(panelTutorial == activePanel);

        if (panelSettings != null)
            panelSettings.SetActive(panelSettings == activePanel);

        if (panelExitConfirm != null)
            panelExitConfirm.SetActive(panelExitConfirm == activePanel);

        if (panelLoading != null)
            panelLoading.SetActive(panelLoading == activePanel);
    }

    // MENU UTAMA
    public void ShowMainMenu()
    {
        SwitchPanel(panelMainMenu);
    }

    // BUKA WARUNG
    public void ShowStartOptions()
    {
        if (panelBukaWarung != null)
        {
            SwitchPanel(panelBukaWarung, true);
            ClearBukaWarungError();
            if (inputNamaWarung != null)
            {
                inputNamaWarung.text = string.Empty;
                inputNamaWarung.ActivateInputField();
            }
            return;
        }

        SwitchPanel(panelStartOptions, true);
    }

    // LANJUTKAN
    public void OpenLanjutkanPopup()
    {
        if (panelLanjutkan != null)
        {
            RefreshLanjutkanPopup();
            SwitchPanel(panelLanjutkan, true);
            return;
        }

        if (WarungSaveData.HasSaveData())
            StartGame();
    }

    // TUTORIAL
    public void ShowTutorial()
    {
        tutorialPage = 0;
        RefreshTutorialPage();
        SwitchPanel(panelTutorial, true);
    }

    public void BackFromTutorial()
    {
        ShowStartOptions();
    }

    // PENGATURAN
    public void ShowSettings()
    {
        SwitchPanel(panelSettings, true);
    }

    public void BackFromSettings()
    {
        ShowMainMenu();
    }

    // LANGSUNG BERMAIN
    public void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError(
                "Scene tidak ditemukan: " + gameSceneName +
                ". Periksa Build Profiles > Scene List."
            );
            return;
        }

        Time.timeScale = 1f;
        if (panelLoading != null)
        {
            if (loadingRoutine == null)
                loadingRoutine = StartCoroutine(LoadSceneAsyncRoutine(gameSceneName));
            return;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    private IEnumerator LoadSceneAsyncRoutine(string targetScene)
    {
        SwitchPanel(panelLoading, false);
        if (loadingProgressBar != null) loadingProgressBar.value = 0f;
        if (txtLoadingStatus != null) txtLoadingStatus.text = "Membuka Warung... 0%";

        AsyncOperation op = SceneManager.LoadSceneAsync(targetScene);
        if (op == null)
        {
            loadingRoutine = null;
            yield break;
        }

        op.allowSceneActivation = false;
        while (!op.isDone)
        {
            float progress = Mathf.Clamp01(op.progress / 0.9f);
            if (loadingProgressBar != null) loadingProgressBar.value = progress;
            if (txtLoadingStatus != null)
                txtLoadingStatus.text = $"Membuka Warung... {Mathf.RoundToInt(progress * 100f)}%";

            if (op.progress >= 0.9f)
            {
                if (loadingProgressBar != null) loadingProgressBar.value = 1f;
                if (txtLoadingStatus != null) txtLoadingStatus.text = "Siap!";
                yield return new WaitForSecondsRealtime(0.25f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }

        loadingRoutine = null;
    }

    // KELUAR (dipanggil oleh BTN_Keluar: buka konfirmasi jika tersedia)
    public void QuitGame()
    {
        if (panelExitConfirm != null)
        {
            SwitchPanel(panelExitConfirm, true);
            return;
        }

        ExecuteQuitGame();
    }

    public void ExecuteQuitGame()
    {
        Debug.Log("Keluar dari Warung Simulator");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (btnKonfirmasiBukaWarung != null) btnKonfirmasiBukaWarung.onClick.RemoveListener(OnConfirmBukaWarungClicked);
        if (btnKembaliBukaWarung != null) btnKembaliBukaWarung.onClick.RemoveListener(ShowMainMenu);
        if (btnOverwriteYes != null) btnOverwriteYes.onClick.RemoveListener(ConfirmOverwriteAndStart);
        if (btnOverwriteNo != null) btnOverwriteNo.onClick.RemoveListener(CancelOverwriteConfirm);
        if (inputNamaWarung != null) inputNamaWarung.onValueChanged.RemoveListener(OnWarungNameChanged);

        if (btnLanjutkan != null) btnLanjutkan.onClick.RemoveListener(OpenLanjutkanPopup);
        if (btnKonfirmasiLanjutkan != null) btnKonfirmasiLanjutkan.onClick.RemoveListener(OnConfirmLanjutkanClicked);
        if (btnKembaliLanjutkan != null) btnKembaliLanjutkan.onClick.RemoveListener(ShowMainMenu);

        if (btnExitYes != null) btnExitYes.onClick.RemoveListener(ExecuteQuitGame);
        if (btnExitNo != null) btnExitNo.onClick.RemoveListener(ShowMainMenu);

        if (sliderMusicVolume != null) sliderMusicVolume.onValueChanged.RemoveListener(SetMusicVolume);
        if (sliderSFXVolume != null) sliderSFXVolume.onValueChanged.RemoveListener(SetSFXVolume);

        if (tutorialNext != null) tutorialNext.onClick.RemoveListener(NextTutorialPage);
        if (tutorialPrevious != null) tutorialPrevious.onClick.RemoveListener(PreviousTutorialPage);
    }
}
