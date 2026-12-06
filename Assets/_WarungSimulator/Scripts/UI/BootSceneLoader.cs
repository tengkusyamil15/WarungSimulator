using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengelola tampilan loading awal di BootScene sebelum masuk ke MainMenu secara asynchronous.
/// </summary>
public class BootSceneLoader : MonoBehaviour
{
    [Header("Target Scene")]
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField, Min(0.5f)] private float minimumDisplaySeconds = 2f;

    [Header("UI References")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text tipsText;

    private static readonly string[] Tips =
    {
        "Tips: Tekan E untuk mengambil barang dari rak dan F untuk melayani pelanggan.",
        "Tips: Buka pintu kulkas atau showcase dengan Klik Kiri sebelum mengambil isinya.",
        "Tips: Tekan R untuk mengembalikan barang di inventory ke rak.",
        "Tips: Tekan B di depan produk terkunci untuk membuka dagangan baru saat uang cukup.",
        "Tips: Gunakan tombol Atas/Bawah dan Enter untuk navigasi menu lewat keyboard."
    };

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (tipsText != null && Tips.Length > 0)
            tipsText.text = Tips[Random.Range(0, Tips.Length)];

        if (progressBar != null)
            progressBar.value = 0f;

        if (statusText != null)
            statusText.text = "Menyiapkan Warung... 0%";

        StartCoroutine(LoadMainMenuRoutine());
    }

    private IEnumerator LoadMainMenuRoutine()
    {
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError("[BOOT] Scene tidak ditemukan di Build Settings: " + nextSceneName, this);
            if (statusText != null)
                statusText.text = "Scene MainMenu belum ada di Build Profiles!";
            yield break;
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(nextSceneName);
        if (op == null) yield break;

        op.allowSceneActivation = false;
        float elapsed = 0f;

        while (!op.isDone)
        {
            elapsed += Time.unscaledDeltaTime;
            float sceneProgress = Mathf.Clamp01(op.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsed / minimumDisplaySeconds);
            float displayProgress = Mathf.Min(sceneProgress, timeProgress);

            if (progressBar != null)
                progressBar.value = displayProgress;

            if (statusText != null)
                statusText.text = $"Menyiapkan Warung... {Mathf.RoundToInt(displayProgress * 100f)}%";

            if (op.progress >= 0.9f && elapsed >= minimumDisplaySeconds)
            {
                if (progressBar != null) progressBar.value = 1f;
                if (statusText != null) statusText.text = "Warung Siap!";
                yield return new WaitForSecondsRealtime(0.15f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}
