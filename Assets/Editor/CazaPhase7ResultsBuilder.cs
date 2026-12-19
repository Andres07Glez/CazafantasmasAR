using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Menu: Cazafantasmas > 10 - Crear pantalla de resultados (Fase 7)
// Crea la escena Results (misma ambientacion que el menu principal: fondo, haces de luz, fantasma 3D) con
// titulo, puntaje, record, estadisticas, rango con barra de progreso y botones OTRA VEZ / MENU.
// La carga el juego al terminar la partida (GameOverScreen). Requiere el menu 8. Se puede repetir.
public static class CazaPhase7ResultsBuilder
{
    const string ResultsPath = "Assets/Scenes/Results.unity";
    const string TexDir = "Assets/Art/Textures/";
    static readonly Color Cyan = new Color(0.35f, 1f, 0.9f);
    static readonly Color Gold = new Color(1f, 0.86f, 0.32f);

    [MenuItem("Cazafantasmas/10 - Crear pantalla de resultados (Fase 7)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Sprite bg = Load("MenuBg"), glow = Load("MenuGlow"), vignette = Load("MenuVignette"), ghost = Load("MenuGhost"),
               beam = Load("MenuBeam"), playBtn = Load("MenuPlayButton"), panel = Load("MenuPanel"), pill = Load("MenuPill");
        if (bg == null || glow == null || vignette == null || ghost == null || beam == null || playBtn == null || panel == null || pill == null)
        {
            Debug.LogError("[Cazafantasmas] Faltan las texturas del menu. Ejecuta antes '8 - Crear menu principal (Fase 7)'.");
            return;
        }

        BuildScene(bg, glow, vignette, ghost, beam, playBtn, panel, pill);

        // Results va despues de MainMenu y Game en Build Settings
        var list = EditorBuildSettings.scenes.ToList();
        list.RemoveAll(s => s.path == ResultsPath);
        list.Add(new EditorBuildSettingsScene(ResultsPath, true));
        EditorBuildSettings.scenes = list.ToArray();

        Debug.Log("[Cazafantasmas] Escena Results creada y agregada a Build Settings. Para verla sin jugar: abre Assets/Scenes/Results.unity y dale Play " +
                  "(muestra datos de ejemplo; en el objeto ResultsController puedes cambiar 'Preview Won').");
    }

    static Sprite Load(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>(TexDir + name + ".png"); }

    static RectTransform NewUI(string name, Transform parent) { return CazaSceneBuilder.NewUI(name, parent); }

    static Image Img(RectTransform rt, Sprite s, Color c, bool sliced = false)
    {
        var i = rt.gameObject.AddComponent<Image>();
        i.sprite = s;
        i.color = c;
        i.raycastTarget = false;
        if (sliced) i.type = Image.Type.Sliced;
        return i;
    }

    // posicion desde la esquina superior izquierda del padre, con el pivote elegido (el cuadro queda donde se pidio)
    static void Pos(RectTransform rt, float x, float y, float w, float h, Vector2 pivot)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = pivot;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w * pivot.x, -(y + h * (1f - pivot.y)));
    }

    static readonly Vector2 Left = new Vector2(0f, 0.5f);
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Vector2 TopLeftPivot = new Vector2(0f, 1f);

    static void BuildScene(Sprite bg, Sprite glow, Sprite vignette, Sprite ghost, Sprite beam, Sprite playBtn, Sprite panel, Sprite pill)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- camara, luces, EventSystem (igual que el menu) ----
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -6f);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.02f, 0.10f);
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 60f;
        camGo.AddComponent<AudioListener>();

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.46f, 0.40f, 0.62f);
        var keyGo = new GameObject("Luz principal");
        keyGo.transform.rotation = Quaternion.Euler(28f, -35f, 0f);
        var key = keyGo.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = new Color(0.80f, 0.90f, 1f);
        key.intensity = 1.5f;
        key.shadows = LightShadows.None;
        var rimGo = new GameObject("Luz violeta");
        rimGo.transform.position = new Vector3(2.2f, 0.4f, -2f);
        var rim = rimGo.AddComponent<Light>();
        rim.type = LightType.Point;
        rim.color = new Color(0.75f, 0.40f, 1f);
        rim.intensity = 6f;
        rim.range = 9f;
        rim.shadows = LightShadows.None;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        Transform hero = CazaPhase7MenuBuilder.BuildHero();

        // ---- fondo ----
        var backGo = new GameObject("FondoCanvas");
        var backCanvas = backGo.AddComponent<Canvas>();
        backCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        backCanvas.worldCamera = cam;
        backCanvas.planeDistance = 30f;
        backCanvas.sortingOrder = -10;
        CazaPhase7MenuBuilder.SetupScaler(backGo);
        var backRect = backGo.GetComponent<RectTransform>();

        var bgRect = NewUI("Degradado", backRect);
        CazaSceneBuilder.Stretch(bgRect);
        Img(bgRect, bg, Color.white);

        var haloRect = NewUI("Halo", backRect);
        haloRect.anchorMin = haloRect.anchorMax = new Vector2(0.80f, 0.5f);
        haloRect.sizeDelta = new Vector2(1250f, 1250f);
        var haloImg = Img(haloRect, glow, new Color(0.45f, 0.30f, 1f, 0.5f));

        var beams = new List<RectTransform>();
        for (int i = 0; i < 2; i++)
        {
            var b = NewUI("Haz" + (i + 1), backRect);
            b.anchorMin = b.anchorMax = new Vector2(i == 0 ? 0.30f : 0.62f, 0f);
            b.pivot = new Vector2(0.5f, 0f);
            b.sizeDelta = new Vector2(620f, 1500f);
            Img(b, beam, i == 0 ? new Color(0.35f, 1f, 0.9f, 0.10f) : new Color(0.75f, 0.45f, 1f, 0.12f));
            beams.Add(b);
        }

        // ---- primer plano ----
        var frontGo = new GameObject("Canvas");
        var front = frontGo.AddComponent<Canvas>();
        front.renderMode = RenderMode.ScreenSpaceOverlay;
        front.sortingOrder = 10;
        CazaPhase7MenuBuilder.SetupScaler(frontGo);
        frontGo.AddComponent<GraphicRaycaster>();
        var frontRect = frontGo.GetComponent<RectTransform>();

        var vig = NewUI("Vineta", frontRect);
        CazaSceneBuilder.Stretch(vig);
        Img(vig, vignette, Color.white);

        var safe = NewUI("AreaSegura", frontRect);
        CazaSceneBuilder.Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        var ctrlGo = new GameObject("ResultsController");
        var ctrl = ctrlGo.AddComponent<ResultsController>();

        // ----- titulo -----
        var title = CazaPhase7MenuBuilder.Label(safe, "Titulo", "¡VICTORIA!", 140, Color.white, TextAlignmentOptions.Left);
        Pos(title.rectTransform, 112f, 60f, 1300f, 170f, Left);
        CazaPhase7MenuBuilder.Glow(title.gameObject, new Color(0.04f, 0.02f, 0.16f), 0.22f, new Color(1f, 1f, 1f, 0.35f), 0.35f, 0.85f);
        var titleCg = title.gameObject.AddComponent<CanvasGroup>();
        ctrl.titleText = title; ctrl.titleGroup = titleCg; ctrl.titleRect = title.rectTransform;

        var sub = CazaPhase7MenuBuilder.Label(safe, "Subtitulo", "", 44, new Color(0.88f, 0.80f, 1f), TextAlignmentOptions.Left);
        sub.fontStyle = FontStyles.Normal;
        Pos(sub.rectTransform, 126f, 232f, 1200f, 60f, TopLeftPivot);
        var subCg = sub.gameObject.AddComponent<CanvasGroup>();
        ctrl.subtitleText = sub; ctrl.subtitleGroup = subCg;

        // ----- puntaje + record -----
        var scoreBox = NewUI("Puntaje", safe);
        Pos(scoreBox, 120f, 304f, 1000f, 230f, TopLeftPivot);
        var scoreCg = scoreBox.gameObject.AddComponent<CanvasGroup>();
        var scoreLab = CazaPhase7MenuBuilder.Label(scoreBox, "Etiqueta", "PUNTAJE", 28, new Color(0.72f, 0.66f, 0.92f), TextAlignmentOptions.Left, 8f);
        CazaPhase7MenuBuilder.TopLeft(scoreLab.rectTransform, 8f, 0f, 400f, 36f);
        var score = CazaPhase7MenuBuilder.Label(scoreBox, "Valor", "0", 190, Gold, TextAlignmentOptions.Left);
        CazaPhase7MenuBuilder.TopLeft(score.rectTransform, 0f, 30f, 760f, 200f);
        CazaPhase7MenuBuilder.Glow(score.gameObject, new Color(0.18f, 0.08f, 0.02f), 0.16f, new Color(1f, 0.7f, 0.1f, 0.5f), 0.3f, 0.8f);
        ctrl.scoreText = score; ctrl.scoreGroup = scoreCg;

        var rec = NewUI("Record", safe);
        Pos(rec, 800f, 392f, 330f, 76f, Center);
        rec.localRotation = Quaternion.Euler(0f, 0f, -5f);
        Img(rec, panel, Color.white, true);
        var recTxt = CazaPhase7MenuBuilder.Label(rec, "Texto", "RÉCORD: 0", 34, Gold, TextAlignmentOptions.Center);
        CazaSceneBuilder.Stretch(recTxt.rectTransform);
        var recCg = rec.gameObject.AddComponent<CanvasGroup>();
        ctrl.recordText = recTxt; ctrl.recordGroup = recCg; ctrl.recordRect = rec;

        // ----- estadisticas -----
        Color lab = new Color(0.72f, 0.66f, 0.92f);
        var stats = NewUI("Estadisticas", safe);
        Pos(stats, 120f, 548f, 980f, 140f, TopLeftPivot);
        Img(stats, panel, Color.white, true);
        var statsCg = stats.gameObject.AddComponent<CanvasGroup>();
        ctrl.statsGroup = statsCg;
        ctrl.capturedText = StatColumn(stats, 36f, "CAPTURADOS", Color.white);
        Divider(stats, 340f);
        ctrl.comboText = StatColumn(stats, 372f, "MEJOR RACHA", Cyan);
        Divider(stats, 668f);
        ctrl.accuracyText = StatColumn(stats, 700f, "PRECISIÓN", new Color(0.55f, 1f, 0.6f));

        // ----- rango -----
        var rank = NewUI("Rango", safe);
        Pos(rank, 120f, 706f, 980f, 140f, TopLeftPivot);
        Img(rank, panel, Color.white, true);
        var rankCg = rank.gameObject.AddComponent<CanvasGroup>();
        ctrl.rankGroup = rankCg;
        var rankLab = CazaPhase7MenuBuilder.Label(rank, "Etiqueta", "RANGO", 22, lab, TextAlignmentOptions.Left, 6f);
        CazaPhase7MenuBuilder.TopLeft(rankLab.rectTransform, 38f, 14f, 300f, 30f);
        var rankTxt = CazaPhase7MenuBuilder.Label(rank, "Nombre", "APRENDIZ", 62, Color.white, TextAlignmentOptions.Left);
        Pos(rankTxt.rectTransform, 34f, 40f, 420f, 72f, Left);
        CazaPhase7MenuBuilder.Glow(rankTxt.gameObject, new Color(0.05f, 0.02f, 0.18f), 0.2f, new Color(1f, 1f, 1f, 0.3f), 0.3f, 0.8f);
        ctrl.rankText = rankTxt; ctrl.rankStamp = rankTxt.rectTransform;

        var track = NewUI("Barra", rank);
        CazaPhase7MenuBuilder.TopLeft(track, 38f, 114f, 410f, 14f);
        Img(track, pill, new Color(1f, 1f, 1f, 0.14f), true);
        var fill = NewUI("Relleno", track);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0.001f, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        var fillImg = Img(fill, pill, Color.white, true);
        ctrl.rankFill = fill; ctrl.rankFillImage = fillImg;
        Divider(rank, 470f, 12f, 116f);

        var next = CazaPhase7MenuBuilder.Label(rank, "Siguiente", "", 28, new Color(1f, 1f, 1f, 0.75f), TextAlignmentOptions.Left);
        next.fontStyle = FontStyles.Normal;
        CazaPhase7MenuBuilder.TopLeft(next.rectTransform, 500f, 28f, 460f, 40f);
        ctrl.rankNextText = next;

        var up = NewUI("SubisteRango", rank);
        Pos(up, 500f, 72f, 440f, 52f, Left);
        var upTxt = CazaPhase7MenuBuilder.Label(up, "Texto", "¡SUBISTE DE RANGO!", 36, Gold, TextAlignmentOptions.Left);
        CazaSceneBuilder.Stretch(upTxt.rectTransform);
        CazaPhase7MenuBuilder.Glow(upTxt.gameObject, new Color(0.18f, 0.08f, 0.02f), 0.16f, new Color(1f, 0.7f, 0.1f, 0.5f), 0.3f, 0.8f);
        var upCg = up.gameObject.AddComponent<CanvasGroup>();
        ctrl.rankUpText = upTxt; ctrl.rankUpGroup = upCg; ctrl.rankUpRect = up;

        // ----- botones -----
        var buttons = NewUI("Botones", safe);
        Pos(buttons, 120f, 868f, 980f, 150f, TopLeftPivot);
        var btnCg = buttons.gameObject.AddComponent<CanvasGroup>();
        ctrl.buttonsGroup = btnCg;

        var retry = NewUI("BotonOtraVez", buttons);
        Pos(retry, 0f, 0f, 540f, 150f, TopLeftPivot);
        var hit = retry.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        var aura = NewUI("Aura", retry);
        CazaSceneBuilder.Place(aura, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 350f));
        var auraImg = Img(aura, glow, new Color(0.30f, 1f, 0.65f, 0.5f));
        var body = NewUI("Cuerpo", retry);
        CazaSceneBuilder.Stretch(body);
        Img(body, playBtn, Color.white);
        var retryTxt = CazaPhase7MenuBuilder.Label(retry, "Texto", "OTRA VEZ", 72, new Color(0.03f, 0.14f, 0.12f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Stretch(retryTxt.rectTransform);
        var retryBtn = retry.gameObject.AddComponent<MenuButton>();
        retryBtn.glow = auraImg;
        retryBtn.idlePulse = 0.025f;
        UnityEventTools.AddPersistentListener(retryBtn.onClick, ctrl.Retry);

        var menu = NewUI("BotonMenu", buttons);
        Pos(menu, 580f, 20f, 380f, 110f, TopLeftPivot);
        Img(menu, panel, Color.white, true).raycastTarget = true;
        var menuTxt = CazaPhase7MenuBuilder.Label(menu, "Texto", "MENÚ", 50, new Color(0.85f, 0.8f, 1f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Stretch(menuTxt.rectTransform);
        var menuBtn = menu.gameObject.AddComponent<MenuButton>();
        menuBtn.idlePulse = 0f;
        UnityEventTools.AddPersistentListener(menuBtn.onClick, ctrl.ToMenu);

        // ----- confeti (encima de todo menos el fundido) y fundido -----
        var conf = NewUI("Confeti", frontRect);
        CazaSceneBuilder.Stretch(conf);
        ctrl.confettiRoot = conf;

        var fade = NewUI("Fundido", frontRect);
        CazaSceneBuilder.Stretch(fade);
        Img(fade, null, Color.black);
        var fadeCg = fade.gameObject.AddComponent<CanvasGroup>();
        fadeCg.blocksRaycasts = false;
        fadeCg.interactable = false;
        ctrl.fader = fadeCg;
        ctrl.halo = haloImg;

        // ambiente animado (el mismo script del menu)
        var amb = ctrlGo.AddComponent<MenuAmbience>();
        amb.cam = cam;
        amb.backdrop = backRect;
        amb.glowSprite = glow;
        amb.ghostSprite = ghost;
        amb.beams = beams.ToArray();
        amb.halo = haloImg;
        amb.hero = hero;
        amb.heroViewport = new Vector2(0.80f, 0.5f);
        amb.heroScale = 1.05f;
        amb.heroIntroDelay = 0.8f;

        EditorSceneManager.SaveScene(scene, ResultsPath);
    }

    // una columna de la tarjeta de estadisticas: etiqueta chica arriba, numero grande abajo
    static TMP_Text StatColumn(RectTransform card, float x, string label, Color valueColor)
    {
        var l = CazaPhase7MenuBuilder.Label(card, "Etiqueta", label, 22, new Color(0.72f, 0.66f, 0.92f), TextAlignmentOptions.Left, 6f);
        CazaPhase7MenuBuilder.TopLeft(l.rectTransform, x + 2f, 14f, 290f, 30f);
        var v = CazaPhase7MenuBuilder.Label(card, "Valor", "0", 70, valueColor, TextAlignmentOptions.Left);
        CazaPhase7MenuBuilder.TopLeft(v.rectTransform, x, 44f, 290f, 90f);
        CazaPhase7MenuBuilder.Glow(v.gameObject, new Color(0.05f, 0.03f, 0.12f), 0.14f, new Color(valueColor.r, valueColor.g, valueColor.b, 0.4f), 0.3f, 0.8f);
        return v;
    }

    static void Divider(RectTransform card, float x, float y = 22f, float h = 96f)
    {
        var d = NewUI("Divisor", card);
        CazaPhase7MenuBuilder.TopLeft(d, x, y, 2f, h);
        Img(d, null, new Color(1f, 1f, 1f, 0.12f));
    }
}
