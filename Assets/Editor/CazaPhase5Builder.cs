using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Cazafantasmas > 6 - Preparar Fase 5
// Crea los prefabs de los tipos de fantasma (Timido, Travieso...) y los agrega a la mezcla del GhostSpawner.
// Requiere haber ejecutado los menus 3, 4 y 5. Se puede repetir sin problema.
// (Los ayudantes "internal" de abajo tambien los usa el menu 7 para armar al jefe.)
public static class CazaPhase5Builder
{
    const string GamePath = "Assets/Scenes/Game.unity";
    // Cambia el numero (1-12) de un modelo si quieres otro: los 12 prefabs de "Spooky Ghost Lite" son variantes con sombrero, cuernos o hacha.
    const string ShyPath = "Assets/Prefabs/Ghost_Timido.prefab";
    const string ShyModel = "Assets/Spooky Ghost Lite/Prefabs/Spooky Ghost (2).prefab";
    const string PranksterPath = "Assets/Prefabs/Ghost_Travieso.prefab";
    const string PranksterModel = "Assets/Spooky Ghost Lite/Prefabs/Spooky Ghost (3).prefab";
    internal const string ShieldedPath = "Assets/Prefabs/Ghost_Escudado.prefab";
    internal const string ShieldedModel = "Assets/GhostCharacter_Free/Prefabs/Ghost.prefab";
    internal const string ShyPrefabPath = ShyPath;
    internal const string PranksterPrefabPath = PranksterPath;

    [MenuItem("Cazafantasmas/6 - Preparar Fase 5")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CazaPhase2Builder.TexDir + "/RingThick.png");
        var burst = AssetDatabase.LoadAssetAtPath<GameObject>(CazaPhase2Builder.FxDir + "/CaptureBurst.prefab");
        if (ringTex == null || burst == null)
        {
            Debug.LogError("[Cazafantasmas] Faltan recursos de la Fase 2. Ejecuta primero el menu 3.");
            return;
        }

        // ---- Fantasmita: se reconstruye sin sombrero/cuernos/hacha (los demas tipos tambien salen limpios) ----
        if (CazaPhase2Builder.BuildGhostPrefab(ringTex, burst, CazaPhase2Builder.GhostModelPath,
                CazaPhase2Builder.GhostPrefabPath, CazaPhase2Builder.GhostScale) == null) return;

        // ---- Timido: azul palido, voz aguda; GhostShy decide la velocidad segun lo mires ----
        var shy = BuildType(ringTex, burst, ShyModel, ShyPath, g =>
        {
            g.captureTime = 1.5f;
            g.points = 150;
            g.speed = 0.3f;
            g.dropChance = 0.18f;
            g.typeTint = new Color(0.6f, 0.8f, 1f);
            g.typeTintStrength = 0.65f;
            g.voicePitchRange = new Vector2(1.4f, 1.7f);
            g.voiceVolume = 0.5f;
            Ensure<GhostShy>(g).unseenSpeed = 0.9f;
        });

        // ---- Travieso: rosa/naranja; zigzag rapido y se teletransporta si le apuntas mucho rato ----
        var prankster = BuildType(ringTex, burst, PranksterModel, PranksterPath, g =>
        {
            g.captureTime = 2f;
            g.points = 250;
            g.speed = 0.18f;                                 // avance (antes 0.5 y luego 0.3: aun era dificil); el zigzag lateral se suma
            g.windupTime = 1.2f;                             // un poco mas de margen: es dificil de seguir
            g.dropChance = 0.25f;
            g.typeTint = new Color(1f, 0.6f, 0.8f);
            g.typeTintStrength = 0.65f;
            g.voicePitchRange = new Vector2(1.0f, 1.3f);
            var trick = Ensure<GhostPrankster>(g);
            trick.keepProgress = 0.8f;                       // conserva casi todo el aro al teletransportarse...
            trick.lateralSpeed = 0.8f;                       // zigzag mas lento (antes 1.1 m/s)
            trick.maxTeleports = 1;                         // ...y lo hace como mucho 1 vez (si no, nunca se capturaba)
        }, new[] { "hat", "axe", "+devil" });   // sin sombrero ni hacha, pero CON cuernos (los fuerza a verse: el prefab (3) los trae apagados y cuelgan del nodo del hacha)

        // ---- Escudado: modelo GhostCharacter_Free en rojo + 3 orbes con estela que cortan el haz ----
        var shielded = BuildType(ringTex, burst, ShieldedModel, ShieldedPath, BuildShielded, new string[0], 0.33f);

        if (shy == null || prankster == null || shielded == null) return;

        // ---- escena ----
        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
        GhostSpawner spawner = null;
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "GameSystems") spawner = root.GetComponent<GhostSpawner>();
        if (spawner == null)
        {
            Debug.LogError("[Cazafantasmas] No hay GhostSpawner en la escena Game. Ejecuta primero los menus 3, 4 y 5.");
            return;
        }

        // aparicion un poco mas lejos (antes 1.7 / 5.5 / 3.2 m)
        spawner.minDistance = 2.4f;
        spawner.maxDistance = 6.5f;
        spawner.preferredDistance = 3.8f;

        // el haz tenia 5 s de energia: con varios fantasmas se acababa muy rapido
        foreach (var root in scene.GetRootGameObjects())
        {
            var beam = root.name == "GameSystems" ? root.GetComponent<CaptureBeam>() : null;
            if (beam == null) continue;
            beam.energyDuration = 8f;
            beam.rechargeTime = 2.5f;
            EditorUtility.SetDirty(beam);
        }

        spawner.practiceTypes = new[]
        {
            new GhostSpawner.TypeEntry
            {
                name = "Timido", prefab = shy, minCaptured = 2, weight = 1.2f,
                firstHint = "¡Un Tímido! Se queda quieto si lo miras y corre cuando no lo ves",
            },
            new GhostSpawner.TypeEntry
            {
                name = "Travieso", prefab = prankster, minCaptured = 4, weight = 1f,
                firstHint = "¡Un Travieso! Va en zigzag y se teletransporta si lo apuntas mucho rato",
            },
            new GhostSpawner.TypeEntry
            {
                name = "Escudado", prefab = shielded, minCaptured = 6, weight = 0.9f,
                firstHint = "¡Un Escudado! Sus orbes cortan el haz: apunta por encima o por debajo, o espera el hueco",
            },
        };
        EditorUtility.SetDirty(spawner);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[Cazafantasmas] Fase 5 lista (Timido + Travieso + Escudado). Dale Play: Timidos desde la 3a captura, Traviesos desde la 5a, Escudados desde la 7a.");
    }

    // Ajustes del Escudado (se ejecuta sobre el contenido del prefab ya creado).
    static void BuildShielded(Ghost g)
    {
        g.captureTime = 2.2f;
        g.points = 300;
        g.speed = 0.25f;
        g.dropChance = 0.35f;
        g.hitRadius = Mathf.Max(g.hitRadius, 0.55f);          // un blanco mas grande: el anillo de orbes lo rodea
        g.voicePitchRange = new Vector2(0.6f, 0.8f);          // voz grave y pesada
        g.voiceVolume = 0.65f;

        DisableDemoComponents(g);
        Recolor(g, "Assets/Art/Materials/GhostEscudado.mat", new Color(1f, 0.25f, 0.2f, 0f), new Color(0.9f, 0.05f, 0.1f, 1f));

        // orbes: esferas brillantes con estela
        var shield = Ensure<GhostShielded>(g);
        BuildOrbs(g, shield, 3, "OrbMat", new Color(1f, 0.45f, 0.2f), new Color(1f, 0.6f, 0.25f), new Color(1f, 0.2f, 0.15f));
    }

    // El prefab del modelo GhostCharacter_Free trae un script de demostracion que busca un Canvas: se apaga (y el CharacterController).
    internal static void DisableDemoComponents(Ghost g)
    {
        foreach (var mb in g.GetComponentsInChildren<MonoBehaviour>(true))
            if (mb != null && mb.GetType().Name == "GhostScript") mb.enabled = false;
        foreach (var cc in g.GetComponentsInChildren<CharacterController>(true)) cc.enabled = false;
    }

    // Copia el material del modelo con otro color y se lo pone a todos los renderers del prefab.
    internal static void Recolor(Ghost g, string destPath, Color mainColor, Color color)
    {
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Materials");
        const string srcPath = "Assets/GhostCharacter_Free/Materials/MaterialGhost.mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>(srcPath);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(destPath);
        if (src == null) return;

        if (mat == null)
        {
            AssetDatabase.CopyAsset(srcPath, destPath);
            mat = AssetDatabase.LoadAssetAtPath<Material>(destPath);
        }
        if (mat == null) return;

        if (mat.HasProperty("_MainColor")) mat.SetColor("_MainColor", mainColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] == src) { mats[i] = mat; changed = true; }
            if (changed) r.sharedMaterials = mats;
        }
    }

    // Orbes brillantes con estela que giran alrededor del fantasma (los usan el Escudado y el jefe).
    // Hay que dejar configurados antes los numeros del GhostShielded (orbRadius...), porque el tamano sale de ahi.
    internal static void BuildOrbs(Ghost g, GhostShielded shield, int count, string matName, Color orbColor, Color trailStart, Color trailEnd)
    {
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Materials");
        string matPath = "Assets/Art/Materials/" + matName + ".mat";
        var orbMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (orbMat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            orbMat = new Material(sh);
            AssetDatabase.CreateAsset(orbMat, matPath);
        }
        orbMat.SetColor("_BaseColor", orbColor);
        EditorUtility.SetDirty(orbMat);
        var trailMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/PortalAdditive.mat");

        var holder = new GameObject("Orbes");
        holder.transform.SetParent(g.transform, false);
        shield.orbs = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Orbe" + i;
            UnityEngine.Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.SetParent(holder.transform, false);
            orb.transform.localScale = Vector3.one * (shield.orbRadius * 2f);
            var mr = orb.GetComponent<MeshRenderer>();
            mr.sharedMaterial = orbMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var trail = orb.AddComponent<TrailRenderer>();
            trail.time = 0.4f;
            trail.widthMultiplier = shield.orbRadius * 1.6f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.minVertexDistance = 0.03f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            if (trailMat != null) trail.sharedMaterial = trailMat;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(trailStart, 0f), new GradientColorKey(trailEnd, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = grad;

            shield.orbs[i] = orb.transform;
        }
    }

    // Construye el prefab base (modelo + aro + Ghost), le aplica los ajustes del tipo y lo guarda.
    internal static Ghost BuildType(Texture2D ringTex, GameObject burst, string modelPath, string prefabPath, Action<Ghost> configure, string[] hide = null, float scale = 0.3f)
    {
        if (CazaPhase2Builder.BuildGhostPrefab(ringTex, burst, modelPath, prefabPath, scale, hide) == null) return null;
        var contents = PrefabUtility.LoadPrefabContents(prefabPath);
        configure(contents.GetComponent<Ghost>());
        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
        return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Ghost>();
    }

    internal static T Ensure<T>(Ghost g) where T : Component
    {
        var c = g.GetComponent<T>();
        return c != null ? c : g.gameObject.AddComponent<T>();
    }
}
