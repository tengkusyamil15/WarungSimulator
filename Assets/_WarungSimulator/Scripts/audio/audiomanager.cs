
using UnityEngine;

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Background Audio")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip streetAmbience;

    [Header("Environment SFX")]
    [SerializeField] private AudioClip kulkasOpen;
    [SerializeField] private AudioClip kulkasClose;
    [SerializeField] private AudioClip showcaseOpen;
    [SerializeField] private AudioClip showcaseClose;

    [Header("Inventory SFX")]
    [SerializeField] private AudioClip itemPickup;
    [SerializeField] private AudioClip inventoryFull;
    [SerializeField] private AudioClip returnItem;

    [Header("Customer SFX")]
    [SerializeField] private AudioClip customerArrival;
    [SerializeField] private AudioClip transactionSuccess;
    [SerializeField] private AudioClip transactionFailed;

    [Header("UI SFX")]
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip buttonHover;

    [Header("Volume Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.3f;

    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.7f;

    [Range(0f, 1f)]
    [SerializeField] private float ambienceVolume = 0.2f;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugLog = true;

    public const string KeyMusicVolume = "WarungSimulator_MusicVolume";
    public const string KeySFXVolume = "WarungSimulator_SFXVolume";

    public float MusicVolume => musicVolume;
    public float SFXVolume => sfxVolume;

    // AudioSource dibuat otomatis.
    private AudioSource music;
    private AudioSource effects;
    private AudioSource ambience;

    // ==================================
    // INITIALIZATION
    // ==================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "[AUDIO] Terdapat AudioManager ganda.",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;

        if (PlayerPrefs.HasKey(KeyMusicVolume))
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVolume, musicVolume));

        if (PlayerPrefs.HasKey(KeySFXVolume))
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySFXVolume, sfxVolume));

        PreloadSFX();

        effects = CreateSource(false, sfxVolume);

        if (backgroundMusic != null)
            music = CreateSource(true, musicVolume);

        if (streetAmbience != null)
            ambience = CreateSource(true, ambienceVolume);

        Log("[AUDIO] AudioManager berhasil diinisialisasi.");
        Log("[AUDIO] SFX AudioSource berhasil dibuat.");
    }

private void PreloadSFX()
{
    AudioClip[] clips =
    {
        kulkasOpen,
        kulkasClose,
        showcaseOpen,
        showcaseClose,
        itemPickup,
        inventoryFull,
        returnItem,
        customerArrival,
        transactionSuccess,
        transactionFailed,
        buttonClick,
        buttonHover
    };

    foreach (AudioClip clip in clips)
    {
        if (clip == null)
            continue;

        if (clip.loadState == AudioDataLoadState.Unloaded)
        {
            clip.LoadAudioData();
        }
    }
}
    private void Start()
    {
        CheckAudioListener();

        PlayMusic();
        PlayAmbience();
    }

    private AudioSource CreateSource(bool loop, float volume)
    {
        AudioSource source =
            gameObject.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = loop;
        source.volume = Mathf.Clamp01(volume);
        source.spatialBlend = 0f;
        source.pitch = 1f;
        source.mute = false;
        source.priority = 128;

        return source;
    }

    // ==================================
    // AUDIO LISTENER CHECK
    // ==================================

    private void CheckAudioListener()
    {
     AudioListener[] listeners =
     FindObjectsByType<AudioListener>();
        int activeListeners = 0;

        foreach (AudioListener listener in listeners)
        {
            if (listener.isActiveAndEnabled)
                activeListeners++;
        }

        if (activeListeners == 0)
        {
            Debug.LogError(
                "[AUDIO] Tidak ada Audio Listener yang aktif.",
                this
            );
        }
        else if (activeListeners > 1)
        {
            Debug.LogWarning(
                "[AUDIO] Terdapat lebih dari satu Audio Listener.",
                this
            );
        }
        else
        {
            Log("[AUDIO] Audio Listener ditemukan.");
        }

        CheckOutput();
    }

    private void CheckOutput()
    {
        if (AudioListener.volume <= 0f)
        {
            Debug.LogWarning(
                "[AUDIO] Master volume AudioListener adalah 0.",
                this
            );
        }

        if (AudioListener.pause)
        {
            Debug.LogWarning(
                "[AUDIO] AudioListener sedang dalam kondisi pause.",
                this
            );
        }
    }

    // ==================================
    // BACKGROUND MUSIC
    // ==================================

    public void PlayMusic()
    {
        if (backgroundMusic == null)
        {
            Log("[AUDIO] Background Music belum diisi.");
            return;
        }

        if (!ValidateClip(backgroundMusic, "Background Music"))
            return;

        if (music == null)
            music = CreateSource(true, musicVolume);

        if (music.isPlaying &&
            music.clip == backgroundMusic)
            return;

        music.clip = backgroundMusic;
        music.loop = true;
        music.volume = musicVolume;
        music.Play();

        Log("[AUDIO] Memutar BGM: " + backgroundMusic.name);
    }

    public void StopMusic()
    {
        if (music != null)
            music.Stop();
    }

    // ==================================
    // AMBIENCE
    // ==================================

    public void PlayAmbience()
    {
        if (streetAmbience == null)
        {
            Log("[AUDIO] Street Ambience belum diisi.");
            return;
        }

        if (!ValidateClip(streetAmbience, "Street Ambience"))
            return;

        if (ambience == null)
            ambience = CreateSource(true, ambienceVolume);

        if (ambience.isPlaying &&
            ambience.clip == streetAmbience)
            return;

        ambience.clip = streetAmbience;
        ambience.loop = true;
        ambience.volume = ambienceVolume;
        ambience.Play();

        Log(
            "[AUDIO] Memutar ambience: " +
            streetAmbience.name
        );
    }

    public void StopAmbience()
    {
        if (ambience != null)
            ambience.Stop();
    }

    // ==================================
    // GENERAL SFX
    // ==================================

    public void PlaySFX(AudioClip clip)
    {
        PlaySFXInternal(clip, "General SFX");
    }

    private void PlaySFXInternal(
        AudioClip clip,
        string soundName)
    {
        if (!isActiveAndEnabled)
            return;

        if (Instance != this)
        {
            Debug.LogWarning(
                "[AUDIO] AudioManager ini bukan instance utama.",
                this
            );
            return;
        }

        if (!ValidateClip(clip, soundName))
            return;

        // Buat ulang jika AudioSource tidak tersedia.
        if (effects == null)
        {
            effects = CreateSource(false, sfxVolume);

            Log("[AUDIO] SFX AudioSource dibuat ulang.");
        }

        if (!effects.isActiveAndEnabled)
        {
            Debug.LogWarning(
                "[AUDIO] SFX AudioSource tidak aktif.",
                this
            );
            return;
        }

        effects.volume = sfxVolume;
        effects.mute = false;

        if (effects.volume <= 0f)
        {
            Debug.LogWarning(
                "[AUDIO] SFX Volume adalah 0.",
                this
            );
        }

        CheckOutput();

        effects.PlayOneShot(clip);

        Log(
            "[AUDIO] PlayOneShot: " + soundName +
            " | Clip: " + clip.name +
            " | Volume: " + effects.volume +
            " | Durasi: " + clip.length.ToString("F2") +
            " detik | Load State: " + clip.loadState
        );
    }

    private bool ValidateClip(
        AudioClip clip,
        string soundName)
    {
        if (clip == null)
        {
            Debug.LogWarning(
                "[AUDIO] AudioClip belum diisi: " + soundName,
                this
            );
            return false;
        }

        if (clip.loadState == AudioDataLoadState.Failed)
        {
            Debug.LogError(
                "[AUDIO] Audio gagal dimuat: " + clip.name,
                this
            );
            return false;
        }

        return true;
    }

    // ==================================
    // ENVIRONMENT SFX
    // ==================================

    public void PlayKulkasOpen()
    {
        PlaySFXInternal(kulkasOpen, "Kulkas Open");
    }

    public void PlayKulkasClose()
    {
        PlaySFXInternal(kulkasClose, "Kulkas Close");
    }

    public void PlayShowcaseOpen()
    {
        PlaySFXInternal(showcaseOpen, "Showcase Open");
    }

    public void PlayShowcaseClose()
    {
        PlaySFXInternal(showcaseClose, "Showcase Close");
    }

    // ==================================
    // INVENTORY SFX
    // ==================================

    public void PlayItemPickup()
    {
        PlaySFXInternal(itemPickup, "Item Pickup");
    }

    public void PlayInventoryFull()
    {
        PlaySFXInternal(inventoryFull, "Inventory Full");
    }

    public void PlayReturnItem()
    {
        PlaySFXInternal(returnItem, "Return Item");
    }

    // ==================================
    // CUSTOMER SFX
    // ==================================

    public void PlayCustomerArrival()
    {
        PlaySFXInternal(customerArrival, "Customer Arrival");
    }

    public void PlayTransactionSuccess()
    {
        PlaySFXInternal(
            transactionSuccess,
            "Transaction Success"
        );
    }

    public void PlayTransactionFailed()
    {
        PlaySFXInternal(
            transactionFailed,
            "Transaction Failed"
        );
    }

    // ==================================
    // UI SFX
    // ==================================

    public void PlayButtonClick()
    {
        PlaySFXInternal(buttonClick, "Button Click");
    }

    public void PlayButtonHover()
    {
        PlaySFXInternal(buttonHover, "Button Hover");
    }

    // ==================================
    // VOLUME SETTINGS
    // ==================================

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeyMusicVolume, musicVolume);

        if (music != null)
            music.volume = musicVolume;
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeySFXVolume, sfxVolume);

        if (effects != null)
            effects.volume = sfxVolume;
    }

    public void SetAmbienceVolume(float value)
    {
        ambienceVolume = Mathf.Clamp01(value);

        if (ambience != null)
            ambience.volume = ambienceVolume;
    }

    // ==================================
    // DEBUG LOG
    // ==================================

    private void Log(string message)
    {
        if (showDebugLog)
            Debug.Log(message, this);
    }

    // ==================================
    // AUDIO TESTING
    // ==================================

    [ContextMenu("Test Kulkas SFX")]
    private void TestKulkasSFX()
    {
        if (Application.isPlaying)
            PlayKulkasOpen();
    }

    [ContextMenu("Test Kulkas Close SFX")]
    private void TestKulkasCloseSFX()
    {
        if (Application.isPlaying)
            PlayKulkasClose();
    }

    [ContextMenu("Test Showcase SFX")]
    private void TestShowcaseSFX()
    {
        if (Application.isPlaying)
            PlayShowcaseOpen();
    }

    [ContextMenu("Test Showcase Close SFX")]
    private void TestShowcaseCloseSFX()
    {
        if (Application.isPlaying)
            PlayShowcaseClose();
    }

    [ContextMenu("Test Item Pickup SFX")]
    private void TestItemPickupSFX()
    {
        if (Application.isPlaying)
            PlayItemPickup();
    }

    [ContextMenu("Test Inventory Full SFX")]
    private void TestInventoryFullSFX()
    {
        if (Application.isPlaying)
            PlayInventoryFull();
    }

    [ContextMenu("Test Return Item SFX")]
    private void TestReturnItemSFX()
    {
        if (Application.isPlaying)
            PlayReturnItem();
    }

    [ContextMenu("Test Customer Arrival SFX")]
    private void TestCustomerArrivalSFX()
    {
        if (Application.isPlaying)
            PlayCustomerArrival();
    }

    [ContextMenu("Test Transaction Success SFX")]
    private void TestTransactionSuccessSFX()
    {
        if (Application.isPlaying)
            PlayTransactionSuccess();
    }

    [ContextMenu("Test Transaction Failed SFX")]
    private void TestTransactionFailedSFX()
    {
        if (Application.isPlaying)
            PlayTransactionFailed();
    }

    [ContextMenu("Test Button Click SFX")]
    private void TestButtonClickSFX()
    {
        if (Application.isPlaying)
            PlayButtonClick();
    }

    [ContextMenu("Test Button Hover SFX")]
    private void TestButtonHoverSFX()
    {
        if (Application.isPlaying)
            PlayButtonHover();
    }

    [ContextMenu("Test Background Music")]
    private void TestBackgroundMusic()
    {
        if (Application.isPlaying)
            PlayMusic();
    }

    [ContextMenu("Test Street Ambience")]
    private void TestStreetAmbience()
    {
        if (Application.isPlaying)
            PlayAmbience();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
