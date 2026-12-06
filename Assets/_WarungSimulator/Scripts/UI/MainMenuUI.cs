
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [Header("Main Menu Panels")]
    [SerializeField] private GameObject panelMainMenu;
    [SerializeField] private GameObject panelBukaWarung;
    [SerializeField] private GameObject panelStartOptions;
    [SerializeField] private GameObject panelTutorial;
    [SerializeField] private GameObject panelSettings;
    [SerializeField] private GameObject panelLoading;

    [Header("Popup Buka Warung")]
    [SerializeField] private TMP_InputField inputNamaWarung;
    [SerializeField] private TMP_Text txtBukaWarungError;
    [SerializeField] private Button btnKonfirmasiBukaWarung;
    [SerializeField] private Button btnKembaliBukaWarung;
    [SerializeField] private GameObject panelOverwriteConfirm;
    [SerializeField] private Button btnOverwriteYes;
    [SerializeField] private Button btnOverwriteNo;

    [Header("Loading Screen")]
    [SerializeField] private Slider loadingProgressBar;
    [SerializeField] private TMP_Text txtLoadingStatus;

    [Header("Menu Buttons")]
    [SerializeField] private Button btnLanjutkan;

    [Header("Game Scene")]
    [SerializeField] private string gameSceneName = "MainScene";

    private Button tutorialNext;
    private Button tutorialPrevious;
    private TMP_Text tutorialTitle;
    private TMP_Text tutorialDescription;
    private Slider masterVolume;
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
        SetupBukaWarungPopup();
        SetupTutorial();
        SetupVolume();
        ShowMainMenu();

        // Dinonaktifkan sementara sampai sistem Save tersedia
        if (btnLanjutkan != null)
            btnLanjutkan.interactable = false;
    }

    private void Update()
    {
        if (loadingRoutine != null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        if (panelOverwriteConfirm != null && panelOverwriteConfirm.activeSelf)
            CancelOverwriteConfirm();
        else if (panelBukaWarung != null && panelBukaWarung.activeSelf)
            ShowMainMenu();
        else if (panelSettings != null && panelSettings.activeSelf)
            BackFromSettings();
        else if (panelTutorial != null && panelTutorial.activeSelf)
            BackFromTutorial();
        else if (panelStartOptions != null && panelStartOptions.activeSelf)
            ShowMainMenu();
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
        masterVolume = panelSettings.GetComponentInChildren<Slider>(true);
        if (masterVolume == null) return;
        masterVolume.SetValueWithoutNotify(AudioListener.volume);
        masterVolume.onValueChanged.AddListener(SetMasterVolume);
    }

    private void SetMasterVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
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

    private void SwitchPanel(GameObject activePanel)
    {
        if (panelMainMenu != null)
            panelMainMenu.SetActive(panelMainMenu == activePanel);

        if (panelBukaWarung != null)
            panelBukaWarung.SetActive(panelBukaWarung == activePanel);

        if (panelOverwriteConfirm != null)
            panelOverwriteConfirm.SetActive(false);

        if (panelStartOptions != null)
            panelStartOptions.SetActive(panelStartOptions == activePanel);

        if (panelTutorial != null)
            panelTutorial.SetActive(panelTutorial == activePanel);

        if (panelSettings != null)
            panelSettings.SetActive(panelSettings == activePanel);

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
            SwitchPanel(panelBukaWarung);
            ClearBukaWarungError();
            if (inputNamaWarung != null)
            {
                inputNamaWarung.text = string.Empty;
                inputNamaWarung.ActivateInputField();
            }
            return;
        }

        SwitchPanel(panelStartOptions);
    }

    // TUTORIAL
    public void ShowTutorial()
    {
        tutorialPage = 0;
        RefreshTutorialPage();
        SwitchPanel(panelTutorial);
    }

    public void BackFromTutorial()
    {
        ShowStartOptions();
    }

    // PENGATURAN
    public void ShowSettings()
    {
        SwitchPanel(panelSettings);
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
        SwitchPanel(panelLoading);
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

    // KELUAR
    public void QuitGame()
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
        if (tutorialNext != null) tutorialNext.onClick.RemoveListener(NextTutorialPage);
        if (tutorialPrevious != null) tutorialPrevious.onClick.RemoveListener(PreviousTutorialPage);
        if (masterVolume != null) masterVolume.onValueChanged.RemoveListener(SetMasterVolume);
    }
}
