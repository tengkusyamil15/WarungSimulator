using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(FirstPersonController))]
public class GameplayPauseMenu : MonoBehaviour
{
    private const string MenuSceneName = "MainMenu";

    private FirstPersonController player;
    private GameObject pausePanel;
    private bool paused;

    private void Awake()
    {
        player = GetComponent<FirstPersonController>();

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (canvas.name != "Canvas_Pause") continue;
            Transform panel = canvas.transform.Find("Panel_Pause");
            if (panel == null) break;

            pausePanel = panel.gameObject;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            Image background = pausePanel.GetComponent<Image>();
            if (background != null)
                background.color = new Color(0f, 0f, 0f, 0.72f);
            BuildButtons(panel);
            pausePanel.SetActive(false);
            return;
        }

        Debug.LogError("[PAUSE] Canvas_Pause/Panel_Pause tidak ditemukan di scene.", this);
        enabled = false;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (paused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        if (paused || pausePanel == null) return;
        paused = true;
        pausePanel.SetActive(true);
        player.SetControlEnabled(false);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        player.SetControlEnabled(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MenuSceneName))
        {
            Debug.LogError("[PAUSE] MainMenu belum ada di Build Profiles > Scene List.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(MenuSceneName);
    }

    private void OnDisable()
    {
        if (paused) Time.timeScale = 1f;
    }

    private void BuildButtons(Transform panel)
    {
        CreateText(panel, "PauseTitle", "Jeda", 46f, 160f);
        CreateButton(panel, "ResumeButton", "Lanjutkan", 55f, Resume);
        CreateButton(panel, "RestartButton", "Mulai Ulang", -35f, RestartGame);
        CreateButton(panel, "MainMenuButton", "Menu Utama", -125f, ReturnToMainMenu);
    }

    private static void CreateButton(Transform parent, string name, string label,
        float y, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(Button));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(340f, 70f);
        rect.anchoredPosition = new Vector2(0f, y);

        go.GetComponent<Image>().color = new Color(0.16f, 0.12f, 0.1f, 0.95f);
        go.GetComponent<Button>().onClick.AddListener(action);
        CreateText(rect, "Label", label, 30f, 0f);
    }

    private static void CreateText(Transform parent, string name, string value,
        float fontSize, float y)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(360f, 72f);
        rect.anchoredPosition = new Vector2(0f, y);

        var text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }
}
