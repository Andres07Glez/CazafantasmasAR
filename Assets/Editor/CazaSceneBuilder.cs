using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu: Cazafantasmas > 1 - Crear escenas
// Crea las escenas Game (a partir de la plantilla AR, limpia) y MainMenu, y las registra en Build Settings.
public static class CazaSceneBuilder
{
    const string SamplePath = "Assets/Scenes/SampleScene.unity";
    const string GamePath = "Assets/Scenes/Game.unity";
    const string MenuPath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Cazafantasmas/1 - Crear escenas")]
    public static void BuildAll()
    {
        BuildGameScene();
        // El menu principal de la Fase 7 (menu 8) es mucho mas elaborado: si ya existe NO se vuelve a crear.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath) == null)
            BuildMenuScene();

        // MainMenu primero, Game segundo; las demas (Results, de la Fase 7) se conservan
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == MenuPath || s.path == GamePath);
        list.Insert(0, new EditorBuildSettingsScene(GamePath, true));
        list.Insert(0, new EditorBuildSettingsScene(MenuPath, true));
        EditorBuildSettings.scenes = list.ToArray();
        EditorSceneManager.OpenScene(MenuPath);
        Debug.Log("[Cazafantasmas] Escenas MainMenu y Game creadas y agregadas a Build Settings.");
    }

    // ---------- GAME ----------
    static void BuildGameScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GamePath) == null)
            AssetDatabase.CopyAsset(SamplePath, GamePath);

        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);

        // Quitamos lo que trae la plantilla y no usamos (UI de tutorial/menu de objetos y spawner).
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "UI") Object.DestroyImmediate(root);
        }
        foreach (var root in scene.GetRootGameObjects())
        {
            var spawner = FindDeep(root.transform, "Object Spawner");
            if (spawner != null) Object.DestroyImmediate(spawner.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    internal static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            var r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    // ---------- MAIN MENU ----------
    static void BuildMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camara con fondo oscuro
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.03f, 0.12f);
        camGo.AddComponent<AudioListener>();

        // EventSystem compatible con el Input System nuevo
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        // Canvas
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); // horizontal
        scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var cRect = canvasGo.GetComponent<RectTransform>();

        // Fondo
        var bg = NewUI("Fondo", cRect);
        Stretch(bg);
        bg.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.04f, 0.16f);

        // Textos
        var title = NewText("Titulo", cRect, "CAZAFANTASMAS AR", 130, new Color(0.35f, 1f, 0.9f));
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1700, 200));

        var sub = NewText("Subtitulo", cRect, "Atrapa a los fantasmas de tu cuarto", 48, new Color(0.8f, 0.7f, 1f));
        Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1500, 90));

        var best = NewText("MejorPuntaje", cRect, "MEJOR PUNTAJE: 0", 56, new Color(1f, 0.85f, 0.3f));
        Place(best.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1200, 90));

        var warn = NewText("Aviso", cRect, "Cuidado con el entorno mientras juegas.\nJuega en un lugar con buena luz.", 34, new Color(1f, 1f, 1f, 0.7f));
        Place(warn.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1400, 110));

        // Boton JUGAR
        var btnRect = NewUI("BotonJugar", cRect);
        Place(btnRect, new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(560, 170));
        var btnImg = btnRect.gameObject.AddComponent<Image>();
        btnImg.color = new Color(0.25f, 0.95f, 0.55f);
        var btn = btnRect.gameObject.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        var btnTxt = NewText("Texto", btnRect, "JUGAR", 90, new Color(0.04f, 0.1f, 0.08f));
        Stretch(btnTxt.rectTransform);

        // Controlador
        var ctrlGo = new GameObject("MainMenuController");
        var ctrl = ctrlGo.AddComponent<MainMenuController>();
        ctrl.bestScoreText = best;
        UnityEventTools.AddPersistentListener(btn.onClick, ctrl.Play);

        EditorSceneManager.SaveScene(scene, MenuPath);
    }

    // ---------- helpers UI ----------
    internal static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    internal static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color)
    {
        var rt = NewUI(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }

    internal static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    internal static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
