using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility untuk membangun Panel_BukaWarung dan Panel_Loading di MainMenu.unity
/// menggunakan sub-sprite hasil slice milik user tanpa mengubah .meta atau UI lama.
/// </summary>
public static class WarungMainMenuPopupEditor
{
    private const string BukaWarungTexturePath =
        "Assets/_WarungSimulator/Art/Sprites/MainMenu/Pop up - Buka Toko/Pop Up Menu_Buka Warung_Tanpa Nama.png";

    private const string BukaWarungSubSpriteName = "Pop Up Menu_Buka Warung_Tanpa Nama_0";

    [MenuItem("Warung Simulator/MainMenu/Setup Popup Buka Warung & Loading")]
    public static void SetupPopupBukaWarungAndLoading()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[MAINMENU SETUP] Keluar dari Play Mode terlebih dahulu.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.name, "MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[MAINMENU SETUP] Buka scene MainMenu.unity terlebih dahulu. Scene aktif: " + scene.name);
            return;
        }

        Canvas canvas = FindObjectInScene<Canvas>(scene, "Canvas_MainMenu");
        MainMenuUI menuUI = FindAnyInScene<MainMenuUI>(scene);
        if (canvas == null || menuUI == null)
        {
            Debug.LogError("[MAINMENU SETUP] Canvas_MainMenu atau MainMenuUI tidak ditemukan di scene MainMenu.");
            return;
        }

        Sprite bukuNotaSprite = LoadSubSprite(BukaWarungTexturePath, BukaWarungSubSpriteName);
        if (bukuNotaSprite == null)
        {
            Debug.LogError("[MAINMENU SETUP] Sub-sprite Buku Nota tidak ditemukan di: " + BukaWarungTexturePath);
            return;
        }

        if (!EditorUtility.DisplayDialog(
            "Setup Popup Buka Warung & Loading",
            "Buat atau perbarui Panel_BukaWarung (Input Nama Warung, Validasi, Konfirmasi, Kembali, Konfirmasi Timpa Save) dan Panel_Loading pada Canvas_MainMenu?\n\n" +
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
            // 1. Panel_BukaWarung
            GameObject panelGo = FindOrCreateUIObject("Panel_BukaWarung", canvas.transform);
            RectTransform panelRt = EnsureStretchFull(panelGo);
            Image backdrop = EnsureComponent<Image>(panelGo);
            Undo.RecordObject(backdrop, "Configure BukaWarung backdrop");
            backdrop.sprite = null;
            backdrop.color = new Color(0f, 0f, 0f, 0.65f);
            backdrop.raycastTarget = true;

            // 2. IMG_BukuNota (rasio asli sub-sprite 1528x2124 -> 540x750)
            GameObject notaGo = FindOrCreateUIObject("IMG_BukuNota", panelRt);
            RectTransform notaRt = EnsureRect(notaGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 35f), new Vector2(540f, 750f));
            Image notaImg = EnsureComponent<Image>(notaGo);
            Undo.RecordObject(notaImg, "Configure Buku Nota sprite");
            notaImg.sprite = bukuNotaSprite;
            notaImg.preserveAspect = true;
            notaImg.color = Color.white;
            notaImg.raycastTarget = true;

            // 3. Input_NamaWarung tepat di area kotak putih bergaris Buku Nota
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

            // 4. TXT_ErrorNamaWarung
            GameObject errorGo = FindOrCreateUIObject("TXT_ErrorNamaWarung", panelRt);
            EnsureRect(errorGo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -368f), new Vector2(540f, 38f));
            TextMeshProUGUI errorTmp = EnsureComponent<TextMeshProUGUI>(errorGo);
            ConfigureTmp(errorTmp, string.Empty, 22f, new Color(1f, 0.35f, 0.35f, 1f),
                TextAlignmentOptions.Center, sharedFont, FontStyles.Bold);
            errorGo.SetActive(false);

            // 5. Tombol Konfirmasi & Kembali di bawah Buku Nota
            Button btnKonfirmasi = EnsureStyledButton(
                "BTN_KonfirmasiBukaWarung", panelRt, new Vector2(130f, -430f), new Vector2(230f, 62f),
                "Buka Warung", new Color(0.18f, 0.52f, 0.24f, 1f), sharedFont);

            Button btnKembali = EnsureStyledButton(
                "BTN_KembaliBukaWarung", panelRt, new Vector2(-130f, -430f), new Vector2(210f, 62f),
                "Kembali", new Color(0.45f, 0.28f, 0.20f, 1f), sharedFont);

            // 6. Panel_OverwriteConfirm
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

            // 7. Panel_Loading (Loading Screen Async menuju MainScene)
            GameObject loadingGo = FindOrCreateUIObject("Panel_Loading", canvas.transform);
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
            TextMeshProUGUI statusTmp = EnsureComponent<TextMeshProUGUI>(statusGo);
            ConfigureTmp(statusTmp, "Membuka Warung... 0%", 24f, new Color(0.9f, 0.9f, 0.9f, 1f),
                TextAlignmentOptions.Center, sharedFont, FontStyles.Normal);

            Slider progressSlider = EnsureProgressBar("ProgressBar_Loading", loadingGo.transform,
                new Vector2(0f, -15f), new Vector2(640f, 28f));

            loadingGo.SetActive(false);

            // 8. Hubungkan referensi ke MainMenuUI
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

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[MAINMENU SETUP] Panel_BukaWarung & Panel_Loading berhasil dibuat. Uji di Play Mode lalu simpan MainMenu.unity.");
        }
        finally
        {
            Undo.CollapseUndoOperations(undoGroup);
        }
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
