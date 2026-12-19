using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Menu: Cazafantasmas > 11 - Informe de modelos
// Genera en la carpeta "ModelReview" (en la raiz del proyecto, fuera de Assets) fotos de cada modelo de fantasma
// y un archivo modelos.txt con la lista de nodos (cuales estan activos y cuales ocultos).
// Sirve para comprobar que accesorios tiene cada tipo de fantasma.
public static class ModelReport
{
    const int Size = 320;

    [MenuItem("Cazafantasmas/11 - Informe de modelos")]
    public static void Run()
    {
        string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ModelReview");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();

        // modelos crudos de Spooky Ghost Lite (1 al 12)
        var raw = new string[12];
        for (int i = 0; i < 12; i++) raw[i] = "Assets/Spooky Ghost Lite/Prefabs/Spooky Ghost (" + (i + 1) + ").prefab";
        Sheet(dir, "1_Spooky_crudos_1a12", raw, 4, sb);

        // los prefabs que usa el juego
        var game = new[]
        {
            "Assets/Prefabs/Ghost_Fantasmita.prefab",
            "Assets/Prefabs/Ghost_Timido.prefab",
            "Assets/Prefabs/Ghost_Travieso.prefab",
            "Assets/Prefabs/Ghost_Escudado.prefab",
            "Assets/Prefabs/Ghost_Jefe.prefab",
        };
        Sheet(dir, "2_Prefabs_del_juego_Fantasmita_Timido_Travieso_Escudado_Jefe", game, 5, sb);

        File.WriteAllText(Path.Combine(dir, "modelos.txt"), sb.ToString());
        Debug.Log("[Modelos] Informe listo en: " + dir);
    }

    static void Sheet(string dir, string name, string[] paths, int columns, StringBuilder sb)
    {
        int rows = (paths.Length + columns - 1) / columns;
        var sheet = new Texture2D(columns * Size, rows * Size, TextureFormat.RGB24, false);
        var bg = new Color32(20, 14, 40, 255);
        var fill = new Color32[sheet.width * sheet.height];
        for (int i = 0; i < fill.Length; i++) fill[i] = bg;
        sheet.SetPixels32(fill);

        sb.AppendLine("=== " + name + " (izquierda a derecha, arriba a abajo) ===");
        for (int i = 0; i < paths.Length; i++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            sb.AppendLine();
            sb.AppendLine("#" + (i + 1) + "  " + paths[i]);
            if (asset == null) { sb.AppendLine("   (no existe)"); continue; }

            Describe(asset, sb);
            Texture2D shot = Render(asset);
            if (shot == null) continue;
            int cx = i % columns, cy = rows - 1 - i / columns;
            sheet.SetPixels(cx * Size, cy * Size, Size, Size, shot.GetPixels());
            Object.DestroyImmediate(shot);
        }
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
        sb.AppendLine();
    }

    // lista de nodos: [x] = visible, [ ] = oculto; y que tiene cada uno (malla / hueso)
    static void Describe(GameObject asset, StringBuilder sb)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        foreach (var t in inst.GetComponentsInChildren<Transform>(true))
        {
            bool hasMesh = t.GetComponent<SkinnedMeshRenderer>() != null || t.GetComponent<MeshFilter>() != null;
            if (!hasMesh && t != inst.transform) continue;          // solo nodos con malla (los huesos no importan)
            int depth = 0;
            for (var p = t; p != inst.transform; p = p.parent) depth++;
            sb.AppendLine("   " + new string(' ', depth * 2) + (t.gameObject.activeInHierarchy ? "[x] " : "[ ] ") + t.name + (hasMesh ? "  (malla)" : ""));
        }
        Object.DestroyImmediate(inst);
    }

    static Texture2D Render(GameObject asset)
    {
        var pru = new PreviewRenderUtility();
        try
        {
            var inst = Object.Instantiate(asset);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // de frente a la camara (el modelo mira a +Z)
            pru.AddSingleGO(inst);

            var rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return null;
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            float radius = Mathf.Max(0.05f, b.extents.magnitude);

            var cam = pru.camera;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.055f, 0.16f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = radius * 20f;
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.95f;
            cam.transform.position = b.center + new Vector3(0f, radius * 0.1f, -dist);
            cam.transform.LookAt(b.center);

            pru.lights[0].intensity = 1.3f;
            pru.lights[0].transform.rotation = Quaternion.Euler(30f, -30f, 0f);
            pru.lights[1].intensity = 0.8f;
            pru.ambientColor = new Color(0.45f, 0.42f, 0.55f);

            pru.BeginStaticPreview(new Rect(0, 0, Size, Size));
            cam.Render();
            return pru.EndStaticPreview();
        }
        finally
        {
            pru.Cleanup();
        }
    }
}
