using System.IO;
using UnityEditor;
using UnityEngine;

// Menu: Cazafantasmas > 2 - Revisar modelos
// 1) Muestra triangulos y tamano (en metros) de los modelos de fantasma.
// 2) Crea materiales URP para el modelo "Inktober" (para que no se vea rosado)
//    y deja un prefab listo en Assets/Prefabs/GhostInktober.prefab.
public static class ModelReview
{
    const string InkFbx = "Assets/Models/GhostInktober/source/ghost.fbx";
    const string InkTex = "Assets/Models/GhostInktober/textures/";

    static readonly string[] Paths =
    {
        InkFbx,
        "Assets/GhostCharacter_Free/Prefabs/Ghost.prefab",
        "Assets/GhostCharacter_Free/Prefabs/Ghost_animation.prefab",
        "Assets/Spooky Ghost Lite/Prefabs/Spooky Ghost (1).prefab",
    };

    [MenuItem("Cazafantasmas/2 - Revisar modelos")]
    public static void Run()
    {
        FixInktober();
        foreach (var p in Paths) Report(p);
        AssetDatabase.SaveAssets();
    }

    static void Report(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { Debug.LogWarning("[Modelos] No existe: " + path); return; }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        long tris = 0;
        Bounds b = new Bounds();
        bool first = true;
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            Mesh m = null;
            if (r is SkinnedMeshRenderer s) m = s.sharedMesh;
            else if (r.TryGetComponent<MeshFilter>(out var mf)) m = mf.sharedMesh;
            if (m == null) continue;
            for (int i = 0; i < m.subMeshCount; i++) tris += m.GetIndexCount(i) / 3;
        }
        Debug.Log($"[Modelos] {Path.GetFileName(path)}: {tris:N0} triangulos, tamano {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} m");
        Object.DestroyImmediate(inst);
    }

    static void FixInktober()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(InkFbx);
        if (fbx == null) return;

        EnsureFolder("Assets/Models/GhostInktober/Materials");
        EnsureFolder("Assets/Prefabs");

        var mats = new Material[2];
        for (int i = 0; i < 2; i++)
        {
            string matPath = $"Assets/Models/GhostInktober/Materials/Inktober_{i}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>($"{InkTex}lisasculptd_lisaex{i}_Diffuse.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{InkTex}lisasculptd_lisaex{i}_Normal.png");
            if (diffuse != null) mat.SetTexture("_BaseMap", diffuse);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(mat);
            mats[i] = mat;
        }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            int n = r.sharedMaterials.Length;
            var arr = new Material[n];
            for (int i = 0; i < n; i++) arr[i] = mats[Mathf.Min(i, 1)];
            r.sharedMaterials = arr;
        }
        PrefabUtility.SaveAsPrefabAsset(inst, "Assets/Prefabs/GhostInktober.prefab");
        Object.DestroyImmediate(inst);
        Debug.Log("[Modelos] Prefab Inktober creado con materiales URP: Assets/Prefabs/GhostInktober.prefab");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
