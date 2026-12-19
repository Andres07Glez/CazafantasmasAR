using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Menu: Cazafantasmas > 7 - Preparar Fase 6
// Crea el prefab del jefe (Rey Fantasma) y agrega a la escena Game: WaveManager (5 oleadas), PowerUpManager
// (orbes de ectoplasma: Flash / Escudo / Super haz) y los elementos de HUD nuevos (contador de oleada, cartel,
// barra del jefe, icono y borde del escudo, barra del Super haz). Apaga el ciclo de practica del spawner.
// Requiere haber ejecutado los menus 3, 4, 5 y 6. Se puede repetir sin problema.
public static class CazaPhase6Builder
{
    const string GamePath = "Assets/Scenes/Game.unity";
    const string BossPath = "Assets/Prefabs/Ghost_Jefe.prefab";
    const float BossScale = 0.8f;                  // el Escudado mide 0.33: el jefe es ~2.4 veces mas grande
    static readonly float[] BossPhaseSeconds = { 8f, 8f, 9f };

    static readonly Color Gold = new Color(1f, 0.85f, 0.25f);

    [MenuItem("Cazafantasmas/7 - Preparar Fase 6")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // ---- icono del escudo (textura nueva) ----
        CazaPhase2Builder.EnsureFolder("Assets", "Art");
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Textures");
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Materials");
        var shieldTex = CazaPhase2Builder.SaveTexture("ShieldIcon", 128, 128, true, TextureWrapMode.Clamp, ShieldPx);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // ---- recursos de las fases anteriores ----
        var ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CazaPhase2Builder.TexDir + "/RingThick.png");
        var burst = AssetDatabase.LoadAssetAtPath<GameObject>(CazaPhase2Builder.FxDir + "/CaptureBurst.prefab");
        var glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CazaPhase2Builder.TexDir + "/PortalGlow.png");
        var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CazaPhase2Builder.TexDir + "/PortalRing.png");
        var discSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CazaPhase2Builder.TexDir + "/Disc.png");
        var vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CazaPhase2Builder.TexDir + "/Vignette.png");
        var additive = AssetDatabase.LoadAssetAtPath<Material>(CazaPhase2Builder.MatDir + "/PortalAdditive.mat");
        var fantasmita = LoadGhost(CazaPhase2Builder.GhostPrefabPath);
        var timido = LoadGhost(CazaPhase5Builder.ShyPrefabPath);
        var travieso = LoadGhost(CazaPhase5Builder.PranksterPrefabPath);
        var escudado = LoadGhost(CazaPhase5Builder.ShieldedPath);

        if (ringTex == null || burst == null || glowSprite == null || ringSprite == null || discSprite == null
            || vignetteSprite == null || additive == null || fantasmita == null || timido == null || travieso == null || escudado == null)
        {
            Debug.LogError("[Cazafantasmas] Faltan recursos de fases anteriores (prefabs, texturas o materiales). " +
                           "Ejecuta en orden los menus 3, 4, 5 y 6 y vuelve a probar.");
            return;
        }

        // ---- jefe: Rey Fantasma (modelo GhostCharacter_Free grande, rojo, con escudo de 5 orbes y halo) ----
        var boss = CazaPhase5Builder.BuildType(ringTex, burst, CazaPhase5Builder.ShieldedModel, BossPath,
            g => ConfigureBoss(g, fantasmita, glowSprite, additive), new string[0], BossScale);
        if (boss == null) return;

        // ---- escena Game ----
        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
        GameObject hudGo = null, sys = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "HUD") hudGo = root;
            else if (root.name == "GameSystems") sys = root;
        }
        var spawner = sys != null ? sys.GetComponent<GhostSpawner>() : null;
        var beam = sys != null ? sys.GetComponent<CaptureBeam>() : null;
        var hudCtrl = hudGo != null ? hudGo.GetComponent<GameHUD>() : null;
        if (hudGo == null || spawner == null || beam == null || hudCtrl == null)
        {
            Debug.LogError("[Cazafantasmas] Falta HUD, GhostSpawner o CaptureBeam en la escena Game. Ejecuta primero los menus 3, 4, 5 y 6.");
            return;
        }
        var hud = (RectTransform)hudGo.transform;

        // ---- limpiar ejecuciones anteriores ----
        foreach (var n in new[] { "Oleada", "Cartel", "Jefe", "EscudoIcono", "EscudoAura", "SuperHaz" })
        {
            var old = hud.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        foreach (var c in sys.GetComponents<WaveManager>()) Object.DestroyImmediate(c);
        foreach (var c in sys.GetComponents<PowerUpManager>()) Object.DestroyImmediate(c);

        // ---- contador de oleada (arriba a la derecha, bajo los corazones) ----
        var waveTxt = CazaSceneBuilder.NewText("Oleada", hud, "", 44, new Color(0.8f, 0.7f, 1f, 0.95f));
        CazaSceneBuilder.Place(waveTxt.rectTransform, new Vector2(1f, 1f), new Vector2(-175f, -165f), new Vector2(340f, 56f));
        BeforeOverlay(hud, waveTxt.rectTransform);

        // ---- cartel de oleada (centro-arriba): franja oscura + titulo grande + subtitulo ----
        var banner = CazaSceneBuilder.NewUI("Cartel", hud);
        CazaSceneBuilder.Place(banner, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1700f, 300f));
        var band = CazaSceneBuilder.NewUI("Franja", banner);
        CazaSceneBuilder.Place(band, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2400f, 300f));
        var bandImg = band.gameObject.AddComponent<Image>();
        bandImg.color = new Color(0.02f, 0f, 0.08f, 0.45f);
        bandImg.raycastTarget = false;
        var bannerTitle = CazaSceneBuilder.NewText("Titulo", banner, "OLEADA 1", 150, new Color(0.45f, 1f, 0.9f));
        CazaSceneBuilder.Place(bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1700f, 190f));
        var bannerSub = CazaSceneBuilder.NewText("Subtitulo", banner, "", 58, Color.white);
        CazaSceneBuilder.Place(bannerSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -85f), new Vector2(1700f, 80f));
        banner.gameObject.SetActive(false);
        BeforeOverlay(hud, banner);

        // ---- barra del jefe (arriba al centro, bajo la pista) ----
        var bossRoot = CazaSceneBuilder.NewUI("Jefe", hud);
        CazaSceneBuilder.Place(bossRoot, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(920f, 90f));
        var bossLabel = CazaSceneBuilder.NewText("Etiqueta", bossRoot, "REY FANTASMA   ·   FASE 1 / 3", 38, new Color(1f, 0.5f, 0.55f));
        CazaSceneBuilder.Place(bossLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(920f, 48f));
        var bossBg = CazaSceneBuilder.NewUI("BarraFondo", bossRoot);
        CazaSceneBuilder.Place(bossBg, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(900f, 28f));
        var bossBgImg = bossBg.gameObject.AddComponent<Image>();
        bossBgImg.color = new Color(0f, 0f, 0f, 0.55f);
        bossBgImg.raycastTarget = false;
        var bossFill = CazaSceneBuilder.NewUI("Barra", bossBg);
        bossFill.anchorMin = Vector2.zero;
        bossFill.anchorMax = Vector2.one;
        bossFill.offsetMin = Vector2.zero;
        bossFill.offsetMax = Vector2.zero;
        bossFill.pivot = new Vector2(0f, 0.5f);
        var bossFillImg = bossFill.gameObject.AddComponent<Image>();
        bossFillImg.color = new Color(1f, 0.25f, 0.35f);
        bossFillImg.raycastTarget = false;
        // marcas donde termina cada fase (la barra baja de derecha a izquierda)
        float total = 0f;
        foreach (var s in BossPhaseSeconds) total += s;
        float remaining = total;
        for (int i = 0; i < BossPhaseSeconds.Length - 1; i++)
        {
            remaining -= BossPhaseSeconds[i];
            var mark = CazaSceneBuilder.NewUI("Marca" + (i + 1), bossBg);
            mark.anchorMin = new Vector2(remaining / total, 0f);
            mark.anchorMax = new Vector2(remaining / total, 1f);
            mark.pivot = new Vector2(0.5f, 0.5f);
            mark.anchoredPosition = Vector2.zero;
            mark.sizeDelta = new Vector2(5f, 0f);
            var markImg = mark.gameObject.AddComponent<Image>();
            markImg.color = new Color(1f, 1f, 1f, 0.85f);
            markImg.raycastTarget = false;
        }
        bossRoot.gameObject.SetActive(false);
        BeforeOverlay(hud, bossRoot);

        // ---- escudo: icono (junto a los corazones) y borde celeste en la pantalla ----
        var shieldIconRt = CazaSceneBuilder.NewUI("EscudoIcono", hud);
        CazaSceneBuilder.Place(shieldIconRt, new Vector2(1f, 1f), new Vector2(-395f, -75f), new Vector2(74f, 84f));
        var shieldIcon = shieldIconRt.gameObject.AddComponent<Image>();
        shieldIcon.sprite = CazaPhase2Builder.SpriteOf(shieldTex);
        shieldIcon.color = new Color(0.4f, 0.9f, 1f);
        shieldIcon.raycastTarget = false;
        shieldIcon.enabled = false;
        BeforeOverlay(hud, shieldIconRt);

        var auraRt = CazaSceneBuilder.NewUI("EscudoAura", hud);
        CazaSceneBuilder.Stretch(auraRt);
        var shieldAura = auraRt.gameObject.AddComponent<Image>();
        shieldAura.sprite = vignetteSprite;
        shieldAura.color = new Color(0.3f, 0.85f, 1f, 0f);
        shieldAura.raycastTarget = false;
        shieldAura.enabled = false;
        var vineta = hud.Find("Vineta");
        if (vineta != null) auraRt.SetSiblingIndex(vineta.GetSiblingIndex() + 1);

        // ---- barra del Super haz (encima del boton del haz) ----
        var superRoot = CazaSceneBuilder.NewUI("SuperHaz", hud);
        CazaSceneBuilder.Place(superRoot, new Vector2(1f, 0f), new Vector2(-230f, 450f), new Vector2(340f, 80f));
        var superLabel = CazaSceneBuilder.NewText("Etiqueta", superRoot, "SUPER HAZ", 38, Gold);
        CazaSceneBuilder.Place(superLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(340f, 44f));
        var superBg = CazaSceneBuilder.NewUI("BarraFondo", superRoot);
        CazaSceneBuilder.Place(superBg, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(320f, 20f));
        var superBgImg = superBg.gameObject.AddComponent<Image>();
        superBgImg.color = new Color(0f, 0f, 0f, 0.55f);
        superBgImg.raycastTarget = false;
        var superFill = CazaSceneBuilder.NewUI("Barra", superBg);
        superFill.anchorMin = Vector2.zero;
        superFill.anchorMax = Vector2.one;
        superFill.offsetMin = Vector2.zero;
        superFill.offsetMax = Vector2.zero;
        superFill.pivot = new Vector2(0f, 0.5f);
        var superFillImg = superFill.gameObject.AddComponent<Image>();
        superFillImg.color = Gold;
        superFillImg.raycastTarget = false;
        superRoot.gameObject.SetActive(false);
        BeforeOverlay(hud, superRoot);

        // ---- referencias del HUD ----
        hudCtrl.waveText = waveTxt;
        hudCtrl.bannerRoot = banner.gameObject;
        hudCtrl.bannerTitle = bannerTitle;
        hudCtrl.bannerSub = bannerSub;
        hudCtrl.bossRoot = bossRoot.gameObject;
        hudCtrl.bossLabel = bossLabel;
        hudCtrl.bossFill = bossFill;
        hudCtrl.shieldIcon = shieldIcon;
        hudCtrl.shieldAura = shieldAura;
        hudCtrl.superRoot = superRoot.gameObject;
        hudCtrl.superFill = superFill;
        EditorUtility.SetDirty(hudCtrl);

        // el titulo de la pantalla de fin cambia entre "TE ATRAPARON" y "VICTORIA"
        var overScreen = hudGo.GetComponent<GameOverScreen>();
        var overTitle = hud.Find("FinPartida/Titulo");
        if (overScreen != null && overTitle != null)
        {
            overScreen.titleText = overTitle.GetComponent<TMP_Text>();
            EditorUtility.SetDirty(overScreen);
        }

        // ---- sistemas ----
        var power = sys.AddComponent<PowerUpManager>();
        power.beam = beam;
        power.glowSprite = glowSprite;
        power.coreSprite = discSprite;
        power.ringSprite = ringSprite;
        power.additiveMaterial = additive;
        power.burstPrefab = burst;

        var waves = sys.AddComponent<WaveManager>();
        waves.fantasmita = fantasmita;
        waves.timido = timido;
        waves.travieso = travieso;
        waves.escudado = escudado;
        waves.jefe = boss;
        waves.burstPrefab = burst;
        waves.waves = WaveManager.DefaultWaves();
        waves.startAtWave = 1;

        spawner.practiceMode = false;      // ahora manda el WaveManager
        EditorUtility.SetDirty(spawner);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Cazafantasmas] Fase 6 lista. Dale Play en la escena Game (espacio = haz; teclas 1/2/3 = soltar orbes Flash/Escudo/Super haz). " +
                  "Para ir directo al jefe: GameSystems > WaveManager > Start At Wave = 5.");
    }

    // Pone un elemento justo antes de la pantalla de fin / el flash: queda sobre el HUD pero debajo de lo que lo cubre.
    static void BeforeOverlay(RectTransform hud, RectTransform rt)
    {
        var stop = hud.Find("FinPartida");
        if (stop == null) stop = hud.Find("Flash");
        if (stop != null) rt.SetSiblingIndex(stop.GetSiblingIndex());
    }

    static Ghost LoadGhost(string path)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        return go != null ? go.GetComponent<Ghost>() : null;
    }

    // Ajustes del jefe (se ejecuta sobre el contenido del prefab ya creado).
    static void ConfigureBoss(Ghost g, Ghost minion, Sprite glow, Material additive)
    {
        g.captureTime = BossPhaseSeconds[0];
        g.points = 2000;
        g.speed = 0.45f;
        g.dropChance = 0f;
        g.decayDelay = 999f;                       // el progreso del jefe no se pierde (es su barra de vida)
        g.decayPerSecond = 0f;
        g.windupDistance = 2f;
        g.windupTime = 1.3f;
        g.holdSlowdown = 0.5f;
        g.separationRadius = 1.3f;
        g.hitRadius = Mathf.Max(g.hitRadius, 0.75f);
        g.stunResist = 0.35f;                      // el Flash lo aturde poco y no lo empuja
        g.pushable = false;
        g.survivesHit = true;                      // si te golpea, se echa atras y sigue
        g.retreatDistance = 3.6f;
        g.portalScale = 1.7f;
        g.voicePitchRange = new Vector2(0.45f, 0.55f);
        g.voiceVolume = 0.85f;
        g.voiceMaxDistance = 12f;

        CazaPhase5Builder.DisableDemoComponents(g);
        CazaPhase5Builder.Recolor(g, "Assets/Art/Materials/GhostJefe.mat", new Color(1f, 0.15f, 0.35f, 0f), new Color(0.55f, 0f, 0.2f, 1f));

        // fase 1: escudo de 5 orbes mas grandes y rapidos que los del Escudado
        var shield = CazaPhase5Builder.Ensure<GhostShielded>(g);
        shield.orbitRadius = 0.95f;
        shield.orbRadius = 0.2f;
        shield.degreesPerSecond = 120f;
        shield.bobAmount = 0.25f;
        shield.bobSpeed = 1.1f;
        shield.startActive = true;
        CazaPhase5Builder.BuildOrbs(g, shield, 5, "OrbMatJefe", new Color(0.95f, 0.25f, 0.75f), new Color(1f, 0.4f, 0.8f), new Color(0.5f, 0.1f, 0.9f));

        // halo rojo detras del cuerpo (siempre de frente a la camara; lo anima GhostBoss)
        var auraGo = new GameObject("Aura");
        auraGo.transform.SetParent(g.transform, false);
        var sr = auraGo.AddComponent<SpriteRenderer>();
        sr.sprite = glow;
        sr.sharedMaterial = additive;
        sr.color = new Color(1f, 0.1f, 0.2f, 0.3f);
        sr.sortingOrder = -1;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
        float size = glow != null ? Mathf.Max(0.0001f, glow.bounds.size.x) : 1f;
        auraGo.transform.localScale = Vector3.one * (2.8f / size);

        var boss = CazaPhase5Builder.Ensure<GhostBoss>(g);
        boss.minionPrefab = minion;
        boss.shield = shield;
        boss.aura = sr;
        boss.phaseSeconds = (float[])BossPhaseSeconds.Clone();
    }

    // Escudo: borde brillante, relleno mas suave, recto arriba y en punta abajo.
    static Color ShieldPx(float u, float v)
    {
        float x = (u - 0.5f) * 2f;
        float y = (v - 0.5f) * 2f + 0.05f;
        float w = y >= 0f ? 0.78f : 0.78f * Mathf.Pow(Mathf.Clamp01(1f + y / 0.95f), 0.75f);
        float m = Mathf.Min(w - Mathf.Abs(x), Mathf.Min(0.85f - y, y + 0.95f));
        float outer = Mathf.Clamp01(m / 0.04f);
        float border = 1f - Mathf.Clamp01((m - 0.12f) / 0.04f);
        return new Color(1f, 1f, 1f, outer * Mathf.Lerp(0.4f, 1f, border));
    }
}
