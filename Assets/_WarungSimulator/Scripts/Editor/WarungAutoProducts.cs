using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only: works on scene instances, never edits source prefab assets.
public static class WarungAutoProducts
{
    private const string AssetFolder = "Assets/_WarungSimulator/ScriptableObjects/AutoProducts";
    private const string IconFolder = AssetFolder + "/Icons";
    private static readonly HashSet<string> Categories = new HashSet<string> {
        "Prefab_Mie", "Prefab_Chiki", "Prefab_Susu_Kaleng", "Prefab_Sosis",
        "Prefab_Minuman", "Prefab_Biskuit", "Prefab_EsKrim", "Prefab_Pokok",
        "Prefab_Kebersihan", "Prefab_Sachet"
    };
    private sealed class Batch
    {
        public Transform group;
        public string id, name;
        public List<MeshFilter> units = new List<MeshFilter>();
    }
    private static Transform Find(Scene scene, string name)
    {
        return scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(x => x.name == name);
    }
    private static string Slug(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
    private static string Nice(string s) => Regex.Replace(s.Replace('_', ' ').Replace('.', ' '), @"\s+", " ").Trim();
    private static List<Batch> Scan(Transform root)
    {
        var batches = new List<Batch>();
        foreach (Transform category in root)
        {
            if (!Categories.Contains(category.name)) continue;
            foreach (Transform group in category)
            {
                // Only direct, separate product meshes. No rope, labels, shelves or doors.
                var units = new List<MeshFilter>();
                foreach (Transform child in group)
                {
                    var filter = child.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null && child.GetComponent<MeshRenderer>() != null &&
                        child.childCount == 0 && child.gameObject.activeSelf &&
                        filter.sharedMesh.bounds.size.sqrMagnitude > 0.0000000001f)
                        units.Add(filter);
                }
                // Sachet models may contain different package designs in one group.
                var variants = units.GroupBy(u => category.name == "Prefab_Sachet" ? MeshKey(u.sharedMesh) : "group").ToList();
                int variant = 0;
                foreach (var v in variants)
                {
                    variant++;
                    string suffix = variants.Count > 1 ? "_" + v.Key : "";
                    batches.Add(new Batch { group = group,
                        id = Slug(category.name + "_" + group.name + suffix),
                        name = Nice(group.name) + (variants.Count > 1 ? " - " + Nice(v.First().name) : ""),
                        units = v.ToList() });
                }
            }
        }
        return batches;
    }
    private static string MeshKey(Mesh mesh)
    {
        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long id))
            return guid + "_" + id.ToString().Replace('-', 'n');
        return Slug(mesh.name);
    }
    private static List<Batch> GetBatches(out Scene scene, out Transform root)
    {
        scene = SceneManager.GetActiveScene();
        root = Find(scene, "Environment_3D");
        if (EditorApplication.isPlayingOrWillChangePlaymode || root == null || !scene.IsValid())
        {
            Debug.LogError("[AUTO PRODUCTS] Buka MainScene dalam Edit Mode. Environment_3D wajib tersedia.");
            return null;
        }
        return Scan(root);
    }
    [MenuItem("Warung Simulator/Products/1 - Preview scan (no changes)")]
    public static void PreviewScan()
    {
        var batches = GetBatches(out _, out _);
        if (batches == null) return;
        Debug.Log("[AUTO PRODUCTS] " + batches.Count + " varian; " + batches.Sum(x => x.units.Count) + " unit.\n" +
            string.Join("\n", batches.Select(b => b.name + ": " + b.units.Count + " unit")));
    }
    [MenuItem("Warung Simulator/Products/2 - Setup all products and inventory")]
    public static void Setup()
    {
        var batches = GetBatches(out Scene scene, out _);
        if (batches == null || batches.Count == 0) return;
        var player = Find(scene, "PlayerRoot");
        var controller = player != null ? player.GetComponent<FirstPersonController>() : null;
        var interaction = player != null ? player.GetComponent<PlayerInteraction>() : null;
        var panel = Find(scene, "InventoryPanel");
        var feedback = Find(scene, "FeedbackText");
        var managers = Find(scene, "_MANAGERS");
        var icons = new List<Image>();
        if (panel != null)
            for (int i = 1; i <= 5; i++)
            {
                Transform icon = panel.Find("Slot_" + i.ToString("00") + "/ItemIcon");
                icons.Add(icon != null ? icon.GetComponent<Image>() : null);
            }
        if (controller == null || interaction == null || managers == null || panel == null || feedback == null ||
            feedback.GetComponent<TMP_Text>() == null || icons.Count != 5 || icons.Any(x => x == null))
        {
            Debug.LogError("[AUTO PRODUCTS] Referensi PlayerRoot, PlayerInteraction, _MANAGERS, FeedbackText atau 5 ItemIcon belum lengkap. Tidak ada perubahan.");
            return;
        }
        int shelfLayer = LayerMask.NameToLayer("ShelfBody");
        if (shelfLayer < 0)
        {
            Debug.LogError("[AUTO PRODUCTS] Layer ShelfBody belum tersedia. Buat seperti tahap Raycast sebelumnya.");
            return;
        }
        if (!EditorUtility.DisplayDialog("Warung Simulator", "Siapkan " + batches.Sum(x => x.units.Count) + " produk dan " + batches.Count + " varian?\nScene berubah; prefab sumber tidak diubah. Ikon dan ItemData dibuat sebagai aset baru. Harga baru sementara 3000 (mie 2500).", "Setup", "Batal")) return;
        Directory.CreateDirectory(IconFolder);
        AssetDatabase.Refresh();
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Warung auto products");
        int count = 0, missingIcons = 0;
        try
        {
            InventoryManager inventory = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<InventoryManager>(true)).FirstOrDefault();
            if (inventory == null)
            {
                var go = new GameObject("InventoryManager");
                Undo.RegisterCreatedObjectUndo(go, "Create inventory");
                Undo.SetTransformParent(go.transform, managers, "Parent inventory");
                inventory = Undo.AddComponent<InventoryManager>(go);
            }
            Undo.RecordObject(inventory, "Configure inventory");
            var invSO = new SerializedObject(inventory);
            invSO.FindProperty("capacity").intValue = 5;
            invSO.FindProperty("playerController").objectReferenceValue = controller;
            invSO.ApplyModifiedProperties();
            Record(inventory);
            var ui = panel.GetComponent<InventoryUI>() ?? Undo.AddComponent<InventoryUI>(panel.gameObject);
            Undo.RecordObject(ui, "Configure UI");
            var uiSO = new SerializedObject(ui);
            uiSO.FindProperty("inventory").objectReferenceValue = inventory;
            uiSO.FindProperty("feedbackText").objectReferenceValue = feedback.GetComponent<TMP_Text>();
            var array = uiSO.FindProperty("slotIcons"); array.arraySize = 5;
            for (int i = 0; i < 5; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = icons[i];
            uiSO.ApplyModifiedProperties(); Record(ui);
            var interactionSO = new SerializedObject(interaction);
            var mask = interactionSO.FindProperty("interactionMask");
            Undo.RecordObject(interaction, "Configure raycast mask");
            mask.intValue = (mask.intValue | 1) & ~(1 << shelfLayer);
            interactionSO.ApplyModifiedProperties(); Record(interaction);
            for (int i = 0; i < batches.Count; i++)
            {
                Batch batch = batches[i];
                EditorUtility.DisplayProgressBar("Warung Products", batch.name, (float)i / batches.Count);
                string assetPath = AssetFolder + "/" + batch.id + ".asset";
                ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<ItemData>();
                    data.itemID = batch.id; data.itemName = batch.name;
                    data.price = batch.id.StartsWith("prefab_mie_") ? 2500 : 3000;
                    data.unlockedByDefault = true;
                    AssetDatabase.CreateAsset(data, assetPath);
                }
                if (data.itemIcon == null)
                {
                    try { data.itemIcon = MakeIcon(batch.units[0], player.position, IconFolder + "/" + batch.id + ".png"); }
                    catch (Exception ex) { Debug.LogWarning("[AUTO PRODUCTS] Ikon " + batch.name + ": " + ex.Message); }
                    EditorUtility.SetDirty(data);
                }
                if (data.itemIcon == null) missingIcons++;
                // A product grouping collider is not a wall or door. Keep its physical collision.
                if (batch.group.GetComponent<BoxCollider>() != null && batch.group.gameObject.layer != shelfLayer)
                {
                    Undo.RecordObject(batch.group.gameObject, "Layer product group");
                    batch.group.gameObject.layer = shelfLayer; Record(batch.group.gameObject);
                }
                foreach (MeshFilter unit in batch.units)
                {
                    var go = unit.gameObject;
                    Undo.RecordObject(go, "Layer product unit"); go.layer = 0; Record(go);
                    var box = go.GetComponent<BoxCollider>();
                    if (box == null) box = Undo.AddComponent<BoxCollider>(go);
                    Undo.RecordObject(box, "Configure product trigger");
                    Bounds b = unit.sharedMesh.bounds;
                    // Preserve an already working trigger (e.g. the original Mie (1)).
                    if (!box.isTrigger || box.size.x <= 0 || box.size.y <= 0 || box.size.z <= 0)
                    {
                        box.center = b.center;
                        box.size = new Vector3(Mathf.Max(b.size.x, 0.001f), Mathf.Max(b.size.y, 0.001f), Mathf.Max(b.size.z, 0.001f));
                    }
                    box.isTrigger = true; box.enabled = true; Record(box);
                    var shelf = go.GetComponent<ShelfInteractable>() ?? Undo.AddComponent<ShelfInteractable>(go);
                    Undo.RecordObject(shelf, "Configure product data");
                    var so = new SerializedObject(shelf);
                    so.FindProperty("itemData").objectReferenceValue = data;
                    // Do not reset manually locked items when rerun.
                    so.ApplyModifiedProperties(); Record(shelf);
                    count++;
                }
            }
            if (Physics.GetIgnoreLayerCollision(player.gameObject.layer, shelfLayer))
                Debug.LogWarning("[AUTO PRODUCTS] Physics matrix: Player dan ShelfBody tidak bertabrakan. Periksa pengaturan Physics.");
            Debug.Log($"[AUTO PRODUCTS] Selesai: {count} unit, {batches.Count} varian; ikon belum tersedia: {missingIcons}. Uji Play Mode, lalu simpan scene.");
        }
        catch (Exception ex) { Debug.LogException(ex); Debug.LogWarning("[AUTO PRODUCTS] Setup berhenti. Review hasil parsial; Undo tersedia untuk scene. Aset yang dibuat tetap ada."); }
        finally
        {
            EditorUtility.ClearProgressBar(); Undo.CollapseUndoOperations(undoGroup);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
        }
    }
    private static void Record(UnityEngine.Object obj)
    {
        EditorUtility.SetDirty(obj);
        if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    private static Sprite MakeIcon(MeshFilter unit, Vector3 viewer, string path)
    {
        var renderer = unit.GetComponent<MeshRenderer>();
        var materials = renderer.sharedMaterials;
        Bounds bounds = renderer.bounds;
        if (materials.Length == 0 || bounds.size.sqrMagnitude < 0.00000001f) return null;
        var preview = new PreviewRenderUtility();
        Texture2D tex = null;
        bool begun = false;
        try
        {
            preview.BeginStaticPreview(new Rect(0, 0, 256, 256)); begun = true;
            var camera = preview.camera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.95f, 0.95f, 0.95f, 1);
            camera.orthographic = true;
            float scale = 1f / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            Vector3 dir = viewer - bounds.center; dir.y = 0;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            dir.Normalize();
            // Flat packages: face the broad side closest to the player, not the edge.
            if (bounds.size.x < bounds.size.z * 0.55f) dir = Vector3.right * (dir.x < 0 ? -1 : 1);
            else if (bounds.size.z < bounds.size.x * 0.55f) dir = Vector3.forward * (dir.z < 0 ? -1 : 1);
            dir = (dir + Vector3.up * 0.12f).normalized;
            camera.transform.position = dir * 3f;
            camera.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
            camera.nearClipPlane = 0.01f; camera.farClipPlane = 10f;
            camera.orthographicSize = bounds.extents.magnitude * scale * 1.12f;
            preview.ambientColor = Color.white * 0.65f;
            preview.lights[0].intensity = 1.3f;
            preview.lights[0].transform.rotation = Quaternion.LookRotation(-dir + Vector3.down * 0.6f);
            preview.lights[1].intensity = 0.8f;
            Matrix4x4 matrix = Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-bounds.center) * unit.transform.localToWorldMatrix;
            for (int i = 0; i < unit.sharedMesh.subMeshCount; i++)
            {
                var mat = materials[Mathf.Min(i, materials.Length - 1)];
                if (mat != null) preview.DrawMesh(unit.sharedMesh, matrix, mat, i);
            }
            preview.Render(true, false);
            tex = preview.EndStaticPreview(); begun = false;
            // Reject a fully blank preview rather than silently saving a wrong icon.
            Color32[] pixels = tex.GetPixels32();
            var first = pixels[0];
            if (!pixels.Any(p => Mathf.Abs(p.r - first.r) + Mathf.Abs(p.g - first.g) + Mathf.Abs(p.b - first.b) > 15)) return null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        finally
        {
            if (begun) { try { var t = preview.EndStaticPreview(); if (t != null) UnityEngine.Object.DestroyImmediate(t); } catch { } }
            if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            preview.Cleanup();
        }
    }

    // Additional tools: explicit approval for physical colliders, plus prefab units.
    private static bool PatchContext(out Scene scene, out Transform environment, out PlayerInteraction interaction, out int layer)
    {
        scene = SceneManager.GetActiveScene();
        environment = Find(scene, "Environment_3D");
        var player = Find(scene, "PlayerRoot");
        interaction = player != null ? player.GetComponent<PlayerInteraction>() : null;
        layer = LayerMask.NameToLayer("ShelfBody");
        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || environment == null || interaction == null || layer < 0)
        {
            Debug.LogError("[RAYCAST PATCH] Buka MainScene di Edit Mode; pastikan ShelfBody dan PlayerInteraction tersedia.");
            return false;
        }
        return true;
    }
    private static void PatchMask(PlayerInteraction interaction, int layer)
    {
        Undo.RecordObject(interaction, "Patch interaction mask");
        var so = new SerializedObject(interaction);
        var mask = so.FindProperty("interactionMask");
        mask.intValue = (mask.intValue | 1) & ~(1 << layer);
        so.ApplyModifiedProperties(); Record(interaction);
    }
    private static void PatchLayer(GameObject go, int layer)
    {
        Undo.RecordObject(go, "Set product collider layer");
        go.layer = layer; Record(go);
    }
    [MenuItem("Warung Simulator/Products/3 - Select reported rack blockers")]
    private static void SelectBlockers()
    {
        if (!PatchContext(out Scene scene, out _, out _, out _)) return;
        var root = Find(scene, "Environment_Colliders");
        if (root == null) { Debug.LogWarning("Environment_Colliders tidak ditemukan."); return; }
        var names = new HashSet<string> { "ColliderObject (2)", "ColliderObject (3)", "ColliderObject (6)", "ColliderObject (7)" };
        Selection.objects = root.Cast<Transform>().Where(t => names.Contains(t.name) && t.GetComponent<BoxCollider>() != null).Select(t => (UnityEngine.Object)t.gameObject).ToArray();
        Debug.Log("[RAYCAST PATCH] Kandidat dipilih: " + string.Join(", ", Selection.gameObjects.Select(g => g.name)) + ". Pastikan hanya badan rak/kelompok produk. Deselect objek yang bukan rak sebelum langkah 4.");
    }
    [MenuItem("Warung Simulator/Products/4 - Apply ShelfBody to selected rack colliders")]
    private static void ApplySelectedBlockers()
    {
        if (!PatchContext(out Scene scene, out _, out var interaction, out int layer)) return;
        var root = Find(scene, "Environment_Colliders");
        if (root == null) return;
        var selected = Selection.gameObjects.Where(g => g.scene == scene && g.transform.parent == root && Regex.IsMatch(g.name, @"^(ColliderObject \(\d+\)|ColliderRakMie)$") && g.GetComponent<BoxCollider>() != null && g.GetComponents<Component>().All(c => c is Transform || c is BoxCollider)).ToArray();
        if (selected.Length == 0) { Debug.LogWarning("[RAYCAST PATCH] Pilih collider badan rak di Environment_Colliders."); return; }
        if (!EditorUtility.DisplayDialog("Konfirmasi collider rak", "Hanya lanjut jika SEMUA objek ini badan rak/kelompok produk, bukan dinding/pintu/lantai:\n" + string.Join("\n", selected.Select(g => g.name)) + "\nCollider tetap aktif, hanya layer berubah.", "Terapkan", "Batal")) return;
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
        foreach (var go in selected) PatchLayer(go, layer);
        PatchMask(interaction, layer);
        Undo.CollapseUndoOperations(group); EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[RAYCAST PATCH] ShelfBody diterapkan pada " + selected.Length + " collider rak. Uji pergerakan dan raycast.");
        if (Physics.GetIgnoreLayerCollision(interaction.gameObject.layer, layer)) Debug.LogWarning("[RAYCAST PATCH] Periksa Physics collision matrix Player/ShelfBody.");
    }
    [MenuItem("Warung Simulator/Products/5 - Setup Galon and Gas prefab units")]
    private static void SetupExtraUnits()
    {
        if (!PatchContext(out Scene scene, out var environment, out var interaction, out int layer)) return;
        var roots = environment.Cast<Transform>().Where(t => t.name == "Prefab_Galon" || t.name == "Prefab_Gas").ToArray();
        if (roots.Length == 0) { Debug.LogWarning("[RAYCAST PATCH] Parent Galon/Gas tidak ditemukan."); return; }
        if (!EditorUtility.DisplayDialog("Setup Galon dan Gas", "Setiap child langsung yang memiliki mesh produk aktif akan menjadi satu unit inventory. Pastikan child tersebut adalah satu produk utuh. Collider parent tetap aktif.\n" + string.Join("\n", roots.Select(t => t.name + ": " + t.childCount + " child")), "Setup", "Batal")) return;
        Directory.CreateDirectory(IconFolder); AssetDatabase.Refresh();
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); int count = 0;
        try
        {
            foreach (var root in roots)
            {
                string id = Slug(root.name); string name = root.name == "Prefab_Galon" ? "Galon" : "Gas";
                var units = root.Cast<Transform>().Where(t => t.gameObject.activeInHierarchy && t.GetComponentsInChildren<MeshFilter>(false).Any(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null && f.GetComponent<MeshRenderer>().enabled)).ToArray();
                Debug.Log("[RAYCAST V3] " + root.name + ": " + units.Length + "/" + root.childCount + " child memiliki mesh produk aktif. Kandidat: " + string.Join(", ", units.Select(t => t.name)), root);
                if (units.Length == 0) { Debug.LogWarning("[RAYCAST PATCH] Tidak ada unit mesh valid: " + root.name, root); continue; }
                string path = AssetFolder + "/" + id + ".asset";
                var data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (data == null) { data = ScriptableObject.CreateInstance<ItemData>(); data.itemID = id; data.itemName = name; data.price = 3000; data.unlockedByDefault = true; AssetDatabase.CreateAsset(data, path); }
                if (data.itemIcon == null)
                {
                    try { data.itemIcon = MakePrefabIcon(units[0], interaction.transform.position, IconFolder + "/" + id + ".png"); EditorUtility.SetDirty(data); }
                    catch (Exception e) { Debug.LogWarning("[RAYCAST PATCH] Ikon " + name + ": " + e.Message); }
                }
                int added = 0;
                foreach (var unit in units)
                {
                    if (unit.GetComponentsInChildren<ShelfInteractable>(true).Any(s => s.transform != unit)) { Debug.LogWarning("[RAYCAST PATCH] Ada interaksi child, dilewati: " + unit.name, unit); continue; }
                    var filters = unit.GetComponentsInChildren<MeshFilter>(false).Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null).ToArray();
                    Bounds local = new Bounds(); bool first = true;
                    foreach (var f in filters)
                    {
                        var b = f.sharedMesh.bounds;
                        Matrix4x4 m = unit.worldToLocalMatrix * f.transform.localToWorldMatrix;
                        for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
                        { Vector3 p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x,y,z))); if (first) { local = new Bounds(p, Vector3.zero); first = false; } else local.Encapsulate(p); }
                    }
                    if (first || local.size.sqrMagnitude < 0.00000001f) continue;
                    PatchLayer(unit.gameObject, 0);
                    var box = unit.GetComponents<BoxCollider>().FirstOrDefault(b => b.isTrigger) ?? Undo.AddComponent<BoxCollider>(unit.gameObject);
                    Undo.RecordObject(box, "Set prefab interaction trigger"); box.center = local.center; box.size = new Vector3(Mathf.Max(local.size.x, .001f), Mathf.Max(local.size.y, .001f), Mathf.Max(local.size.z, .001f)); box.isTrigger = true; box.enabled = true; Record(box);
                    var shelf = unit.GetComponent<ShelfInteractable>() ?? Undo.AddComponent<ShelfInteractable>(unit.gameObject);
                    Undo.RecordObject(shelf, "Assign product data"); var so = new SerializedObject(shelf); so.FindProperty("itemData").objectReferenceValue = data; so.ApplyModifiedProperties(); Record(shelf); added++; count++;
                }
                if (added == units.Length && units.Length == root.childCount && root.GetComponent<BoxCollider>() != null && root.GetComponent<ShelfInteractable>() == null)
                {
                    PatchLayer(root.gameObject, layer);
                    Debug.Log("[RAYCAST V3] " + root.name + " => ShelfBody; " + added + " unit siap.", root);
                }
                else Debug.LogWarning("[RAYCAST PATCH] Parent tidak diubah karena ada child yang belum dikonfigurasi: " + root.name, root);
                Debug.Log("[RAYCAST PATCH] " + name + ": " + added + " unit; ikon: " + (data.itemIcon != null ? "OK" : "belum tersedia"));
            }
            PatchMask(interaction, layer);
        }
        catch (Exception e) { Debug.LogException(e); }
        finally { Undo.CollapseUndoOperations(group); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); }
        Debug.Log("[RAYCAST PATCH] Total unit tambahan dikonfigurasi: " + count);
        var finalMask = new SerializedObject(interaction).FindProperty("interactionMask").intValue;
        Debug.Log("[RAYCAST V3] ShelfBody diabaikan oleh raycast: " + ((finalMask & (1 << layer)) == 0) + "; Default aktif: " + ((finalMask & 1) != 0));
    }
    private static Sprite MakePrefabIcon(Transform unit, Vector3 viewer, string path)
    {
        var filters = unit.GetComponentsInChildren<MeshFilter>(false).Where(f => f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null).ToArray();
        if (filters.Length == 0) return null;
        Bounds bounds = filters[0].GetComponent<MeshRenderer>().bounds;
        foreach (var f in filters) bounds.Encapsulate(f.GetComponent<MeshRenderer>().bounds);
        float max = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)); if (max < .00001f) return null;
        var preview = new PreviewRenderUtility(); Texture2D tex = null; bool begun = false;
        try
        {
            preview.BeginStaticPreview(new Rect(0,0,256,256)); begun = true;
            var camera = preview.camera; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.95f,.95f,.95f,1); camera.orthographic = true; camera.orthographicSize = bounds.extents.magnitude / max * 1.12f;
            Vector3 dir = viewer - bounds.center; dir.y = 0; if (dir.sqrMagnitude < .001f) dir = Vector3.forward; dir = (dir.normalized + Vector3.up * .12f).normalized;
            camera.transform.position = dir * 3; camera.transform.rotation = Quaternion.LookRotation(-dir); camera.nearClipPlane = .01f; camera.farClipPlane = 10;
            preview.ambientColor = Color.white * .65f; preview.lights[0].intensity = 1.3f; preview.lights[1].intensity = .8f;
            foreach (var f in filters)
            {
                var mats = f.GetComponent<MeshRenderer>().sharedMaterials; if (mats.Length == 0) continue;
                var matrix = Matrix4x4.Scale(Vector3.one / max) * Matrix4x4.Translate(-bounds.center) * f.transform.localToWorldMatrix;
                for (int i=0;i<f.sharedMesh.subMeshCount;i++) { var mat = mats[Mathf.Min(i,mats.Length-1)]; if (mat != null) preview.DrawMesh(f.sharedMesh,matrix,mat,i); }
            }
            preview.Render(true,false); tex = preview.EndStaticPreview(); begun = false;
            var pixels = tex.GetPixels32(); if (pixels.Length == 0) return null; var p = pixels[0]; if (!pixels.Any(c => Mathf.Abs(c.r-p.r)+Mathf.Abs(c.g-p.g)+Mathf.Abs(c.b-p.b)>15)) return null;
            File.WriteAllBytes(path,tex.EncodeToPNG()); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter; if (importer == null) return null; importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.mipmapEnabled = false; importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        finally { if (begun) { try { var t = preview.EndStaticPreview(); if (t != null) UnityEngine.Object.DestroyImmediate(t); } catch {} } if (tex != null) UnityEngine.Object.DestroyImmediate(tex); preview.Cleanup(); }
    }


[MenuItem("Warung Simulator/Products/7 - Setup Selected Eggs")]
public static void SetupSelectedEggs()
{
    SetupSelectedFood("telur", "Telur", 3000);
}

[MenuItem("Warung Simulator/Products/8 - Setup Selected Rice")]
public static void SetupSelectedRice()
{
    SetupSelectedFood("beras", "Beras", 3000);
}

private static void SetupSelectedFood(
    string id,
    string itemName,
    int price)
{
    if (EditorApplication.isPlayingOrWillChangePlaymode)
    {
        Debug.LogWarning("Keluar dari Play Mode dahulu.");
        return;
    }

    Scene scene = SceneManager.GetActiveScene();

    Transform rack = Find(scene, "Rak_Beras_Telur");

    if (rack == null)
    {
        Debug.LogError(
            "[AUTO FOOD] Rak_Beras_Telur tidak ditemukan."
        );
        return;
    }

    var selected = Selection.gameObjects
        .Distinct()
        .ToArray();

    if (selected.Length == 0)
    {
        Debug.LogWarning(
            "[AUTO FOOD] Pilih objek produk di Hierarchy."
        );
        return;
    }

    // Validasi agar badan rak tidak ikut dijadikan produk.
    foreach (GameObject go in selected)
    {
        if (go.scene != scene ||
            go.transform == rack ||
            !go.transform.IsChildOf(rack) ||
            go.transform.childCount != 0 ||
            go.GetComponent<MeshFilter>() == null ||
            go.GetComponent<MeshFilter>().sharedMesh == null ||
            go.GetComponent<MeshRenderer>() == null)
        {
            Debug.LogError(
                "[AUTO FOOD] Pilihan bukan unit mesh produk: " +
                go.name, go
            );

            return;
        }
    }

    if (!EditorUtility.DisplayDialog(
        "Setup " + itemName,
        "Konfigurasi " + selected.Length +
        " objek sebagai produk " + itemName + "?\n" +
        "Pastikan pilihan tidak mencakup badan rak.",
        "Setup",
        "Batal"))
    {
        return;
    }

    Directory.CreateDirectory(IconFolder);
    AssetDatabase.Refresh();

    string assetPath =
        AssetFolder + "/item_" + id + ".asset";

    ItemData data =
        AssetDatabase.LoadAssetAtPath<ItemData>(
            assetPath
        );

    if (data == null)
    {
        data = ScriptableObject.CreateInstance<ItemData>();

        data.itemID = id;
        data.itemName = itemName;
        data.description = "Produk " + itemName;
        data.price = price;
        data.unlockedByDefault = true;

        AssetDatabase.CreateAsset(data, assetPath);
    }

    // Membuat ikon dari mesh dan material produk asli.
    if (data.itemIcon == null)
    {
        Transform player = Find(scene, "PlayerRoot");

        MeshFilter filter =
            selected[0].GetComponent<MeshFilter>();

        Vector3 viewer = player != null
            ? player.position
            : filter.transform.position + Vector3.forward;

        try
        {
            data.itemIcon = MakeIcon(
                filter,
                viewer,
                IconFolder + "/item_" + id + ".png"
            );
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "[AUTO FOOD] Gagal membuat ikon: " +
                e.Message
            );
        }

        EditorUtility.SetDirty(data);
    }

    Undo.IncrementCurrentGroup();

    int undoGroup = Undo.GetCurrentGroup();
    Undo.SetCurrentGroupName("Setup " + itemName);

    int count = 0;

    foreach (GameObject go in selected)
    {
        MeshFilter filter =
            go.GetComponent<MeshFilter>();

        Bounds bounds = filter.sharedMesh.bounds;

        if (bounds.size.sqrMagnitude <= 0f)
        {
            Debug.LogWarning(
                "[AUTO FOOD] Mesh bounds tidak valid: " +
                go.name, go
            );

            continue;
        }

        // Pastikan produk dapat dideteksi raycast.
        Undo.RecordObject(go, "Product layer");
        go.layer = 0;
        Record(go);

        // Cari trigger yang sudah tersedia.
        // Jangan mengubah collider fisik yang sudah ada.
        BoxCollider trigger =
            go.GetComponents<BoxCollider>()
            .FirstOrDefault(c => c.isTrigger);

        if (trigger == null)
        {
            trigger = Undo.AddComponent<BoxCollider>(go);
        }

        Undo.RecordObject(trigger, "Product trigger");

        trigger.center = bounds.center;

        trigger.size = new Vector3(
            Mathf.Max(bounds.size.x, 0.001f),
            Mathf.Max(bounds.size.y, 0.001f),
            Mathf.Max(bounds.size.z, 0.001f)
        );

        trigger.isTrigger = true;
        trigger.enabled = true;

        Record(trigger);

        ShelfInteractable shelf =
            go.GetComponent<ShelfInteractable>();

        if (shelf == null)
        {
            shelf = Undo.AddComponent<ShelfInteractable>(go);
        }

        Undo.RecordObject(shelf, "Product data");

        SerializedObject so = new SerializedObject(shelf);

        so.FindProperty("itemData")
            .objectReferenceValue = data;

        so.FindProperty("isAvailable")
            .boolValue = true;

        so.ApplyModifiedProperties();

        Record(shelf);

        count++;
    }

    Undo.CollapseUndoOperations(undoGroup);

    AssetDatabase.SaveAssets();

    EditorSceneManager.MarkSceneDirty(scene);

    Debug.Log(
        "[AUTO FOOD] Berhasil setup " +
        count + "/" + selected.Length +
        " unit " + itemName +
        ". Ikon: " +
        (data.itemIcon != null ? "tersedia" : "belum tersedia")
    );
}

}
