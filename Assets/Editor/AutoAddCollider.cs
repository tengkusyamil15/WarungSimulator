using UnityEditor;
using UnityEngine;

public class AutoAddCollider : EditorWindow
{
    public enum ColliderType { Box, Capsule }

    private ColliderType colliderType = ColliderType.Box;
    private bool replaceExisting = false;
    private bool includeInactiveChildren = true;

    [MenuItem("Tools/Auto Add Collider To Parent")]
    public static void ShowWindow()
    {
        GetWindow<AutoAddCollider>("Parent Collider");
    }

    private void OnGUI()
    {
        GUILayout.Label("Auto Attach Combined Collider To Parent", EditorStyles.boldLabel);
        colliderType = (ColliderType)EditorGUILayout.EnumPopup("Collider Type", colliderType);
        replaceExisting = EditorGUILayout.Toggle("Replace Existing Collider", replaceExisting);
        includeInactiveChildren = EditorGUILayout.Toggle("Include Inactive Children", includeInactiveChildren);

        if (GUILayout.Button("Apply To Selected Parents"))
        {
            ApplyToSelectedParents();
        }
    }

    private void ApplyToSelectedParents()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected.Length == 0)
        {
            Debug.LogWarning("Pilih minimal satu parent empty di Hierarchy.");
            return;
        }

        int appliedCount = 0;

        foreach (GameObject parentObj in selected)
        {
            Renderer[] renderers = parentObj.GetComponentsInChildren<Renderer>(includeInactiveChildren);
            if (renderers.Length == 0)
            {
                Debug.LogWarning($"'{parentObj.name}' tidak punya child Renderer untuk dihitung.");
                continue;
            }

            Bounds combinedWorldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combinedWorldBounds.Encapsulate(renderers[i].bounds);
            }

            Undo.RegisterCompleteObjectUndo(parentObj, "Auto Add Parent Collider");

            if (replaceExisting)
            {
                Collider[] existingColliders = parentObj.GetComponents<Collider>();
                foreach (Collider col in existingColliders)
                {
                    Undo.DestroyObjectImmediate(col);
                }
            }

            // Konversi titik tengah world bounds ke local space milik parent
            Vector3 localCenter = parentObj.transform.InverseTransformPoint(combinedWorldBounds.center);

            // Hitung ukuran relatif terhadap lossyScale parent
            Vector3 scale = parentObj.transform.lossyScale;
            Vector3 localSize = new Vector3(
                Mathf.Abs(scale.x) > 0.0001f ? combinedWorldBounds.size.x / Mathf.Abs(scale.x) : combinedWorldBounds.size.x,
                Mathf.Abs(scale.y) > 0.0001f ? combinedWorldBounds.size.y / Mathf.Abs(scale.y) : combinedWorldBounds.size.y,
                Mathf.Abs(scale.z) > 0.0001f ? combinedWorldBounds.size.z / Mathf.Abs(scale.z) : combinedWorldBounds.size.z
            );

            if (colliderType == ColliderType.Box)
            {
                BoxCollider box = parentObj.GetComponent<BoxCollider>();
                if (box == null) box = Undo.AddComponent<BoxCollider>(parentObj);

                box.center = localCenter;
                box.size = localSize;
            }
            else if (colliderType == ColliderType.Capsule)
            {
                CapsuleCollider cap = parentObj.GetComponent<CapsuleCollider>();
                if (cap == null) cap = Undo.AddComponent<CapsuleCollider>(parentObj);

                cap.center = localCenter;
                float radius = Mathf.Max(localSize.x, localSize.z) * 0.5f;
                cap.radius = radius;
                cap.height = Mathf.Max(localSize.y, radius * 2f);
            }

            EditorUtility.SetDirty(parentObj);
            appliedCount++;
        }

        Debug.Log($"Selesai pasang collider gabungan ke {appliedCount} parent.");
    }
}