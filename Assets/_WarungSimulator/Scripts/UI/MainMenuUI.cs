
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [Header("Main Menu Panels")]
    [SerializeField] private GameObject panelMainMenu;
    [SerializeField] private GameObject panelStartOptions;
    [SerializeField] private GameObject panelTutorial;
    [SerializeField] private GameObject panelSettings;

    [Header("Menu Buttons")]
    [SerializeField] private Button btnLanjutkan;

    [Header("Game Scene")]
    [SerializeField] private string gameSceneName = "MainScene";

    private void Start()
    {
        ShowMainMenu();

        // Dinonaktifkan sementara sampai sistem Save tersedia
        if (btnLanjutkan != null)
            btnLanjutkan.interactable = false;
    }

    private void SwitchPanel(GameObject activePanel)
    {
        if (panelMainMenu != null)
            panelMainMenu.SetActive(panelMainMenu == activePanel);

        if (panelStartOptions != null)
            panelStartOptions.SetActive(panelStartOptions == activePanel);

        if (panelTutorial != null)
            panelTutorial.SetActive(panelTutorial == activePanel);

        if (panelSettings != null)
            panelSettings.SetActive(panelSettings == activePanel);
    }

    // MENU UTAMA
    public void ShowMainMenu()
    {
        SwitchPanel(panelMainMenu);
    }

    // BUKA WARUNG
    public void ShowStartOptions()
    {
        SwitchPanel(panelStartOptions);
    }

    // TUTORIAL
    public void ShowTutorial()
    {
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

        SceneManager.LoadScene(gameSceneName);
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
}
