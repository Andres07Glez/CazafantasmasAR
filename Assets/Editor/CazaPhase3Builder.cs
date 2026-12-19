using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Menu: Cazafantasmas > 4 - Preparar Fase 3
// Crea el portal (texturas + prefab), las flechas de borde de pantalla, y reemplaza el spawner de practica
// por el GhostSpawner en la escena Game. Tambien sube la distancia de sombras de URP (estaba en 3 m).
// Requiere haber ejecutado antes "3 - Preparar Fase 2". Se puede repetir sin problema.
public static class CazaPhase3Builder
{
    const string PortalPrefabPath = "Assets/Prefabs/Portal.prefab";
    const string GhostPrefabPath = "Assets/Prefabs/Ghost_Fantasmita.prefab";
    const string GamePath = "Assets/Scenes/Game.unity";
    const float PortalPpu = 256f;          // 256 px = 1 unidad: el sprite mide justo 1 x 1 m antes de escalarlo
    const float ShadowDistance = 7f;

    [MenuItem("Cazafantasmas/4 - Preparar Fase 3")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var ghostPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GhostPrefabPath);
        var particleMat = AssetDatabase.LoadAssetAtPath<Material>(CazaPhase2Builder.MatDir + "/ParticleGlow.mat");
        if (ghostPrefab == null || particleMat == null)
        {
            Debug.LogError("[Cazafantasmas] Falta material de la Fase 2. Ejecuta primero el menu 'Cazafantasmas > 3 - Preparar Fase 2'.");
            return;
        }

        CazaPhase2Builder.EnsureFolder("Assets", "Art");
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Textures");
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Materials");
        CazaPhase2Builder.EnsureFolder("Assets", "Prefabs");

        // ---- texturas ----
        var swirl = CazaPhase2Builder.SaveTexture("PortalSwirl", 256, 256, true, TextureWrapMode.Clamp, SwirlPx, PortalPpu);
        var glow = CazaPhase2Builder.SaveTexture("PortalGlow", 256, 256, true, TextureWrapMode.Clamp, GlowPx, PortalPpu);
        var hole = CazaPhase2Builder.SaveTexture("PortalHole", 256, 256, true, TextureWrapMode.Clamp, HolePx, PortalPpu);
        var ring = CazaPhase2Builder.SaveTexture("PortalRing", 256, 256, true, TextureWrapMode.Clamp,
            (u, v) => CazaPhase2Builder.RingPx(u, v, 0.05f), PortalPpu);
        var arrow = CazaPhase2Builder.SaveTexture("Arrow", 128, 128, true, TextureWrapMode.Clamp, ArrowPx);

        // ---- material aditivo para los sprites del portal (la textura la pone cada SpriteRenderer) ----
        var additive = CazaPhase2Builder.MakeAdditiveMaterial("PortalAdditive", null);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ---- prefab del portal ----
        var portalPrefab = BuildPortalPrefab(
            CazaPhase2Builder.SpriteOf(hole), CazaPhase2Builder.SpriteOf(glow), CazaPhase2Builder.SpriteOf(swirl),
            CazaPhase2Builder.SpriteOf(ring), additive, particleMat);

        // ---- escena ----
        BuildScene(CazaPhase2Builder.SpriteOf(arrow), portalPrefab.GetComponent<Portal>(), ghostPrefab.GetComponent<Ghost>());

        // ---- sombras: la plantilla las trae a 3 m, y los fantasmas aparecen a 3-5 m ----
        SetShadowDistance(ShadowDistance);

        Debug.Log("[Cazafantasmas] Fase 3 lista. Abre la escena Game y dale Play (espacio = haz). En el editor no hay planos AR: " +
                  "los portales flotan en el aire. Los planos reales solo se prueban en el telefono.");
    }

    // ===================== texturas =====================
    // Remolino de 3 brazos: transparente en el centro (queda un "vacio" oscuro) y en el borde.
    static Color SwirlPx(float u, float v)
    {
        float dx = u - 0.5f, dy = v - 0.5f;
        float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
        if (r >= 1f) return new Color(1f, 1f, 1f, 0f);

        float ang = Mathf.Atan2(dy, dx);
        float band = 0.5f + 0.5f * Mathf.Cos(ang * 3f + r * 8f);
        band = band * band * band;
        float radial = CazaPhase2Builder.SmoothStep(0.04f, 0.3f, r) * (1f - CazaPhase2Builder.SmoothStep(0.78f, 1f, r));
        float a = Mathf.Clamp01(band * radial * 1.4f + radial * 0.06f);
        Color c = Color.Lerp(Color.white, new Color(0.45f, 1f, 0.95f), Mathf.Clamp01(r * 1.2f));
        return new Color(c.r, c.g, c.b, a);
    }

    static Color GlowPx(float u, float v)
    {
        float r = CazaPhase2Builder.Radius(u, v);
        return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f));
    }

    static Color HolePx(float u, float v)
    {
        float r = CazaPhase2Builder.Radius(u, v);
        return new Color(1f, 1f, 1f, Mathf.Clamp01((0.98f - r) / 0.05f));
    }

    // Punta de flecha tipo chevron apuntando hacia arriba.
    static Color ArrowPx(float u, float v)
    {
        float dx = Mathf.Abs(u - 0.5f);
        float y = v;
        const float aa = 0.03f;
        float outer = Mathf.Clamp01((((0.92f - y) * 0.6f) - dx) / aa) * Mathf.Clamp01((y - 0.06f) / aa);
        float inner = Mathf.Clamp01((((0.62f - y) * 0.6f) - dx) / aa);
        return new Color(1f, 1f, 1f, Mathf.Clamp01(outer - inner));
    }

    // ===================== prefab del portal =====================
    static GameObject BuildPortalPrefab(Sprite hole, Sprite glow, Sprite swirl, Sprite ring, Material additive, Material particleMat)
    {
        var root = new GameObject("Portal");
        var portal = root.AddComponent<Portal>();

        SpriteRenderer Layer(string name, Sprite sp, bool isAdditive, Color color, float scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = color;
            sr.sortingOrder = order;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
            if (isAdditive) sr.sharedMaterial = additive;
            return sr;
        }

        var haze  = Layer("Halo",       glow,  true,  new Color(0.55f, 0.25f, 1f, 0.55f), 1.9f,  0);
        var dark  = Layer("Vacio",      hole,  false, new Color(0.03f, 0f, 0.1f, 0.85f),  1.0f,  1);
        var core  = Layer("Nucleo",     glow,  true,  new Color(0.5f, 0.35f, 1f, 0.5f),   0.5f,  2);
        var swA   = Layer("RemolinoA",  swirl, true,  new Color(0.35f, 1f, 0.95f, 0.95f), 1.0f,  3);
        var swB   = Layer("RemolinoB",  swirl, true,  new Color(0.85f, 0.45f, 1f, 0.9f),  0.72f, 4);
        var rim   = Layer("Borde",      ring,  true,  new Color(0.6f, 1f, 1f, 0.95f),     1.0f,  5);

        // destellos que se van hacia el centro
        var ps = CazaPhase2Builder.NewParticleSystem("Destellos", particleMat, out var psGo);
        psGo.transform.SetParent(root.transform, false);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 1f, 0.95f), new Color(0.85f, 0.5f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var em = ps.emission;
        em.rateOverTime = 28f;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Circle;
        sh.radius = 0.45f;
        sh.radiusThickness = 0.15f;      // nacen cerca del borde

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = 0f;
        vel.y = 0f;
        vel.z = -0.35f;                  // un poco hacia el cuarto (el frente del portal es -Z local)
        vel.radial = -0.5f;              // y hacia el centro

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = CazaPhase2Builder.FadeOut();

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        psGo.GetComponent<ParticleSystemRenderer>().sortingOrder = 6;

        portal.swirlA = swA.transform;
        portal.swirlB = swB.transform;
        portal.rim = rim.transform;
        portal.sprites = new[] { haze, dark, core, swA, swB, rim };
        portal.sparks = ps;
        portal.diameter = 0.95f;

        return CazaPhase2Builder.SavePrefab(root, PortalPrefabPath);
    }

    // ===================== escena Game =====================
    static void BuildScene(Sprite arrowSprite, Portal portalPrefab, Ghost ghostPrefab)
    {
        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);

        GameObject hudGo = null, sys = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "HUD") hudGo = root;
            else if (root.name == "GameSystems") sys = root;
        }
        if (hudGo == null || sys == null)
        {
            Debug.LogError("[Cazafantasmas] La escena Game no tiene HUD/GameSystems. Ejecuta primero 'Cazafantasmas > 3 - Preparar Fase 2'.");
            return;
        }
        var hud = (RectTransform)hudGo.transform;

        // ---- limpiar lo que ya hubiera de una ejecucion anterior ----
        foreach (var n in new[] { "Flechas", "Depuracion" })
        {
            var old = hud.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(sys);   // por si quedo el PracticeSpawner viejo
        foreach (var s in sys.GetComponents<GhostSpawner>()) Object.DestroyImmediate(s);

        // ---- flechas de borde (debajo del boton del haz) ----
        var flechas = CazaSceneBuilder.NewUI("Flechas", hud);
        CazaSceneBuilder.Stretch(flechas);
        var indicator = flechas.gameObject.AddComponent<OffscreenIndicator>();
        indicator.arrowSprite = arrowSprite;
        var btn = hud.Find("BotonHaz");
        if (btn != null) flechas.SetSiblingIndex(btn.GetSiblingIndex());

        // ---- texto de depuracion (arriba a la izquierda): dice cuantos planos detecto el telefono ----
        var dbg = CazaSceneBuilder.NewText("Depuracion", hud, "", 26, new Color(1f, 1f, 1f, 0.8f));
        dbg.fontStyle = FontStyles.Normal;
        dbg.alignment = TextAlignmentOptions.TopLeft;
        CazaSceneBuilder.Place(dbg.rectTransform, new Vector2(0f, 1f), new Vector2(30f + 320f, -20f - 65f), new Vector2(640f, 130f));
        var flash = hud.Find("Flash");
        if (flash != null) dbg.rectTransform.SetSiblingIndex(flash.GetSiblingIndex());

        // ---- spawner ----
        var spawner = sys.AddComponent<GhostSpawner>();
        spawner.ghostPrefab = ghostPrefab;
        spawner.portalPrefab = portalPrefab;
        spawner.debugLabel = dbg;
        spawner.showDebug = false;   // Fase 8: texto de depuracion apagado (poner true para ver planos detectados)
        spawner.practiceMode = true;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ===================== sombras de URP =====================
    static void SetShadowDistance(float meters)
    {
        var done = new System.Collections.Generic.HashSet<Object>();
        void Apply(Object asset)
        {
            if (asset == null || !done.Add(asset)) return;
            var so = new SerializedObject(asset);
            var p = so.FindProperty("m_ShadowDistance");
            if (p == null) return;
            p.floatValue = meters;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
        }

        Apply(GraphicsSettings.defaultRenderPipeline);
        for (int i = 0; i < QualitySettings.names.Length; i++)
            Apply(QualitySettings.GetRenderPipelineAssetAt(i));
        AssetDatabase.SaveAssets();
    }
}
