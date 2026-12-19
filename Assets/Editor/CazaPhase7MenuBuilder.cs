using System;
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
using Object = UnityEngine.Object;

// Menu: Cazafantasmas > 8 - Crear menu principal (Fase 7)
// Rehace la escena MainMenu: fondo con degradado, luces, siluetas y luciernagas, fantasma 3D que flota,
// titulo con brillo, boton JUGAR con aura, tarjeta de rango / mejor puntaje / mejor racha. Horizontal 1920x1080.
// Se puede ejecutar varias veces (rehace la escena completa).
public static class CazaPhase7MenuBuilder
{
    const string MenuPath = "Assets/Scenes/MainMenu.unity";
    const string GamePath = "Assets/Scenes/Game.unity";

    [MenuItem("Cazafantasmas/8 - Crear menu principal (Fase 7)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CazaPhase2Builder.EnsureFolder("Assets", "Art");
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Textures");

        // ---------- texturas (todas se generan por codigo) ----------
        Sprite bg = Spr("MenuBg", 256, 144, 0, BgPx);
        Sprite glow = Spr("MenuGlow", 128, 128, 0, GlowPx);
        Sprite vignette = Spr("MenuVignette", 256, 256, 0, VignettePx);
        Sprite ghost = Spr("MenuGhost", 256, 256, 0, GhostPx);
        Sprite beam = Spr("MenuBeam", 64, 256, 0, BeamPx);
        Sprite playBtn = Spr("MenuPlayButton", 640, 180, 0, PlayButtonPx);
        Sprite panel = Spr("MenuPanel", 128, 128, 48, PanelPx);
        Sprite pill = Spr("MenuPill", 192, 96, 47, PillPx);
        Sprite triangle = Spr("MenuPlayIcon", 128, 128, 0, TrianglePx);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        BuildScene(bg, glow, vignette, ghost, beam, playBtn, panel, pill, triangle);
        EnsureInBuildSettings();

        Debug.Log("[Cazafantasmas] Menu principal de la Fase 7 creado (escena MainMenu). Pon la Game view en 1920x1080 y dale Play.");
    }

    // =====================================================================
    // ESCENA
    // =====================================================================
    static void BuildScene(Sprite bg, Sprite glow, Sprite vignette, Sprite ghost, Sprite beam,
                           Sprite playBtn, Sprite panel, Sprite pill, Sprite triangle)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- camara (renderiza el fantasma 3D; el fondo lo pone un canvas) ----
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

        // ---- luces ----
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

        // ---- EventSystem (Input System nuevo) ----
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        // ---- fantasma 3D ----
        Transform hero = BuildHero();

        // ---- canvas de FONDO (detras del fantasma 3D) ----
        var backCanvasGo = new GameObject("FondoCanvas");
        var backCanvas = backCanvasGo.AddComponent<Canvas>();
        backCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        backCanvas.worldCamera = cam;
        backCanvas.planeDistance = 30f;
        backCanvas.sortingOrder = -10;
        SetupScaler(backCanvasGo);
        var backRect = backCanvasGo.GetComponent<RectTransform>();

        var bgRect = NewUI("Degradado", backRect);
        CazaSceneBuilder.Stretch(bgRect);
        var bgImg = bgRect.gameObject.AddComponent<Image>();
        bgImg.sprite = bg;
        bgImg.raycastTarget = false;

        // halo detras del fantasma (alineado con la posicion del fantasma en pantalla)
        var haloRect = NewUI("Halo", backRect);
        haloRect.anchorMin = haloRect.anchorMax = new Vector2(0.77f, 0.5f);
        haloRect.sizeDelta = new Vector2(1250f, 1250f);
        var haloImg = haloRect.gameObject.AddComponent<Image>();
        haloImg.sprite = glow;
        haloImg.color = new Color(0.45f, 0.30f, 1f, 0.55f);
        haloImg.raycastTarget = false;
        var halo2 = NewUI("HaloCian", backRect);
        halo2.anchorMin = halo2.anchorMax = new Vector2(0.77f, 0.46f);
        halo2.sizeDelta = new Vector2(760f, 760f);
        var halo2Img = halo2.gameObject.AddComponent<Image>();
        halo2Img.sprite = glow;
        halo2Img.color = new Color(0.20f, 0.95f, 0.95f, 0.30f);
        halo2Img.raycastTarget = false;

        // dos haces de luz que barren desde las esquinas de abajo
        var beams = new List<RectTransform>();
        for (int i = 0; i < 2; i++)
        {
            var b = NewUI("Haz" + (i + 1), backRect);
            b.anchorMin = b.anchorMax = new Vector2(i == 0 ? 0.30f : 0.62f, 0f);
            b.pivot = new Vector2(0.5f, 0f);
            b.sizeDelta = new Vector2(620f, 1500f);
            var bi = b.gameObject.AddComponent<Image>();
            bi.sprite = beam;
            bi.color = i == 0 ? new Color(0.35f, 1f, 0.9f, 0.10f) : new Color(0.75f, 0.45f, 1f, 0.12f);
            bi.raycastTarget = false;
            beams.Add(b);
        }

        // ---- canvas de PRIMER PLANO (interfaz) ----
        var frontGo = new GameObject("Canvas");
        var front = frontGo.AddComponent<Canvas>();
        front.renderMode = RenderMode.ScreenSpaceOverlay;
        front.sortingOrder = 10;
        SetupScaler(frontGo);
        frontGo.AddComponent<GraphicRaycaster>();
        var frontRect = frontGo.GetComponent<RectTransform>();

        var vig = NewUI("Vineta", frontRect);
        CazaSceneBuilder.Stretch(vig);
        var vigImg = vig.gameObject.AddComponent<Image>();
        vigImg.sprite = vignette;
        vigImg.raycastTarget = false;

        var safe = NewUI("AreaSegura", frontRect);
        CazaSceneBuilder.Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();

        var intro = new List<MainMenuController.IntroItem>();

        // ----- encabezado -----
        Color cyan = new Color(0.35f, 1f, 0.9f);
        var tagline = Label(safe, "Lema", "REALIDAD AUMENTADA", 32, cyan, TextAlignmentOptions.Left, 12f);
        TopLeft(tagline.rectTransform, 128f, 92f, 760f, 48f);
        Intro(intro, tagline.rectTransform, new Vector2(-160f, 0f), 0.05f, 0.6f);

        var caza = Label(safe, "TituloCaza", "CAZA", 132, Color.white, TextAlignmentOptions.Left);
        TopLeft(caza.rectTransform, 120f, 130f, 560f, 150f);
        Glow(caza.gameObject, new Color(0.10f, 0.03f, 0.28f), 0.22f, new Color(0.60f, 0.35f, 1f, 0.75f), 0.35f, 0.85f);
        Intro(intro, caza.rectTransform, new Vector2(-260f, 0f), 0.12f, 0.7f);

        var badge = NewUI("InsigniaAR", safe);
        TopLeft(badge, 482f, 168f, 132f, 74f);
        badge.localRotation = Quaternion.Euler(0f, 0f, -7f);
        var badgeImg = badge.gameObject.AddComponent<Image>();
        badgeImg.sprite = pill;
        badgeImg.type = Image.Type.Sliced;
        badgeImg.color = new Color(1f, 0.32f, 0.82f);
        badgeImg.raycastTarget = false;
        var badgeTxt = Label(badge, "Texto", "AR", 52, new Color(0.18f, 0.02f, 0.14f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Stretch(badgeTxt.rectTransform);
        var badgeCg = badge.gameObject.AddComponent<CanvasGroup>();
        intro.Add(new MainMenuController.IntroItem { rect = badge, group = badgeCg, offset = new Vector2(0f, 90f), delay = 0.55f, duration = 0.6f });

        var fant = Label(safe, "TituloFantasmas", "FANTASMAS", 172, Color.white, TextAlignmentOptions.Left);
        TopLeft(fant.rectTransform, 112f, 250f, 1180f, 200f);
        fant.enableVertexGradient = true;
        fant.colorGradient = new VertexGradient(Color.white, Color.white, cyan, new Color(0.8f, 0.5f, 1f));
        Glow(fant.gameObject, new Color(0.05f, 0.02f, 0.2f), 0.2f, new Color(0.30f, 0.95f, 1f, 0.55f), 0.45f, 0.9f);
        Intro(fant.rectTransform, fant.rectTransform, intro, new Vector2(-340f, 0f), 0.22f, 0.8f);

        var sub = Label(safe, "Subtitulo", "¡Atrapa a los fantasmas de tu cuarto!", 44, new Color(0.88f, 0.80f, 1f), TextAlignmentOptions.Left);
        sub.fontStyle = FontStyles.Normal;
        TopLeft(sub.rectTransform, 126f, 452f, 1100f, 60f);
        Intro(intro, sub.rectTransform, new Vector2(-200f, 0f), 0.4f, 0.7f);

        // ----- boton JUGAR -----
        var play = NewUI("BotonJugar", safe);
        TopLeft(play, 120f, 556f, 640f, 180f);
        var hit = play.gameObject.AddComponent<Image>(); // area tactil invisible
        hit.color = new Color(0f, 0f, 0f, 0f);
        var aura = NewUI("Aura", play);
        CazaSceneBuilder.Place(aura, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 420f));
        var auraImg = aura.gameObject.AddComponent<Image>();
        auraImg.sprite = glow;
        auraImg.color = new Color(0.30f, 1f, 0.65f, 0.55f);
        auraImg.raycastTarget = false;
        var body = NewUI("Cuerpo", play);
        CazaSceneBuilder.Stretch(body);
        var bodyImg = body.gameObject.AddComponent<Image>();
        bodyImg.sprite = playBtn;
        bodyImg.raycastTarget = false;
        var icon = NewUI("Icono", play);
        CazaSceneBuilder.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(-190f, 0f), new Vector2(86f, 86f));
        var iconImg = icon.gameObject.AddComponent<Image>();
        iconImg.sprite = triangle;
        iconImg.color = new Color(0.03f, 0.14f, 0.12f);
        iconImg.raycastTarget = false;
        var playTxt = Label(play, "Texto", "JUGAR", 92, new Color(0.03f, 0.14f, 0.12f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Place(playTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(55f, 4f), new Vector2(430f, 130f));
        var playBtnComp = play.gameObject.AddComponent<MenuButton>();
        playBtnComp.glow = auraImg;
        playBtnComp.idlePulse = 0.025f;
        var playCg = play.gameObject.AddComponent<CanvasGroup>();
        intro.Add(new MainMenuController.IntroItem { rect = play, group = playCg, offset = new Vector2(0f, -120f), delay = 0.6f, duration = 0.7f });

        // ----- boton secundario COMO JUGAR (repite el tutorial) -----
        var how = NewUI("BotonComoJugar", safe);
        TopLeft(how, 780f, 591f, 320f, 110f);
        var howImg = how.gameObject.AddComponent<Image>();
        howImg.sprite = panel;
        howImg.type = Image.Type.Sliced;
        howImg.color = Color.white;
        var howTxt = Label(how, "Texto", "CÓMO JUGAR", 38, new Color(0.85f, 0.8f, 1f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Stretch(howTxt.rectTransform);
        var howBtn = how.gameObject.AddComponent<MenuButton>();
        howBtn.idlePulse = 0f;
        var howCg = how.gameObject.AddComponent<CanvasGroup>();
        intro.Add(new MainMenuController.IntroItem { rect = how, group = howCg, offset = new Vector2(0f, -120f), delay = 0.7f, duration = 0.7f });

        // ----- tarjeta de estadisticas -----
        var card = NewUI("Tarjeta", safe);
        TopLeft(card, 120f, 786f, 980f, 176f);
        var cardImg = card.gameObject.AddComponent<Image>();
        cardImg.sprite = panel;
        cardImg.type = Image.Type.Sliced;
        cardImg.raycastTarget = false;
        var cardCg = card.gameObject.AddComponent<CanvasGroup>();
        intro.Add(new MainMenuController.IntroItem { rect = card, group = cardCg, offset = new Vector2(0f, -140f), delay = 0.8f, duration = 0.7f });

        Color lab = new Color(0.72f, 0.66f, 0.92f);
        // columna 1: rango
        var rankLab = Label(card, "RangoEtiqueta", "RANGO", 22, lab, TextAlignmentOptions.Left, 6f);
        TopLeft(rankLab.rectTransform, 38f, 16f, 300f, 30f);
        var rankTxt = Label(card, "RangoNombre", "APRENDIZ", 54, Color.white, TextAlignmentOptions.Left);
        TopLeft(rankTxt.rectTransform, 34f, 40f, 330f, 70f);
        var track = NewUI("RangoBarra", card);
        TopLeft(track, 38f, 116f, 300f, 14f);
        var trackImg = track.gameObject.AddComponent<Image>();
        trackImg.sprite = pill;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(1f, 1f, 1f, 0.14f);
        trackImg.raycastTarget = false;
        var fillRt = NewUI("Relleno", track);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0.001f, 1f);
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        var fillImg = fillRt.gameObject.AddComponent<Image>();
        fillImg.sprite = pill;
        fillImg.type = Image.Type.Sliced;
        fillImg.raycastTarget = false;
        var nextTxt = Label(card, "RangoSiguiente", "Faltan 0", 22, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.Left);
        nextTxt.fontStyle = FontStyles.Normal;
        TopLeft(nextTxt.rectTransform, 38f, 136f, 330f, 30f);

        Divider(card, 376f);

        // columna 2: mejor puntaje
        var scoreLab = Label(card, "PuntajeEtiqueta", "MEJOR PUNTAJE", 22, lab, TextAlignmentOptions.Left, 6f);
        TopLeft(scoreLab.rectTransform, 408f, 16f, 300f, 30f);
        var scoreTxt = Label(card, "PuntajeValor", "0", 76, new Color(1f, 0.86f, 0.32f), TextAlignmentOptions.Left);
        TopLeft(scoreTxt.rectTransform, 404f, 52f, 300f, 100f);
        Glow(scoreTxt.gameObject, new Color(0.18f, 0.08f, 0.02f), 0.14f, new Color(1f, 0.7f, 0.1f, 0.5f), 0.3f, 0.8f);

        Divider(card, 720f);

        // columna 3: mejor racha
        var comboLab = Label(card, "RachaEtiqueta", "MEJOR RACHA", 22, lab, TextAlignmentOptions.Left, 6f);
        TopLeft(comboLab.rectTransform, 752f, 16f, 220f, 30f);
        var comboTxt = Label(card, "RachaValor", "x0", 76, cyan, TextAlignmentOptions.Left);
        TopLeft(comboTxt.rectTransform, 748f, 52f, 220f, 100f);
        Glow(comboTxt.gameObject, new Color(0.02f, 0.10f, 0.14f), 0.14f, new Color(0.2f, 1f, 0.9f, 0.5f), 0.3f, 0.8f);

        // ----- aviso -----
        var notice = Label(safe, "Aviso", "Cuidado con tu entorno mientras juegas   ·   Juega en un lugar con buena luz", 28, new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.Left);
        notice.fontStyle = FontStyles.Normal;
        TopLeft(notice.rectTransform, 126f, 988f, 1500f, 40f);
        var noticeCg = notice.gameObject.AddComponent<CanvasGroup>();
        intro.Add(new MainMenuController.IntroItem { rect = notice.rectTransform, group = noticeCg, offset = new Vector2(0f, -40f), delay = 1.1f, duration = 0.6f });

        // ----- fundido negro (encima de todo) -----
        var fade = NewUI("Fundido", frontRect);
        CazaSceneBuilder.Stretch(fade);
        var fadeImg = fade.gameObject.AddComponent<Image>();
        fadeImg.color = Color.black;
        fadeImg.raycastTarget = false;
        var fadeCg = fade.gameObject.AddComponent<CanvasGroup>();
        fadeCg.blocksRaycasts = false;
        fadeCg.interactable = false;

        // ----- controladores -----
        var ctrlGo = new GameObject("MainMenuController");
        var ctrl = ctrlGo.AddComponent<MainMenuController>();
        ctrl.bestScoreText = scoreTxt;
        ctrl.bestComboText = comboTxt;
        ctrl.rankText = rankTxt;
        ctrl.rankNextText = nextTxt;
        ctrl.rankFill = fillRt;
        ctrl.rankFillImage = fillImg;
        ctrl.fader = fadeCg;
        ctrl.intro = intro.ToArray();
        UnityEventTools.AddPersistentListener(playBtnComp.onClick, ctrl.Play);
        UnityEventTools.AddPersistentListener(howBtn.onClick, ctrl.PlayWithTutorial);

        var amb = ctrlGo.AddComponent<MenuAmbience>();
        amb.cam = cam;
        amb.backdrop = backRect;
        amb.glowSprite = glow;
        amb.ghostSprite = ghost;
        amb.beams = beams.ToArray();
        amb.halo = haloImg;
        amb.hero = hero;
        amb.title = fant;

        EditorSceneManager.SaveScene(scene, MenuPath);
    }

    // Fantasma 3D del menu: modelo "Spooky Ghost (1)" sin accesorios, centrado en su raiz.
    internal static Transform BuildHero()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(CazaPhase2Builder.GhostModelPath);
        var root = new GameObject("Fantasma3D");
        if (src == null)
        {
            Debug.LogWarning("[Cazafantasmas] No encuentro el modelo del fantasma; el menu quedara sin fantasma 3D: " + CazaPhase2Builder.GhostModelPath);
            return root.transform;
        }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(src);
        model.name = "Modelo";
        model.transform.SetParent(root.transform, false);
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            foreach (var key in CazaPhase2Builder.AllProps)
                if (t != model.transform && n.Contains(key)) { t.gameObject.SetActive(false); break; }
        }
        var rends = model.GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            model.transform.localPosition -= b.center;
        }
        root.transform.position = new Vector3(1.6f, 0f, 0f);
        root.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
        root.transform.localScale = Vector3.one * 1.15f;
        return root.transform;
    }

    internal static void SetupScaler(GameObject canvasGo)
    {
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f); // horizontal
        scaler.matchWidthOrHeight = 1f; // ajusta por ALTURA: en telefonos mas anchos que 16:9 nada se corta abajo
    }

    static void EnsureInBuildSettings()
    {
        var list = EditorBuildSettings.scenes.ToList();
        list.RemoveAll(s => s.path == MenuPath);
        list.Insert(0, new EditorBuildSettingsScene(MenuPath, true));
        if (!list.Any(s => s.path == GamePath) && AssetDatabase.LoadAssetAtPath<SceneAsset>(GamePath) != null)
            list.Add(new EditorBuildSettingsScene(GamePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // =====================================================================
    // HELPERS DE UI
    // =====================================================================
    static RectTransform NewUI(string name, Transform parent) { return CazaSceneBuilder.NewUI(name, parent); }

    // posicion desde la esquina superior izquierda del padre (x hacia la derecha, y hacia abajo)
    internal static void TopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    internal static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, float spacing = 0f)
    {
        var t = CazaSceneBuilder.NewText(name, parent, text, size, color);
        t.alignment = align;
        t.characterSpacing = spacing;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    internal static void Glow(GameObject go, Color outline, float outlineWidth, Color underlay, float dilate, float softness)
    {
        var g = go.AddComponent<TextGlow>();
        g.outlineColor = outline;
        g.outlineWidth = outlineWidth;
        g.underlay = true;
        g.underlayColor = underlay;
        g.underlayDilate = dilate;
        g.underlaySoftness = softness;
    }

    static void Intro(List<MainMenuController.IntroItem> list, RectTransform rt, Vector2 offset, float delay, float duration)
    {
        Intro(rt, rt, list, offset, delay, duration);
    }

    static void Intro(RectTransform owner, RectTransform rt, List<MainMenuController.IntroItem> list, Vector2 offset, float delay, float duration)
    {
        var cg = owner.gameObject.GetComponent<CanvasGroup>();
        if (cg == null) cg = owner.gameObject.AddComponent<CanvasGroup>();
        list.Add(new MainMenuController.IntroItem { rect = rt, group = cg, offset = offset, delay = delay, duration = duration });
    }

    static void Divider(RectTransform card, float x)
    {
        var d = NewUI("Divisor", card);
        TopLeft(d, x, 24f, 2f, 128f);
        var img = d.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.12f);
        img.raycastTarget = false;
    }

    // =====================================================================
    // TEXTURAS
    // =====================================================================
    // border > 0: sprite de 9 cortes (los bordes no se deforman al estirar). Sin compresion para que los degradados no hagan bandas.
    internal static Sprite Spr(string name, int w, int h, int border, Func<float, float, Color> fn)
    {
        var tex = CazaPhase2Builder.SaveTexture(name, w, h, true, TextureWrapMode.Clamp, fn);
        string path = AssetDatabase.GetAssetPath(tex);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.filterMode = FilterMode.Bilinear;
        if (border > 0) imp.spriteBorder = new Vector4(border, border, border, border);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Smooth(float a, float b, float x) { return CazaPhase2Builder.SmoothStep(a, b, x); }

    // fondo: noche violeta con un resplandor a la derecha (detras del fantasma) y un toque verde azulado abajo a la izquierda
    static Color BgPx(float u, float v)
    {
        Color top = new Color(0.025f, 0.015f, 0.08f), mid = new Color(0.12f, 0.055f, 0.26f), bot = new Color(0.035f, 0.025f, 0.11f);
        Color c = v > 0.5f ? Color.Lerp(mid, top, (v - 0.5f) * 2f) : Color.Lerp(bot, mid, v * 2f);
        float dx = (u - 0.77f) * 1.4f, dy = (v - 0.5f) * 1.1f;
        c += new Color(0.20f, 0.09f, 0.42f) * Mathf.Exp(-(dx * dx + dy * dy) * 6f);
        float ex = (u - 0.10f) * 1.4f, ey = (v - 0.02f) * 1.6f;
        c += new Color(0f, 0.22f, 0.28f) * Mathf.Exp(-(ex * ex + ey * ey) * 9f);
        c.a = 1f;
        return c;
    }

    static Color GlowPx(float u, float v)
    {
        float r = CazaPhase2Builder.Radius(u, v);
        return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f));
    }

    static Color VignettePx(float u, float v)
    {
        float r = CazaPhase2Builder.Radius(u, v);
        return new Color(0.02f, 0f, 0.07f, Smooth(0.55f, 1.3f, r) * 0.9f);
    }

    // silueta de fantasma: domo + cuerpo con el borde de abajo en ondas, ojos y boca recortados
    static Color GhostPx(float u, float v)
    {
        float dx = u - 0.5f;
        float d1 = 0.36f - Mathf.Sqrt(dx * dx + (v - 0.60f) * (v - 0.60f));
        float uu = Mathf.Clamp01((u - 0.14f) / 0.72f);
        float yb = 0.20f - 0.07f * Mathf.Abs(Mathf.Sin(3f * Mathf.PI * uu));
        float d2 = Mathf.Min(0.36f - Mathf.Abs(dx), Mathf.Min(v - yb, 0.60f - v));
        float a = Mathf.Clamp01(Mathf.Max(d1, d2) / 0.012f + 0.5f);
        a *= HoleAlpha(u, v, 0.40f, 0.60f, 0.055f, 0.075f);
        a *= HoleAlpha(u, v, 0.60f, 0.60f, 0.055f, 0.075f);
        a *= HoleAlpha(u, v, 0.50f, 0.43f, 0.040f, 0.055f);
        return new Color(1f, 1f, 1f, a);
    }

    static float HoleAlpha(float u, float v, float cx, float cy, float rx, float ry)
    {
        float nd = (Mathf.Sqrt(((u - cx) / rx) * ((u - cx) / rx) + ((v - cy) / ry) * ((v - cy) / ry)) - 1f) * Mathf.Min(rx, ry);
        return Mathf.Clamp01(nd / 0.012f + 0.5f);
    }

    // haz de luz: delgado abajo, ancho y difuso arriba
    static Color BeamPx(float u, float v)
    {
        float w = 0.06f + 0.44f * v;
        float d = Mathf.Abs(u - 0.5f) / w;
        float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f) * Mathf.Pow(1f - v, 0.9f);
        return new Color(1f, 1f, 1f, a);
    }

    // distancia (negativa adentro) a una capsula de w x h px
    static float CapsuleD(float x, float y, float w, float h)
    {
        float r = h * 0.5f;
        float cx = Mathf.Clamp(x, r, w - r);
        float dx = x - cx, dy = y - r;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    // boton JUGAR: capsula verde lima -> cian, brillo arriba, sombra abajo, borde claro
    static Color PlayButtonPx(float u, float v)
    {
        const float W = 640f, H = 180f;
        float d = CapsuleD(u * W, v * H, W, H);
        float a = Mathf.Clamp01(0.5f - d);
        if (a <= 0f) return new Color(0f, 0f, 0f, 0f);
        Color c = Color.Lerp(new Color(0.40f, 1f, 0.50f), new Color(0.12f, 0.86f, 1f), Mathf.SmoothStep(0.1f, 0.9f, u));
        c *= Mathf.Lerp(0.70f, 1.05f, Mathf.Pow(v, 0.9f));
        float inset = -d;
        if (v > 0.52f && inset > 8f) c = Color.Lerp(c, Color.white, (v - 0.52f) / 0.48f * 0.30f);
        if (inset < 5f) c = Color.Lerp(c, Color.white, 0.40f * (1f - inset / 5f));
        c.a = a;
        return c;
    }

    // panel de cristal oscuro con borde fino violeta (9 cortes)
    static Color PanelPx(float u, float v)
    {
        const float S = 128f, R = 40f;
        float x = u * S, y = v * S;
        float qx = Mathf.Abs(x - S * 0.5f) - (S * 0.5f - R);
        float qy = Mathf.Abs(y - S * 0.5f) - (S * 0.5f - R);
        float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - R;
        float a = Mathf.Clamp01(0.5f - d);
        if (a <= 0f) return new Color(0f, 0f, 0f, 0f);
        Color fill = new Color(0.10f + 0.04f * v, 0.065f + 0.03f * v, 0.22f + 0.06f * v, 0.82f);
        float inset = -d;
        if (inset < 3f) fill = Color.Lerp(fill, new Color(0.62f, 0.50f, 1f, 0.75f), 1f - inset / 3f);
        fill.a *= a;
        return fill;
    }

    // capsula blanca con un poco de brillo arriba; se tine con Image.color
    static Color PillPx(float u, float v)
    {
        const float W = 192f, H = 96f;
        float d = CapsuleD(u * W, v * H, W, H);
        float a = Mathf.Clamp01(0.5f - d);
        float shade = Mathf.Lerp(0.82f, 1f, v);
        return new Color(shade, shade, shade, a);
    }

    // triangulo de "play" apuntando a la derecha
    static Color TrianglePx(float u, float v)
    {
        Vector2 A = new Vector2(0.30f, 0.14f), B = new Vector2(0.30f, 0.86f), C = new Vector2(0.86f, 0.50f);
        Vector2 p = new Vector2(u, v);
        float d = Mathf.Min(Edge(A, C, p), Mathf.Min(Edge(C, B, p), Edge(B, A, p)));
        return new Color(1f, 1f, 1f, Mathf.Clamp01(d * 128f + 0.5f));
    }

    // distancia con signo (positiva adentro si el triangulo va en sentido antihorario)
    static float Edge(Vector2 a, Vector2 b, Vector2 p)
    {
        Vector2 e = b - a;
        return (e.x * (p.y - a.y) - e.y * (p.x - a.x)) / e.magnitude;
    }
}
