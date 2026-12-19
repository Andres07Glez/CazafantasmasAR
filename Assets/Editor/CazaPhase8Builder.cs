using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Menu 12: aplica el pulido de la Fase 8 que si requiere tocar assets/escena:
//  - Activa HDR en el URP asset (para que el bloom solo ilumine lo que "brilla" de verdad y no la imagen de la camara).
//  - Apaga el texto de depuracion del spawner en la escena Game.
// Re-ejecutable. (El bloom y los 60 fps los crea el script PostFX por codigo al entrar a Game.)
public static class CazaPhase8Builder
{
    const string GamePath = "Assets/Scenes/Game.unity";
    const string UrpPath = "Assets/Settings/URP-Performant.asset";

    [MenuItem("Cazafantasmas/12 - Aplicar pulido (Fase 8)")]
    public static void Apply()
    {
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
        if (urp != null)
        {
            urp.supportsHDR = true;
            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();
            Debug.Log("[Cazafantasmas] HDR activado en " + UrpPath);
        }
        else Debug.LogWarning("[Cazafantasmas] No se encontro " + UrpPath);

        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
        var spawner = Object.FindAnyObjectByType<GhostSpawner>();
        if (spawner != null)
        {
            spawner.showDebug = false;
            if (spawner.debugLabel != null) spawner.debugLabel.enabled = false;
            EditorUtility.SetDirty(spawner);
        }
        else Debug.LogWarning("[Cazafantasmas] No hay GhostSpawner en Game (ejecuta los menus 3 a 7).");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Cazafantasmas] Fase 8: pulido aplicado (HDR on, texto de depuracion apagado).");
    }
}
