using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

// Menu: Cazafantasmas > 3 - Preparar Fase 2
// Genera texturas, materiales, particulas, el prefab del Fantasmita y arma el HUD + haz en la escena Game.
// Se puede ejecutar varias veces sin problema (reemplaza lo que creo antes).
public static class CazaPhase2Builder
{
    internal const string TexDir = "Assets/Art/Textures";
    internal const string MatDir = "Assets/Art/Materials";
    internal const string FxDir = "Assets/Prefabs/FX";
    internal const string GhostPrefabPath = "Assets/Prefabs/Ghost_Fantasmita.prefab";
    const string GamePath = "Assets/Scenes/Game.unity";
    internal const string GhostModelPath ="Assets/Spooky Ghost Lite/Prefabs/Spooky Ghost (1).prefab";
    internal const float GhostScale = 0.3f; // el modelo mide ~1.5 m: lo achicamos a ~0.45 m para un cuarto real

    [MenuItem("Cazafantasmas/3 - Preparar Fase 2")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // El juego es HORIZONTAL: se fija la orientacion y se regenera el menu principal en horizontal.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        CazaSceneBuilder.BuildAll();

        EnsureFolder("Assets", "Art");
        EnsureFolder("Assets/Art", "Textures");
        EnsureFolder("Assets/Art", "Materials");
        EnsureFolder("Assets/Prefabs", "FX");

        // ---- texturas ----
        var ring = SaveTexture("Ring", 256, 256, true, TextureWrapMode.Clamp, (u, v) => RingPx(u, v, 0.05f));
        var ringThick = SaveTexture("RingThick", 256, 256, true, TextureWrapMode.Clamp, (u, v) => RingPx(u, v, 0.14f));
        var disc = SaveTexture("Disc", 256, 256, true, TextureWrapMode.Clamp, (u, v) =>
        {
            float r = Radius(u, v);
            return new Color(1f, 1f, 1f, Mathf.Clamp01((0.97f - r) / 0.03f));
        });
        var vignette = SaveTexture("Vignette", 256, 256, true, TextureWrapMode.Clamp, (u, v) =>
        {
            float r = Radius(u, v);
            return new Color(0.08f, 0.02f, 0.22f, SmoothStep(0.45f, 1.15f, r) * 0.8f);
        });
        var softDot = SaveTexture("SoftDot", 64, 64, false, TextureWrapMode.Clamp, (u, v) =>
        {
            float r = Radius(u, v);
            float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2f);
            return new Color(1f, 1f, 1f, a);
        });
        var beamGlow = SaveTexture("BeamGlow", 8, 64, false, TextureWrapMode.Clamp, (u, v) =>
        {
            float d = Mathf.Abs(v - 0.5f) * 2f;
            return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.5f));
        });

        // ---- materiales (aditivos, se ven brillantes) ----
        var beamMat = MakeAdditiveMaterial("BeamMat", beamGlow);
        var particleMat = MakeAdditiveMaterial("ParticleGlow", softDot);

        // ---- particulas ----
        var burstPrefab = BuildCaptureBurst(particleMat);
        var impactPrefab = BuildBeamImpact(particleMat);

        // ---- prefab del fantasma ----
        var ghostPrefab = BuildGhostPrefab(ringThick, burstPrefab);
        if (ghostPrefab == null) return;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ---- escena Game ----
        BuildGameScene(ghostPrefab, impactPrefab, beamMat, ring, ringThick, disc, vignette);

        Debug.Log("[Cazafantasmas] Fase 2 lista. Ahora ejecuta el menu 'Cazafantasmas > 4 - Preparar Fase 3' (agrega portales y spawner).");
    }

    // ===================== texturas =====================
    internal static float Radius(float u, float v)
    {
        float dx = u - 0.5f, dy = v - 0.5f;
        return Mathf.Sqrt(dx * dx + dy * dy) * 2f;
    }

    internal static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    internal static Color RingPx(float u, float v, float thickness)
    {
        float r = Radius(u, v);
        const float outer = 0.97f, aa = 0.02f;
        float a = Mathf.Clamp01((outer - r) / aa) * Mathf.Clamp01((r - (outer - thickness)) / aa);
        return new Color(1f, 1f, 1f, a);
    }

    // pixelsPerUnit: para sprites del mundo (SpriteRenderer) 256 px = 1 metro/unidad; para UI da igual.
    internal static Texture2D SaveTexture(string name, int w, int h, bool sprite, TextureWrapMode wrap, Func<float, float, Color> fn, float pixelsPerUnit = 100f)
    {
        string path = TexDir + "/" + name + ".png";
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                t.SetPixel(x, y, fn((x + 0.5f) / w, (y + 0.5f) / h));
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        if (sprite) imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = wrap;
        if (sprite)
        {
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;   // un cuadrado completo (el "tight" recorta los bordes suaves)
            s.spritePixelsPerUnit = pixelsPerUnit;
            imp.SetTextureSettings(s);
        }
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    internal static Sprite SpriteOf(Texture2D tex)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(tex));
    }

    // ===================== materiales =====================
    internal static Material MakeAdditiveMaterial(string name, Texture2D tex)
    {
        string path = MatDir + "/" + name + ".mat";
        Shader sh = Shader.Find("Mobile/Particles/Additive");
        if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Additive");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = sh;
        mat.mainTexture = tex;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ===================== particulas =====================
    internal static ParticleSystem NewParticleSystem(string name, Material mat, out GameObject go)
    {
        go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // hay que detenerlo antes de cambiar duracion
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    internal static Gradient FadeOut()
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static GameObject BuildCaptureBurst(Material mat)
    {
        var ps = NewParticleSystem("CaptureBurst", mat, out var go);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 1f, 0.9f), Color.white);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.1f;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.12f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeOut();

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        return SavePrefab(go, FxDir + "/CaptureBurst.prefab");
    }

    static GameObject BuildBeamImpact(Material mat)
    {
        var ps = NewParticleSystem("BeamImpact", mat, out var go);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 1f, 0.9f), Color.white);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = 40f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.05f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeOut();

        return SavePrefab(go, FxDir + "/BeamImpact.prefab");
    }

    internal static GameObject SavePrefab(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ===================== prefab del fantasma =====================
    static GameObject BuildGhostPrefab(Texture2D ringTex, GameObject burstPrefab)
    {
        return BuildGhostPrefab(ringTex, burstPrefab, GhostModelPath, GhostPrefabPath, GhostScale);
    }

    // Tambien lo usan los menus de las fases siguientes para crear los otros tipos de fantasma.
    // Los 12 modelos de "Spooky Ghost Lite" son el mismo fantasma con accesorios (Witch_Hat, Axe, Devil_head = cuernos).
    // Por defecto se esconden todos para que se vea un fantasma limpio; "hide" permite dejar alguno.
    internal static readonly string[] AllProps = { "hat", "axe", "devil" };

    internal static GameObject BuildGhostPrefab(Texture2D ringTex, GameObject burstPrefab, string modelPath, string prefabPath, float modelScale, string[] hide = null)
    {
        if (hide == null) hide = AllProps;
        var modelSrc = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelSrc == null)
        {
            Debug.LogError("[Cazafantasmas] No encuentro el modelo: " + modelPath);
            return null;
        }

        var root = new GameObject("Ghost");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelSrc);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * modelScale;

        // Nodos del modelo (Spooky Ghost): Body1 > Axe (> Devil_head1, Devil_head2: los CUERNOS son hijos del hacha), Flower,
        // Skeletan_Ghost (la calavera), Witch_Hat, Spider_Leg1-6.
        //  - "axe": solo se apaga la MALLA del hacha (si se desactivara el nodo, se irian tambien los cuernos que cuelgan de el)
        //  - "+devil": FUERZA a mostrar los cuernos (y los nodos padre que hagan falta), aunque el prefab original los traiga apagados
        //  - cualquier otra clave: desactiva el nodo
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t == model.transform) continue;
            string n = t.name.ToLowerInvariant();
            foreach (var key in hide)
            {
                if (key.StartsWith("+"))
                {
                    if (!n.Contains(key.Substring(1))) continue;
                    for (var p = t; p != null && p != model.transform; p = p.parent) p.gameObject.SetActive(true);
                    break;
                }
                if (!n.Contains(key)) continue;
                if (key == "axe")
                {
                    foreach (var r in t.GetComponents<Renderer>()) r.enabled = false;
                }
                else t.gameObject.SetActive(false);
                break;
            }
        }

        // Centramos el modelo para que el origen del fantasma sea su centro (la mira y el aro dependen de esto)
        float radius = 0.35f;
        var rends = System.Array.FindAll(model.GetComponentsInChildren<Renderer>(), r => r.enabled);   // sin contar mallas apagadas (el hacha)
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            model.transform.localPosition -= b.center; // root esta en el origen y sin rotar
            radius = Mathf.Max(b.extents.x, Mathf.Max(b.extents.y, b.extents.z)) + 0.1f;
        }

        // Aro de captura (Canvas en el mundo)
        var cGo = new GameObject("Ring", typeof(RectTransform));
        cGo.transform.SetParent(root.transform, false);
        var canvas = cGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var crt = cGo.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(200f, 200f);
        crt.localScale = Vector3.one * (radius * 2.2f / 200f);

        var sprite = SpriteOf(ringTex);
        var bg = CazaSceneBuilder.NewUI("Fondo", crt);
        CazaSceneBuilder.Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = sprite;
        bgImg.color = new Color(1f, 1f, 1f, 0.2f);
        bgImg.raycastTarget = false;

        var fill = CazaSceneBuilder.NewUI("Relleno", crt);
        CazaSceneBuilder.Stretch(fill);
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = sprite;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Radial360;
        fillImg.fillOrigin = (int)Image.Origin360.Top;
        fillImg.fillClockwise = true;
        fillImg.fillAmount = 0f;
        fillImg.raycastTarget = false;
        canvas.enabled = false;

        var ghost = root.AddComponent<Ghost>();
        ghost.model = model.transform;
        ghost.ringCanvas = canvas;
        ghost.ringFill = fillImg;
        ghost.captureBurstPrefab = burstPrefab;
        ghost.hitRadius = radius;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ===================== escena Game =====================
    static void BuildGameScene(GameObject ghostPrefab, GameObject impactPrefab, Material beamMat,
                               Texture2D ring, Texture2D ringThick, Texture2D disc, Texture2D vignette)
    {
        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);

        // limpiar lo que hayamos creado antes
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "HUD" || root.name == "GameSystems") Object.DestroyImmediate(root);

        EnsureEventSystem();

        // ----- HUD -----
        var hudGo = new GameObject("HUD");
        var canvas = hudGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hudGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); // horizontal
        scaler.matchWidthOrHeight = 1f; // ajusta por ALTURA: en telefonos mas anchos que 16:9 nada se corta abajo
        hudGo.AddComponent<GraphicRaycaster>();
        var hud = hudGo.GetComponent<RectTransform>();

        // velo oscuro + vineta (ambiente embrujado)
        var velo = CazaSceneBuilder.NewUI("Velo", hud);
        CazaSceneBuilder.Stretch(velo);
        var veloImg = velo.gameObject.AddComponent<Image>();
        veloImg.color = new Color(0.1f, 0.04f, 0.25f, 0.2f);
        veloImg.raycastTarget = false;

        var vig = CazaSceneBuilder.NewUI("Vineta", hud);
        CazaSceneBuilder.Stretch(vig);
        var vigImg = vig.gameObject.AddComponent<Image>();
        vigImg.sprite = SpriteOf(vignette);
        vigImg.raycastTarget = false;

        // mira
        var reticleRt = CazaSceneBuilder.NewUI("Mira", hud);
        CazaSceneBuilder.Place(reticleRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
        var reticleImg = reticleRt.gameObject.AddComponent<Image>();
        reticleImg.sprite = SpriteOf(ring);
        reticleImg.raycastTarget = false;
        var dotRt = CazaSceneBuilder.NewUI("Punto", reticleRt);
        CazaSceneBuilder.Place(dotRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14, 14));
        var dotImg = dotRt.gameObject.AddComponent<Image>();
        dotImg.sprite = SpriteOf(disc);
        dotImg.raycastTarget = false;

        // puntaje y pista
        var scoreLabel = CazaSceneBuilder.NewText("PuntosEtiqueta", hud, "PUNTOS", 36, new Color(0.8f, 0.7f, 1f, 0.9f));
        CazaSceneBuilder.Place(scoreLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -45), new Vector2(500, 45));
        var score = CazaSceneBuilder.NewText("Puntaje", hud, "0", 96, new Color(1f, 0.92f, 0.35f));
        CazaSceneBuilder.Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -115), new Vector2(600, 120));
        var hint = CazaSceneBuilder.NewText("Pista", hud, "", 44, Color.white);
        CazaSceneBuilder.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(1500, 80));

        // boton del haz (abajo a la derecha) con aro de energia
        var btnRt = CazaSceneBuilder.NewUI("BotonHaz", hud);
        CazaSceneBuilder.Place(btnRt, new Vector2(1f, 0f), new Vector2(-230, 230), new Vector2(240, 240));
        var btnImg = btnRt.gameObject.AddComponent<Image>();
        btnImg.sprite = SpriteOf(disc);
        btnImg.color = new Color(0.1f, 0.9f, 0.8f, 0.55f);
        var hold = btnRt.gameObject.AddComponent<HoldButton>();
        hold.tint = btnImg;
        hold.idleColor = btnImg.color;

        var ringBg = CazaSceneBuilder.NewUI("EnergiaFondo", btnRt);
        CazaSceneBuilder.Place(ringBg, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
        var ringBgImg = ringBg.gameObject.AddComponent<Image>();
        ringBgImg.sprite = SpriteOf(ringThick);
        ringBgImg.color = new Color(1f, 1f, 1f, 0.2f);
        ringBgImg.raycastTarget = false;

        var energyRt = CazaSceneBuilder.NewUI("Energia", btnRt);
        CazaSceneBuilder.Place(energyRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
        var energyImg = energyRt.gameObject.AddComponent<Image>();
        energyImg.sprite = SpriteOf(ringThick);
        energyImg.type = Image.Type.Filled;
        energyImg.fillMethod = Image.FillMethod.Radial360;
        energyImg.fillOrigin = (int)Image.Origin360.Top;
        energyImg.fillClockwise = false;
        energyImg.fillAmount = 1f;
        energyImg.raycastTarget = false;

        var btnTxt = CazaSceneBuilder.NewText("Texto", btnRt, "HAZ", 64, new Color(0.03f, 0.1f, 0.12f));
        CazaSceneBuilder.Stretch(btnTxt.rectTransform);

        // flash de pantalla (siempre al final para que quede encima)
        var flashRt = CazaSceneBuilder.NewUI("Flash", hud);
        CazaSceneBuilder.Stretch(flashRt);
        var flashImg = flashRt.gameObject.AddComponent<Image>();
        flashImg.color = new Color(1f, 1f, 1f, 0f);
        flashImg.raycastTarget = false;

        var hudCtrl = hudGo.AddComponent<GameHUD>();
        hudCtrl.scoreText = score;
        hudCtrl.hintText = hint;

        // ----- sistemas de juego -----
        var sys = new GameObject("GameSystems");

        var lineGo = new GameObject("HazLinea");
        lineGo.transform.SetParent(sys.transform, false);
        var line = lineGo.AddComponent<LineRenderer>();
        line.sharedMaterial = beamMat;
        line.positionCount = 16;
        line.useWorldSpace = true;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.View;
        line.numCapVertices = 4;
        line.widthMultiplier = 0.07f;
        line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.7f));
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(0.3f, 1f, 0.9f), 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        line.colorGradient = grad;
        line.enabled = false;

        var impact = (GameObject)PrefabUtility.InstantiatePrefab(impactPrefab);
        impact.transform.SetParent(sys.transform, false);

        var beam = sys.AddComponent<CaptureBeam>();
        beam.button = hold;
        beam.line = line;
        beam.impactFx = impact.GetComponent<ParticleSystem>();
        beam.energyFill = energyImg;
        beam.reticle = reticleImg;

        var fx = sys.AddComponent<ScreenFX>();
        fx.flash = flashImg;

        // El spawner de fantasmas (portales) lo agrega el menu "4 - Preparar Fase 3".

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // La escena Game es AR: el XR Ray Interactor de la plantilla exige XRUIInputModule en el EventSystem
    // (y desactiva InputSystemUIInputModule si lo encuentra). XRUIInputModule tambien maneja tacto y mouse,
    // asi que ese es el que dejamos. Se quita cualquier otro modulo para que no choquen.
    static void EnsureEventSystem()
    {
        var es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();

        foreach (var m in es.GetComponents<BaseInputModule>())
            if (!(m is XRUIInputModule)) Object.DestroyImmediate(m);

        if (es.GetComponent<XRUIInputModule>() == null)
            es.gameObject.AddComponent<XRUIInputModule>();
    }

    internal static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
