using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Menu: Cazafantasmas > 9 - Preparar escaneo y tutorial (Fase 7)
// Agrega a la escena Game: la pantalla de escaneo (marco, linea que barre, telefono, barra de progreso) y el
// tutorial por pasos (tarjeta, aro sobre la mira, aro y flecha sobre el boton HAZ, boton OMITIR).
// Requiere haber ejecutado los menus 3 al 8. Se puede repetir sin problema.
// Si se re-ejecuta el menu 3 (que reconstruye el HUD), hay que repetir tambien el 4, 5, 6, 7 y este.
public static class CazaPhase7ScanBuilder
{
    const string GamePath = "Assets/Scenes/Game.unity";
    const string TexDir = "Assets/Art/Textures/";
    static readonly Color Cyan = new Color(0.35f, 1f, 0.9f);

    [MenuItem("Cazafantasmas/9 - Preparar escaneo y tutorial (Fase 7)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // ---- recursos: los del menu (menu 8) y de la Fase 2 ----
        var panel = Load("MenuPanel");
        var pill = Load("MenuPill");
        var glow = Load("MenuGlow");
        var triangle = Load("MenuPlayIcon");
        var ring = Load("Ring");
        var ringThick = Load("RingThick");
        var disc = Load("Disc");
        if (panel == null || pill == null || glow == null || triangle == null || ring == null || ringThick == null || disc == null)
        {
            Debug.LogError("[Cazafantasmas] Faltan texturas. Ejecuta antes el menu '8 - Crear menu principal (Fase 7)' (y los de las fases anteriores).");
            return;
        }

        // ---- texturas nuevas ----
        var corner = CazaPhase7MenuBuilder.Spr("ScanCorner", 128, 128, 0, CornerPx);
        var phoneSpr = CazaPhase7MenuBuilder.Spr("ScanPhone", 96, 176, 0, PhonePx);
        var line = CazaPhase7MenuBuilder.Spr("ScanLine", 256, 64, 0, LinePx);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ---- escena Game ----
        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
        GameObject hudGo = null, sys = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "HUD") hudGo = root;
            else if (root.name == "GameSystems") sys = root;
        }
        var beam = sys != null ? sys.GetComponent<CaptureBeam>() : null;
        if (hudGo == null || beam == null)
        {
            Debug.LogError("[Cazafantasmas] Falta el HUD o el CaptureBeam en la escena Game. Ejecuta primero los menus 3 al 7.");
            return;
        }
        var hud = (RectTransform)hudGo.transform;

        // El HUD escala por ALTURA (1080): en telefonos mas anchos que 16:9 antes se cortaba lo de abajo.
        var hudScaler = hudGo.GetComponent<CanvasScaler>();
        if (hudScaler != null) hudScaler.matchWidthOrHeight = 1f;

        foreach (var n in new[] { "Escaneo", "Tutorial" })
        {
            var old = hud.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        BuildTutorial(hud, beam, panel, pill, disc, ring, ringThick, triangle);
        BuildScan(hud, panel, pill, glow, corner, phoneSpr, line);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Cazafantasmas] Escaneo y tutorial listos en la escena Game. Dale Play (Game view 1920x1080). " +
                  "Para volver a ver el tutorial: menu principal > COMO JUGAR (o Edit > Clear All PlayerPrefs).");
    }

    static Sprite Load(string name) { return AssetDatabase.LoadAssetAtPath<Sprite>(TexDir + name + ".png"); }

    // Pone un elemento justo antes de la pantalla de fin / el flash.
    static void BeforeOverlay(RectTransform hud, RectTransform rt)
    {
        var stop = hud.Find("FinPartida");
        if (stop == null) stop = hud.Find("Flash");
        if (stop != null) rt.SetSiblingIndex(stop.GetSiblingIndex());
    }

    static Image Img(RectTransform rt, Sprite s, Color c, bool sliced = false)
    {
        var i = rt.gameObject.AddComponent<Image>();
        i.sprite = s;
        i.color = c;
        i.raycastTarget = false;
        if (sliced) i.type = Image.Type.Sliced;
        return i;
    }

    // =====================================================================
    //  PANTALLA DE ESCANEO
    // =====================================================================
    static void BuildScan(RectTransform hud, Sprite panel, Sprite pill, Sprite glow, Sprite corner, Sprite phoneSpr, Sprite line)
    {
        var root = CazaSceneBuilder.NewUI("Escaneo", hud);
        CazaSceneBuilder.Stretch(root);
        var cg = root.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;
        var screen = root.gameObject.AddComponent<ScanScreen>();
        screen.group = cg;

        var veil = CazaSceneBuilder.NewUI("Velo", root);
        CazaSceneBuilder.Stretch(veil);
        Img(veil, null, new Color(0.04f, 0.02f, 0.14f, 0.55f));

        // marco con esquinas
        var frame = CazaSceneBuilder.NewUI("Marco", root);
        CazaSceneBuilder.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1000f, 460f));
        screen.frame = frame;

        var scanLine = CazaSceneBuilder.NewUI("Linea", frame);
        CazaSceneBuilder.Place(scanLine, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 90f));
        Img(scanLine, line, new Color(0.35f, 1f, 0.9f, 0.85f));
        screen.scanLine = scanLine;

        var phone = CazaSceneBuilder.NewUI("Telefono", frame);
        CazaSceneBuilder.Place(phone, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 220f));
        Img(phone, phoneSpr, new Color(1f, 1f, 1f, 0.95f));
        screen.phone = phone;

        // esquinas: sprite "arriba-izquierda" girado para cada esquina (pivote en la esquina)
        var corners = new RectTransform[4];
        Vector2[] anchors = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0) };
        float[] rots = { 0f, -90f, 180f, 90f };
        string[] names = { "EsquinaSI", "EsquinaSD", "EsquinaID", "EsquinaII" };
        for (int i = 0; i < 4; i++)
        {
            var c = CazaSceneBuilder.NewUI(names[i], frame);
            c.anchorMin = c.anchorMax = anchors[i];
            c.pivot = new Vector2(0f, 1f);
            c.anchoredPosition = Vector2.zero;
            c.sizeDelta = new Vector2(120f, 120f);
            c.localRotation = Quaternion.Euler(0f, 0f, rots[i]);
            Img(c, corner, Cyan);
            corners[i] = c;
        }
        screen.corners = corners;

        // textos
        var title = CazaPhase7MenuBuilder.Label(root, "Titulo", "ESCANEANDO EL CUARTO", 64, Cyan, TextAlignmentOptions.Center, 6f);
        CazaSceneBuilder.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 370f), new Vector2(1500f, 90f));
        CazaPhase7MenuBuilder.Glow(title.gameObject, new Color(0.03f, 0.02f, 0.15f), 0.2f, new Color(0.3f, 0.95f, 1f, 0.55f), 0.35f, 0.85f);
        screen.title = title;

        var instr = CazaPhase7MenuBuilder.Label(root, "Instruccion", "Mueve el teléfono despacio, de lado a lado", 42, Color.white, TextAlignmentOptions.Center);
        instr.fontStyle = FontStyles.Normal;
        CazaSceneBuilder.Place(instr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), new Vector2(1600f, 60f));
        screen.instruction = instr;

        // barra de progreso
        var track = CazaSceneBuilder.NewUI("Barra", root);
        CazaSceneBuilder.Place(track, new Vector2(0.5f, 0.5f), new Vector2(-70f, -290f), new Vector2(760f, 28f));
        Img(track, pill, new Color(1f, 1f, 1f, 0.16f), true);
        var fill = CazaSceneBuilder.NewUI("Relleno", track);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0.001f, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        var fillImg = Img(fill, pill, Cyan, true);
        screen.barFill = fill;
        screen.barFillImage = fillImg;

        var pct = CazaPhase7MenuBuilder.Label(root, "Porcentaje", "0%", 40, Color.white, TextAlignmentOptions.Left);
        CazaSceneBuilder.Place(pct.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(400f, -290f), new Vector2(160f, 54f));
        screen.percent = pct;

        var counter = CazaPhase7MenuBuilder.Label(root, "Contador", "Superficies detectadas: 0", 40, new Color(1f, 0.86f, 0.32f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Place(counter.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -360f), new Vector2(1200f, 56f));
        screen.counter = counter;

        var safety = CazaPhase7MenuBuilder.Label(root, "Seguridad", "Cuidado con tu entorno mientras juegas", 34, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center);
        safety.fontStyle = FontStyles.Normal;
        CazaSceneBuilder.Place(safety.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -430f), new Vector2(1500f, 50f));

        // cartel final "LISTO"
        var ready = CazaPhase7MenuBuilder.Label(root, "Listo", "¡LISTO!", 170, new Color(0.45f, 1f, 0.6f), TextAlignmentOptions.Center);
        CazaSceneBuilder.Place(ready.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1600f, 240f));
        CazaPhase7MenuBuilder.Glow(ready.gameObject, new Color(0.02f, 0.12f, 0.06f), 0.22f, new Color(0.3f, 1f, 0.6f, 0.6f), 0.4f, 0.9f);
        ready.gameObject.SetActive(false);
        screen.readyText = ready;

        BeforeOverlay(hud, root);
    }

    // =====================================================================
    //  TUTORIAL
    // =====================================================================
    static void BuildTutorial(RectTransform hud, CaptureBeam beam, Sprite panel, Sprite pill, Sprite disc, Sprite ring, Sprite ringThick, Sprite triangle)
    {
        var root = CazaSceneBuilder.NewUI("Tutorial", hud);
        CazaSceneBuilder.Stretch(root);
        var tut = root.gameObject.AddComponent<GameTutorial>();
        tut.beam = beam;

        // tarjeta de paso (abajo al centro, lejos de la mira y del boton)
        var card = CazaSceneBuilder.NewUI("Tarjeta", root);
        CazaSceneBuilder.Place(card, new Vector2(0.5f, 0f), new Vector2(0f, 135f), new Vector2(1060f, 196f));
        Img(card, panel, Color.white, true);
        var cardCg = card.gameObject.AddComponent<CanvasGroup>();
        cardCg.alpha = 0f;
        cardCg.blocksRaycasts = false;
        cardCg.interactable = false;
        tut.card = card;
        tut.cardGroup = cardCg;

        var pillRt = CazaSceneBuilder.NewUI("Paso", card);
        CazaPhase7MenuBuilder.TopLeft(pillRt, 30f, 16f, 220f, 42f);
        Img(pillRt, pill, Cyan, true);
        var pillTxt = CazaPhase7MenuBuilder.Label(pillRt, "Texto", "PASO 1 DE 3", 22, new Color(0.02f, 0.12f, 0.12f), TextAlignmentOptions.Center, 2f);
        CazaSceneBuilder.Stretch(pillTxt.rectTransform);
        tut.stepLabel = pillTxt;

        var dots = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var d = CazaSceneBuilder.NewUI("Punto" + (i + 1), card);
            CazaPhase7MenuBuilder.TopLeft(d, 940f + i * 36f, 26f, 22f, 22f);
            dots[i] = Img(d, disc, new Color(1f, 1f, 1f, 0.22f));
        }
        tut.dots = dots;

        var title = CazaPhase7MenuBuilder.Label(card, "Titulo", "¡BUSCA AL FANTASMA!", 52, Color.white, TextAlignmentOptions.Center);
        CazaPhase7MenuBuilder.TopLeft(title.rectTransform, 0f, 64f, 1060f, 70f);
        CazaPhase7MenuBuilder.Glow(title.gameObject, new Color(0.05f, 0.02f, 0.2f), 0.18f, new Color(0.3f, 0.95f, 1f, 0.45f), 0.3f, 0.8f);
        tut.title = title;

        var sub = CazaPhase7MenuBuilder.Label(card, "Subtitulo", "Gira despacio o sigue las flechas de los bordes", 32, new Color(0.88f, 0.82f, 1f), TextAlignmentOptions.Center);
        sub.fontStyle = FontStyles.Normal;
        CazaPhase7MenuBuilder.TopLeft(sub.rectTransform, 0f, 136f, 1060f, 44f);
        tut.subtitle = sub;

        // aro que late sobre la mira
        var retPulse = CazaSceneBuilder.NewUI("PulsoMira", root);
        CazaSceneBuilder.Place(retPulse, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 220f));
        var retImg = Img(retPulse, ring, new Color(1f, 0.85f, 0.3f, 1f));
        retPulse.gameObject.SetActive(false);
        tut.reticlePulse = retImg;

        // aro + flecha sobre el boton HAZ (mismo anclaje que el boton: abajo a la derecha)
        var btnPulse = CazaSceneBuilder.NewUI("PulsoBoton", root);
        CazaSceneBuilder.Place(btnPulse, new Vector2(1f, 0f), new Vector2(-230f, 230f), new Vector2(360f, 360f));
        var aro = CazaSceneBuilder.NewUI("Aro", btnPulse);
        CazaSceneBuilder.Stretch(aro);
        var aroImg = Img(aro, ringThick, new Color(0.4f, 1f, 0.9f, 1f));
        var arrow = CazaSceneBuilder.NewUI("Flecha", btnPulse);
        CazaSceneBuilder.Place(arrow, new Vector2(0.5f, 0.5f), new Vector2(0f, 235f), new Vector2(96f, 96f));
        arrow.localRotation = Quaternion.Euler(0f, 0f, -90f);        // el triangulo mira a la derecha: girado, apunta al boton
        Img(arrow, triangle, new Color(1f, 0.9f, 0.4f, 1f));
        btnPulse.gameObject.SetActive(false);
        tut.buttonPulse = btnPulse.gameObject;
        tut.buttonRing = aroImg;
        tut.buttonArrow = arrow;

        // boton OMITIR (abajo a la izquierda; lo lee TapButton directo del Input System, como el resto de la escena AR)
        var skip = CazaSceneBuilder.NewUI("Omitir", root);
        CazaSceneBuilder.Place(skip, new Vector2(0f, 0f), new Vector2(190f, 80f), new Vector2(260f, 76f));
        Img(skip, panel, new Color(1f, 1f, 1f, 0.9f), true);
        var skipTxt = CazaPhase7MenuBuilder.Label(skip, "Texto", "OMITIR", 32, new Color(0.85f, 0.8f, 1f), TextAlignmentOptions.Center, 3f);
        CazaSceneBuilder.Stretch(skipTxt.rectTransform);
        var tap = skip.gameObject.AddComponent<TapButton>();
        UnityEventTools.AddPersistentListener(tap.onTap, tut.Skip);
        skip.gameObject.SetActive(false);
        tut.skipRoot = skip.gameObject;

        BeforeOverlay(hud, root);
    }

    // =====================================================================
    //  TEXTURAS
    // =====================================================================
    // distancia de un punto a un segmento
    static float SegD(float x, float y, float x1, float y1, float x2, float y2)
    {
        float dx = x2 - x1, dy = y2 - y1;
        float t = Mathf.Clamp01(((x - x1) * dx + (y - y1) * dy) / (dx * dx + dy * dy));
        float px = x1 + t * dx - x, py = y1 + t * dy - y;
        return Mathf.Sqrt(px * px + py * py);
    }

    // esquina de marco (arriba-izquierda), trazo grueso con puntas redondas
    static Color CornerPx(float u, float v)
    {
        float x = u * 128f, y = (1f - v) * 128f;
        float d = Mathf.Min(SegD(x, y, 8f, 8f, 8f, 112f), SegD(x, y, 8f, 8f, 112f, 8f)) - 6.5f;
        return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
    }

    // telefono visto de frente: contorno, pantalla tenue, camarita y barra inferior
    static Color PhonePx(float u, float v)
    {
        const float W = 96f, H = 176f, R = 16f;
        float x = u * W, y = v * H;
        float qx = Mathf.Abs(x - W * 0.5f) - (W * 0.5f - R);
        float qy = Mathf.Abs(y - H * 0.5f) - (H * 0.5f - R);
        float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - R;
        float outer = Mathf.Clamp01(0.5f - d);
        if (outer <= 0f) return new Color(1f, 1f, 1f, 0f);
        float a = d > -6f ? outer : 0.14f * outer;                         // borde macizo, adentro casi transparente
        float cam = Mathf.Clamp01(5f - Mathf.Sqrt((x - 48f) * (x - 48f) + (y - 160f) * (y - 160f)));
        float bar = Mathf.Clamp01(2.5f - Mathf.Abs(y - 12f)) * Mathf.Clamp01(16f - Mathf.Abs(x - 48f));
        return new Color(1f, 1f, 1f, Mathf.Max(a, Mathf.Max(cam * 0.9f, bar * 0.6f)));
    }

    // linea de escaneo: nucleo brillante con resplandor arriba y abajo, se desvanece en los extremos
    static Color LinePx(float u, float v)
    {
        float k = Mathf.Abs(v - 0.5f) * 2f;
        float glow = Mathf.Pow(Mathf.Clamp01(1f - k), 4f);
        float core = Mathf.Clamp01(1f - k * 14f);
        float edge = CazaPhase2Builder.SmoothStep(0f, 0.12f, u) * CazaPhase2Builder.SmoothStep(0f, 0.12f, 1f - u);
        return new Color(1f, 1f, 1f, Mathf.Clamp01(glow * 0.55f + core) * edge);
    }
}
