
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WarungProductTriggerRepair
{
    [MenuItem("Warung Simulator/Products/6 - Repair All Product Triggers")]
    public static void RepairAllTriggers()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[PRODUCT REPAIR] Keluar dari Play Mode terlebih dahulu."
            );

            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        ShelfInteractable[] products =
            scene.GetRootGameObjects()
                .SelectMany(root =>
                    root.GetComponentsInChildren<ShelfInteractable>(true))
                .ToArray();

        if (!EditorUtility.DisplayDialog(
            "Repair Product Triggers",
            "Periksa " + products.Length +
            " produk dan perbaiki trigger yang belum valid?",
            "Repair",
            "Batal"))
        {
            return;
        }

        int repaired = 0;
        int valid = 0;
        int failed = 0;
        int drinks = 0;
        int iceCream = 0;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        foreach (ShelfInteractable product in products)
        {
            if (product.Item == null)
            {
                Debug.LogWarning(
                    "[PRODUCT REPAIR] ItemData kosong: " +
                    product.name,
                    product
                );

                failed++;
                continue;
            }

            string category =
                GetCategory(product.transform);

            if (category == "Prefab_Minuman")
                drinks++;

            if (category == "Prefab_EsKrim")
                iceCream++;

            BoxCollider trigger =
                product.GetComponents<BoxCollider>()
                    .FirstOrDefault(c => c.isTrigger);

            if (trigger != null &&
                trigger.enabled &&
                trigger.size.x > 0f &&
                trigger.size.y > 0f &&
                trigger.size.z > 0f)
            {
                valid++;
                continue;
            }

            if (!TryGetMeshBounds(product, out Bounds bounds))
            {
                Debug.LogWarning(
                    "[PRODUCT REPAIR] Mesh tidak ditemukan: " +
                    product.name,
                    product
                );

                failed++;
                continue;
            }

            if (trigger == null)
            {
                trigger =
                    Undo.AddComponent<BoxCollider>(
                        product.gameObject
                    );
            }

            Undo.RecordObject(trigger, "Repair product trigger");

            trigger.center = bounds.center;

            trigger.size = new Vector3(
                Mathf.Max(bounds.size.x, 0.0001f),
                Mathf.Max(bounds.size.y, 0.0001f),
                Mathf.Max(bounds.size.z, 0.0001f)
            );

            trigger.isTrigger = true;
            trigger.enabled = true;

            EditorUtility.SetDirty(trigger);

            PrefabUtility.RecordPrefabInstancePropertyModifications(
                trigger
            );

            repaired++;
        }

        Undo.CollapseUndoOperations(undoGroup);

        if (repaired > 0)
            EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log(
            "[PRODUCT REPAIR] SELESAI\n" +
            "Total produk: " + products.Length + "\n" +
            "Trigger sudah valid: " + valid + "\n" +
            "Trigger diperbaiki: " + repaired + "\n" +
            "Produk gagal: " + failed + "\n" +
            "Produk minuman: " + drinks + "\n" +
            "Produk es krim: " + iceCream
        );
    }

    private static bool TryGetMeshBounds(
        ShelfInteractable product,
        out Bounds result)
    {
        result = new Bounds();

        bool found = false;

        MeshFilter[] filters =
            product.GetComponentsInChildren<MeshFilter>(true);

        foreach (MeshFilter filter in filters)
        {
            if (filter.sharedMesh == null ||
                filter.GetComponent<MeshRenderer>() == null)
            {
                continue;
            }

            if (filter.GetComponentInParent<ShelfInteractable>(true)
                != product)
            {
                continue;
            }

            Bounds meshBounds = filter.sharedMesh.bounds;

            Matrix4x4 matrix =
                product.transform.worldToLocalMatrix *
                filter.transform.localToWorldMatrix;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner =
                            meshBounds.center +
                            Vector3.Scale(
                                meshBounds.extents,
                                new Vector3(x, y, z)
                            );

                        Vector3 localPoint =
                            matrix.MultiplyPoint3x4(corner);

                        if (!found)
                        {
                            result = new Bounds(
                                localPoint,
                                Vector3.zero
                            );

                            found = true;
                        }
                        else
                        {
                            result.Encapsulate(localPoint);
                        }
                    }
                }
            }
        }

        return found && result.size.sqrMagnitude > 0f;
    }

    private static string GetCategory(Transform node)
    {
        while (node != null && node.parent != null)
        {
            if (node.parent.name == "Environment_3D" &&
                node.name.StartsWith("Prefab_"))
            {
                return node.name;
            }

            node = node.parent;
        }

        return "";
    }
}
