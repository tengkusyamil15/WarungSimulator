using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility untuk membangun dan merapikan popup MainMenu.unity
/// menggunakan sub-sprite hasil slice milik user tanpa mengubah .meta atau UI pertama.
/// </summary>
public static class WarungMainMenuPopupEditor
{
    private const string BukaWarungTexturePath =
        "Assets/_WarungSimulator/Art/Sprites/MainMenu/Pop up - Buka Toko/Pop Up Menu_Buka Warung_Tanpa Nama.png";
    private const string BukaWarungSubSpriteName = "Pop Up Menu_Buka Warung_Tanpa Nama_0";

    private const string LanjutkanTexturePath =
        "Assets/_WarungSimulator/Art/Sprites/MainMenu/Pop up - Lanjutkan/Pop Up Menu_Lanjutkan.png";

    private const string KeluarTexturePath =
        "Assets/_WarungSimulator/Art/Sprites/MainMenu/Pop up Keluar/Pop Up Menu_Keluar_No Text.png";
    private const string KeluarSubSpriteName = "Pop Up Menu_Keluar_No Text_0";

    private const string BgmClipPath =
        "Assets/_WarungSimulator/Audio/SFX/xtremefreddy-game-music-loop-6-144641.mp3";
    private const string ClickClipPath =
        "Assets/_WarungSimulator/Audio/SFX/creatorshome-mouse-click-331781.mp3";
    private const string HoverClipPath =
        "Assets/_WarungSimulator/Audio/SFX/47313572-ui-sounds-pack-4-9-359736.mp3";

    private const string BootScenePath =
        "Assets/_WarungSimulator/Scenes/BootScene.unity";
    private const string MainMenuScenePath =
        "Assets/_WarungSimulator/Scenes/MainMenu.unity";
    private const string MainScenePath =
        "Assets/_WarungSimulator/Scenes/MainScene.unity";
    private const string MainMenuBgPath =
        "Assets/_WarungSimulator/Art/Sprites/MainMenu/Background/Backround main menu.png";
    private const string MatchaFontPath =
        "Assets/TextMesh Pro/Fonts/Matcha Squishy SDF.asset";

    [MenuItem("Warung Simulator/MainMenu/Setup Popup Buka Warung & Loading")]
    public static void SetupPopupBukaWarungAndLoading()
    {
        if (!TryGetMainMenuContext(out Scene scene, out Canvas canvas, out MainMenuUI menuUI))
            return;

        Sprite bukuNotaSprite = LoadSubSprite(BukaWarungTexturePath, BukaWarungSubSpriteName);
        if (bukuNotaSprite == null)
        {
            Debug.LogError("[MAINMENU SETUP] Sub-sprite Buku Nota tidak ditemukan di: " + BukaWarungTexturePath);
            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Setup Popup Buka Warung & Loading",
            "Buat atau perbarui Panel_BukaWarung dan Panel_Loading pada Canvas_MainMenu?\n\n" +
            "UI MainMenu lama, file .meta sprite, dan MainScene.unity tidak akan diubah.",
            "Terapkan",
            "Batal"))
        {
            return;
        }

        TMP_FontAsset sharedFont = ResolveMainMenuFont(canvas);
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Popup Buka Warung & Loading");

        try
        {
            BuildBukaWarungAndLoading(canvas, menuUI, bukuNotaSprite, sharedFont);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[MAINMENU SETUP] Panel_BukaWarung & Panel_Loading selesai. Simpan MainMenu.unity setelah Playtest.");
        }
        finally
        {
            Undo.CollapseUndoOperations(undoGroup);
        }
    }

    [MenuItem("Warung Simulator/MainMenu/Setup Sisa MainMenu (Pengaturan, Lanjutkan, Keluar, Audio)")]
    public static void SetupRemainingMainMenu()
    {
        if (!TryGetMainMenuContext(out Scene scene, out Canvas canvas, out MainMenuUI menuUI))
            return;

        Sprite lanjutkanSprite = LoadSingleOrBestSprite(LanjutkanTexturePath);
        Sprite keluarSprite = LoadSubSprite(KeluarTexturePath, KeluarSubSpriteName);

        if (lanjutkanSprite == null || keluarSprite == null)
        {
            Debug.LogError("[MAINMENU SETUP] Sprite Pop Up Menu_Lanjutkan atau Pop Up Menu_Keluar_No Text tidak ditemukan.");
            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Setup Sisa MainMenu",
            "Akan melakukan:\n" +
            "1. Perbaiki Slider & Raycast Target pada panel Pengaturan (desain tetap dipertahankan)\n" +
            "2. Setup Panel_Lanjutkan (pakai Pop Up Menu_Lanjutkan)\n" +
            "3. Setup Panel_ExitConfirm (pakai Pop Up Menu_Keluar_No Text)\n" +
            "4. Setup AudioManager di MainMenu + nonaktifkan FreeCamera di Main Camera\n\n" +
            "File .meta sprite dan MainScene.unity tidak diubah.",
            "Terapkan",
            "Batal"))
        {
            return;
        }

        TMP_FontAsset sharedFont = ResolveMainMenuFont(canvas);
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Sisa MainMenu");

        try
        {
            var so = new SerializedObject(menuUI);

            FixSettingsPanel(canvas, menuUI, so);
            BuildLanjutkanPanel(canvas, so, lanjutkanSprite, sharedFont);
            BuildExitConfirmPanel(canvas, so, keluarSprite, sharedFont);
            EnsureLoadingAtFront(canvas, so, sharedFont);
            SetupAudioManagerInScene(scene);
            DisableMainCameraFreeCamera(scene);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(menuUI);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[MAINMENU SETUP] Sisa MainMenu (Pengaturan, Lanjutkan, Keluar, AudioManager) berhasil dikonfigurasi. Uji di Play Mode lalu simpan MainMenu.unity.");
        }
        finally
        {
            Undo.CollapseUndoOperations(undoGroup);
        }
    }

    [MenuItem("Warung Simulator/MainMenu/Setup BootScene (Loading Awal)")]
    public static void SetupBootScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[BOOT SETUP] Keluar dari Play Mode terlebih dahulu.");
            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Setup BootScene (Loading Awal)",
            "Akan mengonfigurasi BootScene.unity dengan:\n" +
            "- Background Warung + Judul 'JAGA WARUNG' (font Matcha Squishy)\n" +
            "- ProgressBar & Tips loading asynchronous menuju MainMenu\n" +
            "- Mendaftarkan BootScene.unity di urutan 0 Build Settings\n\n" +
            "Lanjutkan?",
            "Terapkan",
            "Batal"))
        {
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!string.Equals(scene.path.Replace('\\', '/'), BootScenePath, StringComparison.OrdinalIgnoreCase))
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            scene = EditorSceneManager.OpenScene(BootScenePath, OpenSceneMode.Single);
        }

        Canvas canvas = FindObjectInScene<Canvas>(scene, "Canvas_Boot") ?? FindAnyInScene<Canvas>(scene);
        if (canvas == null)
        {
            Debug.LogError("[BOOT SETUP] Canvas_Boot tidak ditemukan di BootScene.unity.");
            return;
        }

        Sprite bgSprite = LoadSingleOrBestSprite(MainMenuBgPath);
        TMP_FontAsset titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MatchaFontPath) ?? ResolveMainMenuFont(canvas);
        TMP_FontAsset bodyFont = TMP_Settings.defaultFontAsset ?? titleFont;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup BootScene");

        try
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                Undo.RecordObject(scaler, "Configure CanvasScaler");
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            // Sembunyikan Geometry template 3D agar tidak muncul bola template
            GameObject geometryGo = FindGameObjectInScene(scene, "Geometry");
            if (geometryGo != null)
            {
                Undo.RecordObject(geometryGo, "Hide template Geometry");
                geometryGo.SetActive(false);
            }

            DisableFreeCameraInScene(scene);

            // Background Warung
            Transform bgTf = FindChildRecursive(canvas.transform, "IMG_Background");
            if (bgTf != null)
            {
                var bgRt = bgTf as RectTransform;
                if (bgRt != null) EnsureStretchFull(bgTf.gameObject);
                Image bgImg = bgTf.GetComponent<Image>();
                if (bgImg != null && bgSprite != null)
                {
                    Undo.RecordObject(bgImg, "Set Boot background sprite");
                    bgImg.sprite = bgSprite;
                    bgImg.color = Color.white;
                    bgImg.preserveAspect = false;
                }
            }

            // Panel_Loading overlay gelap tipis agar teks & bar jelas
            Transform panelTf = FindChildRecursive(canvas.transform, "Panel_Loading");
            if (panelTf != null)
            {
                EnsureStretchFull(panelTf.gameObject);
                Image panelImg = panelTf.GetComponent<Image>();
                if (panelImg != null)
                {
                    Undo.RecordObject(panelImg, "Style Panel_Loading");
                    panelImg.sprite = null;
                    panelImg.color = new Color(0.06f, 0.04f, 0.03f, 0.58f);
                }
            }

            Transform contentParent = panelTf != null ? panelTf : canvas.transform;

            // Judul JAGA WARUNG (Matcha Squishy + gradient kuning-oranye + outline coklat)
            Transform titleTf = FindChildRecursive(canvas.transform, "TXT_GameTitle");
            GameObject titleGo = titleTf != null ? titleTf.gameObject : FindOrCreateUIObject("TXT_GameTitle", contentParent);
            EnsureRect(titleGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 165f), new Vector2(900f, 260f));
            TextMeshProUGUI titleTmp = EnsureComponent<TextMeshProUGUI>(titleGo);
            Undo.RecordObject(titleTmp, "Style JAGA WARUNG title");
            if (titleFont != null) titleTmp.font = titleFont;
            titleTmp.text = "JAGA\nWARUNG";
            titleTmp.fontSize = 118f;
            titleTmp.lineSpacing = -12f;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = Color.white;
            titleTmp.enableVertexGradient = true;
            titleTmp.colorGradient = new VertexGradient(
                new Color(1f, 0.89f, 0.28f, 1f),
                new Color(1f, 0.89f, 0.28f, 1f),
                new Color(0.93f, 0.45f, 0.07f, 1f),
                new Color(0.93f, 0.45f, 0.07f, 1f));
            titleTmp.outlineWidth = 0.26f;
            titleTmp.outlineColor = new Color32(38, 17, 4, 255);
            titleTmp.raycastTarget = false;

            // ProgressBar
            Transform barTf = FindChildRecursive(canvas.transform, "ProgressBar");
            Slider progressBar = barTf != null ? barTf.GetComponent<Slider>() : null;
            if (progressBar == null)
                progressBar = EnsureProgressBar("ProgressBar", contentParent, new Vector2(0f, -65f), new Vector2(720f, 34f));
            else
                StyleBootProgressBar(progressBar);

            // TXT_LoadingStatus
            Transform statusTf = FindChildRecursive(canvas.transform, "TXT_LoadingStatus");
            GameObject statusGo = statusTf != null ? statusTf.gameObject : FindOrCreateUIObject("TXT_LoadingStatus", contentParent);
            EnsureRect(statusGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -125f), new Vector2(700f, 50f));
            TextMeshProUGUI statusTmp = EnsureComponent<TextMeshProUGUI>(statusGo);
            ConfigureTmp(statusTmp, "Menyiapkan Warung... 0%", 28f, new Color(1f, 0.96f, 0.86f, 1f),
                TextAlignmentOptions.Center, bodyFont, FontStyles.Bold);

            // TXT_GameTips
            Transform tipsTf = FindChildRecursive(canvas.transform, "TXT_GameTips");
            GameObject tipsGo = tipsTf != null ? tipsTf.gameObject : FindOrCreateUIObject("TXT_GameTips", contentParent);
            EnsureRect(tipsGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(960f, 80f));
            TextMeshProUGUI tipsTmp = EnsureComponent<TextMeshProUGUI>(tipsGo);
            ConfigureTmp(tipsTmp, "Tips: Tekan E untuk mengambil barang dari rak dan F untuk melayani pelanggan.",
                24f, new Color(0.95f, 0.92f, 0.84f, 0.92f), TextAlignmentOptions.Center, bodyFont, FontStyles.Italic);

            // Pasang BootSceneLoader
            BootSceneLoader loader = FindAnyInScene<BootSceneLoader>(scene);
            if (loader == null)
            {
                GameObject mgrGo = FindGameObjectInScene(scene, "BootManager");
                if (mgrGo == null)
                {
                    mgrGo = new GameObject("BootManager");
                    Undo.RegisterCreatedObjectUndo(mgrGo, "Create BootManager");
                }
                loader = Undo.AddComponent<BootSceneLoader>(mgrGo);
            }

            Undo.RecordObject(loader, "Assign BootSceneLoader references");
            var loaderSO = new SerializedObject(loader);
            loaderSO.FindProperty("nextSceneName").stringValue = "MainMenu";
            loaderSO.FindProperty("progressBar").objectReferenceValue = progressBar;
            loaderSO.FindProperty("statusText").objectReferenceValue = statusTmp;
            loaderSO.FindProperty("tipsText").objectReferenceValue = tipsTmp;
            loaderSO.ApplyModifiedProperties();
            EditorUtility.SetDirty(loader);

            EnsureBootSceneInBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[BOOT SETUP] BootScene.unity dan Build Settings berhasil dikonfigurasi. Uji Play Mode lalu simpan BootScene.unity (Ctrl+S).");
        }
        finally
        {
            Undo.CollapseUndoOperations(undoGroup);
        }
    }

    private static void FixSettingsPanel(Canvas canvas, MainMenuUI menuUI, SerializedObject menuSO)
    {
        Transform settingsTf = canvas.transform.Find("Pengaturan") ?? canvas.transform.Find("Panel_Settings");
        if (settingsTf == null)
        {
            Debug.LogWarning("[MAINMENU SETUP] Panel Pengaturan / Panel_Settings tidak ditemukan di Canvas_MainMenu.");
            return;
        }

        GameObject settingsGo = settingsTf.gameObject;
        menuSO.FindProperty("panelSettings").objectReferenceValue = settingsGo;

        Image backdrop = settingsGo.GetComponent<Image>();
        if (backdrop != null)
        {
            Undo.RecordObject(backdrop, "Ensure settings backdrop blocks behind");
            backdrop.raycastTarget = true;
        }

        // Pastikan teks label di dalam Pengaturan tidak memblokir drag slider
        foreach (TMP_Text tmp in settingsGo.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp.GetComponentInParent<Button>() == null)
            {
                Undo.RecordObject(tmp, "Disable label raycastTarget");
                tmp.raycastTarget = false;
                EditorUtility.SetDirty(tmp);
            }
        }

        // Pastikan semua Graphic dekorasi pada Papan tidak menutupi raycast slider secara keliru
        Slider[] sliders = settingsGo.GetComponentsInChildren<Slider>(true);
        Slider musicSlider = FindByNames(sliders, "Slider_Music", "Slider_MasterVolume") ?? (sliders.Length > 0 ? sliders[0] : null);
        Slider sfxSlider = FindByNames(sliders, "Slider_SFX", "Slider_MasterVolume (1)") ?? (sliders.Length > 1 ? sliders[1] : null);

        if (musicSlider != null)
        {
            RepairSlider(musicSlider, "Slider_Music");
            menuSO.FindProperty("sliderMusicVolume").objectReferenceValue = musicSlider;
        }

        if (sfxSlider != null)
        {
            RepairSlider(sfxSlider, "Slider_SFX");
            menuSO.FindProperty("sliderSFXVolume").objectReferenceValue = sfxSlider;
        }

        // Pastikan BTN_Back bisa diklik & tidak memblokir area slider
        Button backBtn = settingsGo.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name.Contains("Back"));
        if (backBtn != null && backBtn.targetGraphic != null)
        {
            Undo.RecordObject(backBtn.targetGraphic, "Ensure BTN_Back raycast");
            backBtn.targetGraphic.raycastTarget = true;
        }

        // Pastikan Pengaturan berada di depan Panel_MainMenu
        Transform mainMenuTf = canvas.transform.Find("Panel_MainMenu");
        if (mainMenuTf != null && settingsTf.GetSiblingIndex() <= mainMenuTf.GetSiblingIndex())
            settingsTf.SetSiblingIndex(mainMenuTf.GetSiblingIndex() + 1);

        settingsGo.SetActive(false);
    }

    private static void RepairSlider(Slider slider, string preferredName)
    {
        Undo.RecordObject(slider.gameObject, "Rename slider");
        slider.gameObject.name = preferredName;

        Undo.RecordObject(slider, "Repair slider settings");
        slider.interactable = true;
        slider.minValue = 0f;
        slider.maxValue = 1f;

        Transform handleArea = slider.transform.Find("Handle Slide Area");
        if (handleArea != null)
        {
            var areaRt = handleArea as RectTransform;
            if (areaRt != null)
            {
                Undo.RecordObject(areaRt, "Fix Handle Slide Area rect");
                areaRt.anchorMin = Vector2.zero;
                areaRt.anchorMax = Vector2.one;
                areaRt.offsetMin = new Vector2(10f, 0f);
                areaRt.offsetMax = new Vector2(-10f, 0f);
            }

            Transform handle = handleArea.Find("Handle");
            if (handle != null)
            {
                var handleRt = handle as RectTransform;
                if (handleRt != null)
                    slider.handleRect = handleRt;

                Image handleImg = handle.GetComponent<Image>();
                if (handleImg != null)
                {
                    Undo.RecordObject(handleImg, "Fix Handle raycast");
                    handleImg.raycastTarget = true;
                    slider.targetGraphic = handleImg;
                }
            }
        }

        Transform fillArea = slider.transform.Find("Fill Area");
        if (fillArea != null)
        {
            Transform fill = fillArea.Find("Fill");
            if (fill != null && fill is RectTransform fillRt)
                slider.fillRect = fillRt;
        }

        // Pastikan slider dirender di atas sibling teks di parent-nya
        slider.transform.SetAsLastSibling();
        EditorUtility.SetDirty(slider);
    }

    private static void BuildLanjutkanPanel(Canvas canvas, SerializedObject menuSO, Sprite lanjutkanSprite, TMP_FontAsset sharedFont)
    {
        GameObject panelGo = FindOrCreateUIObject("Panel_Lanjutkan", canvas.transform);
        RectTransform panelRt = EnsureStretchFull(panelGo);
        Image backdrop = EnsureComponent<Image>(panelGo);
        Undo.RecordObject(backdrop, "Configure Lanjutkan backdrop");
        backdrop.sprite = null;
        backdrop.color = new Color(0f, 0f, 0f, 0.65f);
        backdrop.raycastTarget = true;

        GameObject cardGo = FindOrCreateUIObject("IMG_ProgresCard", panelRt);
        RectTransform cardRt = EnsureRect(cardGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 20f), new Vector2(820f, 520f));
        Image cardImg = EnsureComponent<Image>(cardGo);
        Undo.RecordObject(cardImg, "Configure Lanjutkan card sprite");
        cardImg.sprite = lanjutkanSprite;
        cardImg.preserveAspect = true;
        cardImg.color = Color.white;
        cardImg.raycastTarget = true;

        GameObject infoGo = FindOrCreateUIObject("TXT_LanjutkanInfo", cardRt);
        EnsureRect(infoGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(30f, -10f), new Vector2(460f, 180f));
        TextMeshProUGUI infoTmp = EnsureComponent<TextMeshProUGUI>(infoGo);
        ConfigureTmp(infoTmp, "Belum ada permainan tersimpan.", 26f, new Color(0.15f, 0.15f, 0.15f, 1f),
            TextAlignmentOptions.Center, sharedFont, FontStyles.Normal);

        Button btnConfirm = EnsureStyledButton(
            "BTN_KonfirmasiLanjutkan", cardRt, new Vector2(140f, -155f), new Vector2(210f, 58f),
            "Lanjutkan", new Color(0.18f, 0.52f, 0.24f, 1f), sharedFont);

        Button btnBack = EnsureStyledButton(
            "BTN_KembaliLanjutkan", cardRt, new Vector2(-100f, -155f), new Vector2(190f, 58f),
            "Kembali", new Color(0.45f, 0.28f, 0.20f, 1f), sharedFont);

        panelGo.SetActive(false);

        menuSO.FindProperty("panelLanjutkan").objectReferenceValue = panelGo;
        menuSO.FindProperty("txtLanjutkanInfo").objectReferenceValue = infoTmp;
        menuSO.FindProperty("btnKonfirmasiLanjutkan").objectReferenceValue = btnConfirm;
        menuSO.FindProperty("btnKembaliLanjutkan").objectReferenceValue = btnBack;
    }

    private static void BuildExitConfirmPanel(Canvas canvas, SerializedObject menuSO, Sprite keluarSprite, TMP_FontAsset sharedFont)
    {
        GameObject panelGo = FindOrCreateUIObject("Panel_ExitConfirm", canvas.transform);
        RectTransform panelRt = EnsureStretchFull(panelGo);
        Image backdrop = EnsureComponent<Image>(panelGo);
        Undo.RecordObject(backdrop, "Configure Exit backdrop");
        backdrop.sprite = null;
        backdrop.color = new Color(0f, 0f, 0f, 0.65f);
        backdrop.raycastTarget = true;

        // Rasio asli sub-sprite Pop Up Menu_Keluar_No Text_0 = 2185 x 1832
        GameObject boardGo = FindOrCreateUIObject("IMG_PapanKeluar", panelRt);
        RectTransform boardRt = EnsureRect(boardGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 40f), new Vector2(760f, 637f));
        Image boardImg = EnsureComponent<Image>(boardGo);
        Undo.RecordObject(boardImg, "Configure Exit board sprite");
        boardImg.sprite = keluarSprite;
        boardImg.preserveAspect = true;
        boardImg.color = Color.white;
        boardImg.raycastTarget = true;

        GameObject titleGo = FindOrCreateUIObject("TXT_ExitQuestion", boardRt);
        EnsureRect(titleGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 35f), new Vector2(540f, 90f));
        TextMeshProUGUI titleTmp = EnsureComponent<TextMeshProUGUI>(titleGo);
        TMP_FontAsset questionFont = titleTmp.font != null ? titleTmp.font : sharedFont;
        ConfigureTmp(titleTmp, "Yakin Keluar?", 48f, new Color(0.12f, 0.10f, 0.08f, 1f),
            TextAlignmentOptions.Center, questionFont, FontStyles.Bold);

        Button btnYes = EnsureTextOnlyButton(
            "BTN_ExitYa", boardRt, new Vector2(-140f, -125f), new Vector2(180f, 74f),
            "Ya", 42f, new Color(0.12f, 0.10f, 0.08f, 1f), sharedFont);

        Button btnNo = EnsureTextOnlyButton(
            "BTN_ExitTidak", boardRt, new Vector2(140f, -125f), new Vector2(210f, 74f),
            "Tidak", 42f, new Color(0.12f, 0.10f, 0.08f, 1f), sharedFont);

        panelGo.SetActive(false);

        menuSO.FindProperty("panelExitConfirm").objectReferenceValue = panelGo;
        menuSO.FindProperty("btnExitYes").objectReferenceValue = btnYes;
        menuSO.FindProperty("btnExitNo").objectReferenceValue = btnNo;
    }

    private static void EnsureLoadingAtFront(Canvas canvas, SerializedObject menuSO, TMP_FontAsset sharedFont)
    {
        Transform existingLoading = canvas.transform.Find("Panel_Loading");
        if (existingLoading != null)
        {
            existingLoading.SetAsLastSibling();
            return;
        }

        GameObject loadingGo = CreateLoadingPanel(canvas.transform, sharedFont, out Slider progressSlider, out TextMeshProUGUI statusTmp);
        menuSO.FindProperty("panelLoading").objectReferenceValue = loadingGo;
        menuSO.FindProperty("loadingProgressBar").objectReferenceValue = progressSlider;
        menuSO.FindProperty("txtLoadingStatus").objectReferenceValue = statusTmp;
    }

    private static void SetupAudioManagerInScene(Scene scene)
    {
        AudioManager existing = FindAnyInScene<AudioManager>(scene);
        if (existing == null)
        {
            var go = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(go, "Create AudioManager in MainMenu");
            existing = Undo.AddComponent<AudioManager>(go);
        }

        AudioClip bgm = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmClipPath);
        AudioClip click = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClipPath);
        AudioClip hover = AssetDatabase.LoadAssetAtPath<AudioClip>(HoverClipPath);

        Undo.RecordObject(existing, "Assign MainMenu AudioClips");
        var audioSO = new SerializedObject(existing);
        if (bgm != null) audioSO.FindProperty("backgroundMusic").objectReferenceValue = bgm;
        if (click != null) audioSO.FindProperty("buttonClick").objectReferenceValue = click;
        if (hover != null) audioSO.FindProperty("buttonHover").objectReferenceValue = hover;
        audioSO.ApplyModifiedProperties();
        EditorUtility.SetDirty(existing);
    }

    private static void StyleBootProgressBar(Slider slider)
    {
        EnsureRect(slider.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -65f), new Vector2(720f, 34f));

        Undo.RecordObject(slider, "Style Boot ProgressBar");
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;

        Transform bg = slider.transform.Find("Background");
        if (bg != null && bg.TryGetComponent(out Image bgImg))
        {
            Undo.RecordObject(bgImg, "Style ProgressBar Background");
            bgImg.color = new Color(0.18f, 0.12f, 0.08f, 0.92f);
        }

        Transform fillArea = slider.transform.Find("Fill Area");
        if (fillArea != null)
        {
            EnsureStretchFull(fillArea.gameObject, 5f, 5f, 5f, 5f);
            Transform fill = fillArea.Find("Fill");
            if (fill != null && fill.TryGetComponent(out Image fillImg))
            {
                Undo.RecordObject(fillImg, "Style ProgressBar Fill");
                fillImg.color = new Color(0.96f, 0.62f, 0.08f, 1f);
                slider.fillRect = fillImg.rectTransform;
            }
        }

        Transform handleArea = slider.transform.Find("Handle Slide Area");
        if (handleArea != null)
            handleArea.gameObject.SetActive(false);
    }

    private static void EnsureBootSceneInBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>();
        string[] desired = { BootScenePath, MainMenuScenePath, MainScenePath };

        foreach (string path in desired)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing == null || string.IsNullOrEmpty(existing.path)) continue;
            if (!desired.Any(d => string.Equals(d, existing.path, StringComparison.OrdinalIgnoreCase)))
                scenes.Add(existing);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void DisableFreeCameraInScene(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null && mb.GetType().Name == "FreeCamera" && mb.enabled)
                {
                    Undo.RecordObject(mb, "Disable FreeCamera");
                    mb.enabled = false;
                    EditorUtility.SetDirty(mb);
                }
            }
        }
    }

    private static GameObject FindGameObjectInScene(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tf in root.GetComponentsInChildren<Transform>(true))
            {
                if (tf.name == objectName)
                    return tf.gameObject;
            }
        }
        return null;
    }

    private static Transform FindChildRecursive(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform found = FindChildRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static void DisableMainCameraFreeCamera(Scene scene)
    {
        Camera cam = FindObjectInScene<Camera>(scene, "Main Camera");
        if (cam == null) return;

        foreach (MonoBehaviour mb in cam.GetComponents<MonoBehaviour>())
        {
            if (mb != null && mb.GetType().Name == "FreeCamera" && mb.enabled)
            {
                Undo.RecordObject(mb, "Disable FreeCamera in MainMenu");
                mb.enabled = false;
                EditorUtility.SetDirty(mb);
            }
        }
    }

    private static void BuildBukaWarungAndLoading(Canvas canvas, MainMenuUI menuUI, Sprite bukuNotaSprite, TMP_FontAsset sharedFont)
    {
        GameObject panelGo = FindOrCreateUIObject("Panel_BukaWarung", canvas.transform);
        RectTransform panelRt = EnsureStretchFull(panelGo);
        Image backdrop = EnsureComponent<Image>(panelGo);
        Undo.RecordObject(backdrop, "Configure BukaWarung backdrop");
        backdrop.sprite = null;
        backdrop.color = new Color(0f, 0f, 0f, 0.65f);
        backdrop.raycastTarget = true;

        GameObject notaGo = FindOrCreateUIObject("IMG_BukuNota", panelRt);
        RectTransform notaRt = EnsureRect(notaGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 35f), new Vector2(540f, 750f));
        Image notaImg = EnsureComponent<Image>(notaGo);
        Undo.RecordObject(notaImg, "Configure Buku Nota sprite");
        notaImg.sprite = bukuNotaSprite;
        notaImg.preserveAspect = true;
        notaImg.color = Color.white;
        notaImg.raycastTarget = true;

        GameObject inputGo = FindOrCreateUIObject("Input_NamaWarung", notaRt);
        RectTransform inputRt = EnsureRect(inputGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -185f), new Vector2(375f, 60f));
        Image inputBg = EnsureComponent<Image>(inputGo);
        Undo.RecordObject(inputBg, "Configure Input background");
        inputBg.color = new Color(1f, 1f, 1f, 0.01f);

        TMP_InputField inputField = EnsureComponent<TMP_InputField>(inputGo);
        GameObject textAreaGo = FindOrCreateUIObject("Text Area", inputRt);
        RectTransform textAreaRt = EnsureStretchFull(textAreaGo, 8f, 8f, 4f, 4f);
        EnsureComponent<RectMask2D>(textAreaGo);

        GameObject placeholderGo = FindOrCreateUIObject("Placeholder", textAreaRt);
        EnsureStretchFull(placeholderGo);
        TextMeshProUGUI placeholderTmp = EnsureComponent<TextMeshProUGUI>(placeholderGo);
        ConfigureTmp(placeholderTmp, "Contoh: Warung Budi...", 24f, new Color(0.35f, 0.35f, 0.35f, 0.75f),
            TextAlignmentOptions.MidlineLeft, sharedFont, FontStyles.Italic);

        GameObject inputTextGo = FindOrCreateUIObject("Text", textAreaRt);
        EnsureStretchFull(inputTextGo);
        TextMeshProUGUI inputTmp = EnsureComponent<TextMeshProUGUI>(inputTextGo);
        ConfigureTmp(inputTmp, string.Empty, 26f, new Color(0.12f, 0.12f, 0.12f, 1f),
            TextAlignmentOptions.MidlineLeft, sharedFont, FontStyles.Bold);

        Undo.RecordObject(inputField, "Configure TMP_InputField");
        inputField.textViewport = textAreaRt;
        inputField.textComponent = inputTmp;
        inputField.placeholder = placeholderTmp;
        inputField.characterLimit = 28;
        inputField.lineType = TMP_InputField.LineType.SingleLine;

        GameObject errorGo = FindOrCreateUIObject("TXT_ErrorNamaWarung", panelRt);
        EnsureRect(errorGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -368f), new Vector2(540f, 38f));
        TextMeshProUGUI errorTmp = EnsureComponent<TextMeshProUGUI>(errorGo);
        ConfigureTmp(errorTmp, string.Empty, 22f, new Color(1f, 0.35f, 0.35f, 1f),
            TextAlignmentOptions.Center, sharedFont, FontStyles.Bold);
        errorGo.SetActive(false);

        Button btnKonfirmasi = EnsureStyledButton(
            "BTN_KonfirmasiBukaWarung", panelRt, new Vector2(130f, -430f), new Vector2(230f, 62f),
            "Buka Warung", new Color(0.18f, 0.52f, 0.24f, 1f), sharedFont);

        Button btnKembali = EnsureStyledButton(
            "BTN_KembaliBukaWarung", panelRt, new Vector2(-130f, -430f), new Vector2(210f, 62f),
            "Kembali", new Color(0.45f, 0.28f, 0.20f, 1f), sharedFont);

        GameObject overwriteGo = FindOrCreateUIObject("Panel_OverwriteConfirm", panelRt);
        EnsureStretchFull(overwriteGo);
        Image overwriteBackdrop = EnsureComponent<Image>(overwriteGo);
        Undo.RecordObject(overwriteBackdrop, "Configure Overwrite backdrop");
        overwriteBackdrop.color = new Color(0f, 0f, 0f, 0.72f);

        GameObject dialogBox = FindOrCreateUIObject("Box_Overwrite", overwriteGo.transform);
        RectTransform dialogRt = EnsureRect(dialogBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 300f));
        Image dialogImg = EnsureComponent<Image>(dialogBox);
        Undo.RecordObject(dialogImg, "Configure Overwrite box");
        dialogImg.color = new Color(0.96f, 0.94f, 0.88f, 1f);

        GameObject msgGo = FindOrCreateUIObject("TXT_OverwriteMessage", dialogRt);
        EnsureRect(msgGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 45f), new Vector2(540f, 130f));
        TextMeshProUGUI msgTmp = EnsureComponent<TextMeshProUGUI>(msgGo);
        ConfigureTmp(msgTmp,
            "Data permainan sebelumnya ditemukan.\nMemulai warung baru akan menimpa data lama.\n\nLanjutkan?",
            24f, new Color(0.15f, 0.12f, 0.10f, 1f), TextAlignmentOptions.Center, sharedFont, FontStyles.Bold);

        Button btnOverwriteYes = EnsureStyledButton(
            "BTN_OverwriteYa", dialogRt, new Vector2(125f, -85f), new Vector2(210f, 58f),
            "Ya, Mulai Baru", new Color(0.75f, 0.22f, 0.18f, 1f), sharedFont);

        Button btnOverwriteNo = EnsureStyledButton(
            "BTN_OverwriteBatal", dialogRt, new Vector2(-125f, -85f), new Vector2(190f, 58f),
            "Batal", new Color(0.32f, 0.32f, 0.32f, 1f), sharedFont);

        overwriteGo.SetActive(false);
        panelGo.SetActive(false);

        GameObject loadingGo = CreateLoadingPanel(canvas.transform, sharedFont, out Slider progressSlider, out TextMeshProUGUI statusTmp);

        Undo.RecordObject(menuUI, "Assign Popup Buka Warung & Loading references");
        var so = new SerializedObject(menuUI);
        so.FindProperty("panelBukaWarung").objectReferenceValue = panelGo;
        so.FindProperty("inputNamaWarung").objectReferenceValue = inputField;
        so.FindProperty("txtBukaWarungError").objectReferenceValue = errorTmp;
        so.FindProperty("btnKonfirmasiBukaWarung").objectReferenceValue = btnKonfirmasi;
        so.FindProperty("btnKembaliBukaWarung").objectReferenceValue = btnKembali;
        so.FindProperty("panelOverwriteConfirm").objectReferenceValue = overwriteGo;
        so.FindProperty("btnOverwriteYes").objectReferenceValue = btnOverwriteYes;
        so.FindProperty("btnOverwriteNo").objectReferenceValue = btnOverwriteNo;
        so.FindProperty("panelLoading").objectReferenceValue = loadingGo;
        so.FindProperty("loadingProgressBar").objectReferenceValue = progressSlider;
        so.FindProperty("txtLoadingStatus").objectReferenceValue = statusTmp;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(menuUI);
    }

    private static GameObject CreateLoadingPanel(
        Transform canvasTransform,
        TMP_FontAsset sharedFont,
        out Slider progressSlider,
        out TextMeshProUGUI statusTmp)
    {
        GameObject loadingGo = FindOrCreateUIObject("Panel_Loading", canvasTransform);
        EnsureStretchFull(loadingGo);
        Image loadingBg = EnsureComponent<Image>(loadingGo);
        Undo.RecordObject(loadingBg, "Configure Loading backdrop");
        loadingBg.color = new Color(0.08f, 0.08f, 0.08f, 0.95f);

        GameObject loadingTitleGo = FindOrCreateUIObject("TXT_LoadingTitle", loadingGo.transform);
        EnsureRect(loadingTitleGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 70f), new Vector2(700f, 70f));
        TextMeshProUGUI loadingTitleTmp = EnsureComponent<TextMeshProUGUI>(loadingTitleGo);
        ConfigureTmp(loadingTitleTmp, "WARUNG SIMULATOR", 42f, Color.white,
            TextAlignmentOptions.Center, sharedFont, FontStyles.Bold);

        GameObject statusGo = FindOrCreateUIObject("TXT_LoadingStatus", loadingGo.transform);
        EnsureRect(statusGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -65f), new Vector2(600f, 45f));
        statusTmp = EnsureComponent<TextMeshProUGUI>(statusGo);
        ConfigureTmp(statusTmp, "Membuka Warung... 0%", 24f, new Color(0.9f, 0.9f, 0.9f, 1f),
            TextAlignmentOptions.Center, sharedFont, FontStyles.Normal);

        progressSlider = EnsureProgressBar("ProgressBar_Loading", loadingGo.transform,
            new Vector2(0f, -15f), new Vector2(640f, 28f));

        loadingGo.SetActive(false);
        return loadingGo;
    }

    private static bool TryGetMainMenuContext(out Scene scene, out Canvas canvas, out MainMenuUI menuUI)
    {
        canvas = null;
        menuUI = null;
        scene = SceneManager.GetActiveScene();

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[MAINMENU SETUP] Keluar dari Play Mode terlebih dahulu.");
            return false;
        }

        if (!scene.IsValid() || !string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[MAINMENU SETUP] Buka scene MainMenu.unity terlebih dahulu. Scene aktif: " + scene.name);
            return false;
        }

        canvas = FindObjectInScene<Canvas>(scene, "Canvas_MainMenu");
        menuUI = FindAnyInScene<MainMenuUI>(scene);
        if (canvas == null || menuUI == null)
        {
            Debug.LogError("[MAINMENU SETUP] Canvas_MainMenu atau MainMenuUI tidak ditemukan di scene MainMenu.");
            return false;
        }

        return true;
    }

    private static Slider FindByNames(Slider[] sliders, params string[] names)
    {
        foreach (string n in names)
        {
            Slider found = sliders.FirstOrDefault(s => s != null && s.name == n);
            if (found != null) return found;
        }
        return null;
    }

    private static Sprite LoadSingleOrBestSprite(string assetPath)
    {
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;
        return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
    }

    private static Sprite LoadSubSprite(string assetPath, string subSpriteName)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        Sprite exact = assets.OfType<Sprite>().FirstOrDefault(s => s.name == subSpriteName);
        if (exact != null) return exact;
        return assets.OfType<Sprite>().OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
    }

    private static Slider EnsureProgressBar(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject barGo = FindOrCreateUIObject(name, parent);
        RectTransform barRt = EnsureRect(barGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Slider slider = EnsureComponent<Slider>(barGo);

        GameObject bgGo = FindOrCreateUIObject("Background", barRt);
        EnsureStretchFull(bgGo);
        Image bgImg = EnsureComponent<Image>(bgGo);
        Undo.RecordObject(bgImg, "Configure loading bar background");
        bgImg.color = new Color(0.22f, 0.22f, 0.22f, 1f);

        GameObject fillAreaGo = FindOrCreateUIObject("Fill Area", barRt);
        RectTransform fillAreaRt = EnsureStretchFull(fillAreaGo, 4f, 4f, 4f, 4f);

        GameObject fillGo = FindOrCreateUIObject("Fill", fillAreaRt);
        RectTransform fillRt = EnsureStretchFull(fillGo);
        Image fillImg = EnsureComponent<Image>(fillGo);
        Undo.RecordObject(fillImg, "Configure loading bar fill");
        fillImg.color = new Color(0.25f, 0.72f, 0.35f, 1f);

        Undo.RecordObject(slider, "Configure loading slider");
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fillRt;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        return slider;
    }

    private static T FindObjectInScene<T>(Scene scene, string objectName) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (T comp in root.GetComponentsInChildren<T>(true))
            {
                if (comp.gameObject.name == objectName)
                    return comp;
            }
        }
        return null;
    }

    private static T FindAnyInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T comp = root.GetComponentInChildren<T>(true);
            if (comp != null)
                return comp;
        }
        return null;
    }

    private static TMP_FontAsset ResolveMainMenuFont(Canvas canvas)
    {
        foreach (TextMeshProUGUI tmp in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp.font != null)
                return tmp.font;
        }
        return TMP_Settings.defaultFontAsset;
    }

    private static GameObject FindOrCreateUIObject(string name, Transform parent)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.gameObject;

        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        Undo.SetTransformParent(go.transform, parent, "Parent " + name);
        go.layer = parent.gameObject.layer;
        return go;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null)
            comp = Undo.AddComponent<T>(go);
        return comp;
    }

    private static RectTransform EnsureStretchFull(GameObject go, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        var rt = EnsureComponent<RectTransform>(go);
        Undo.RecordObject(rt, "Stretch RectTransform");
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        rt.localScale = Vector3.one;
        return rt;
    }

    private static RectTransform EnsureRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var rt = EnsureComponent<RectTransform>(go);
        Undo.RecordObject(rt, "Configure RectTransform");
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        rt.localScale = Vector3.one;
        return rt;
    }

    private static void ConfigureTmp(
        TextMeshProUGUI tmp,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        TMP_FontAsset font,
        FontStyles style)
    {
        Undo.RecordObject(tmp, "Configure TMP text");
        if (font != null)
            tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
    }

    private static Button EnsureTextOnlyButton(
        string name,
        Transform parent,
        Vector2 anchoredPos,
        Vector2 size,
        string label,
        float fontSize,
        Color textColor,
        TMP_FontAsset fallbackFont)
    {
        GameObject go = FindOrCreateUIObject(name, parent);
        RectTransform rt = EnsureRect(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size);
        Image img = EnsureComponent<Image>(go);
        Undo.RecordObject(img, "Configure text-only button hit area");
        img.sprite = null;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;

        Button btn = EnsureComponent<Button>(go);
        Undo.RecordObject(btn, "Configure text-only button");
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;

        GameObject labelGo = FindOrCreateUIObject("Text (TMP)", rt);
        EnsureStretchFull(labelGo, 4f, 4f, 2f, 2f);
        TextMeshProUGUI tmp = EnsureComponent<TextMeshProUGUI>(labelGo);
        TMP_FontAsset fontToUse = tmp.font != null ? tmp.font : fallbackFont;
        ConfigureTmp(tmp, label, fontSize, textColor, TextAlignmentOptions.Center, fontToUse, FontStyles.Bold);

        MenuButtonSFX sfx = EnsureComponent<MenuButtonSFX>(go);
        sfx.RefreshVisualSetup(true);

        return btn;
    }

    private static Button EnsureStyledButton(
        string name,
        Transform parent,
        Vector2 anchoredPos,
        Vector2 size,
        string label,
        Color bgColor,
        TMP_FontAsset font)
    {
        GameObject go = FindOrCreateUIObject(name, parent);
        RectTransform rt = EnsureRect(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size);
        Image img = EnsureComponent<Image>(go);
        Undo.RecordObject(img, "Configure button image");
        img.color = bgColor;

        Button btn = EnsureComponent<Button>(go);
        Undo.RecordObject(btn, "Configure button");
        btn.targetGraphic = img;

        GameObject labelGo = FindOrCreateUIObject("Text (TMP)", rt);
        EnsureStretchFull(labelGo, 8f, 8f, 4f, 4f);
        TextMeshProUGUI tmp = EnsureComponent<TextMeshProUGUI>(labelGo);
        ConfigureTmp(tmp, label, 24f, Color.white, TextAlignmentOptions.Center, font, FontStyles.Bold);

        return btn;
    }
}
