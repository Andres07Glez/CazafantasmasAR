using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Menu: Cazafantasmas > 5 - Preparar Fase 4
// Agrega a la escena Game: corazones, medidor de combo y la pantalla de derrota (con botones Otra vez / Menu),
// y deja el spawner con un ritmo mas tranquilo. Requiere haber ejecutado el 3 y el 4. Se puede repetir.
public static class CazaPhase4Builder
{
    const string GamePath = "Assets/Scenes/Game.unity";

    [MenuItem("Cazafantasmas/5 - Preparar Fase 4")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CazaPhase2Builder.EnsureFolder("Assets", "Art");
        CazaPhase2Builder.EnsureFolder("Assets/Art", "Textures");
        var heartTex = CazaPhase2Builder.SaveTexture("Heart", 128, 128, true, TextureWrapMode.Clamp, HeartPx);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
        GameObject hudGo = null, sys = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "HUD") hudGo = root;
            else if (root.name == "GameSystems") sys = root;
        }
        var spawner = sys != null ? sys.GetComponent<GhostSpawner>() : null;
        var hudCtrl = hudGo != null ? hudGo.GetComponent<GameHUD>() : null;
        if (hudGo == null || spawner == null || hudCtrl == null)
        {
            Debug.LogError("[Cazafantasmas] Falta HUD o GhostSpawner en la escena Game. Ejecuta primero los menus 3 y 4.");
            return;
        }
        var hud = (RectTransform)hudGo.transform;

        // ---- limpiar ejecuciones anteriores ----
        foreach (var n in new[] { "Corazones", "Combo", "FinPartida" })
        {
            var old = hud.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        foreach (var c in hudGo.GetComponents<GameOverScreen>()) Object.DestroyImmediate(c);

        var heartSprite = CazaPhase2Builder.SpriteOf(heartTex);
        var flash = hud.Find("Flash");

        // ---- corazones (arriba a la derecha) ----
        var heartsRoot = CazaSceneBuilder.NewUI("Corazones", hud);
        CazaSceneBuilder.Stretch(heartsRoot);
        var hearts = new Image[GameSession.MaxLives];
        for (int i = 0; i < hearts.Length; i++)
        {
            var rt = CazaSceneBuilder.NewUI("Corazon" + i, heartsRoot);
            float x = -(70f + (hearts.Length - 1 - i) * 100f);
            CazaSceneBuilder.Place(rt, new Vector2(1f, 1f), new Vector2(x, -75f), new Vector2(86f, 86f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = heartSprite;
            img.raycastTarget = false;
            hearts[i] = img;
        }

        // ---- combo (a la izquierda, debajo del texto de depuracion) ----
        var combo = CazaSceneBuilder.NewUI("Combo", hud);
        CazaSceneBuilder.Place(combo, new Vector2(0f, 1f), new Vector2(30f + 260f, -350f), new Vector2(520f, 100f));
        var comboText = CazaSceneBuilder.NewText("Texto", combo, "COMBO  x2", 54, new Color(0.5f, 1f, 0.9f));
        CazaSceneBuilder.Place(comboText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(520f, 64f));
        var barBg = CazaSceneBuilder.NewUI("BarraFondo", combo);
        CazaSceneBuilder.Place(barBg, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(480f, 18f));
        var barBgImg = barBg.gameObject.AddComponent<Image>();
        barBgImg.color = new Color(0f, 0f, 0f, 0.45f);
        barBgImg.raycastTarget = false;
        var fill = CazaSceneBuilder.NewUI("Barra", barBg);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        fill.pivot = new Vector2(0f, 0.5f);
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.color = new Color(1f, 0.85f, 0.3f);
        fillImg.raycastTarget = false;
        combo.gameObject.SetActive(false);

        // ---- pantalla de derrota ----
        var over = CazaSceneBuilder.NewUI("FinPartida", hud);
        CazaSceneBuilder.Stretch(over);
        var overBg = over.gameObject.AddComponent<Image>();
        overBg.color = new Color(0.03f, 0f, 0.1f, 0.88f);
        overBg.raycastTarget = false;

        var title = CazaSceneBuilder.NewText("Titulo", over, "¡TE ATRAPARON!", 120, new Color(1f, 0.35f, 0.4f));
        CazaSceneBuilder.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1500f, 170f));
        var scoreLabel = CazaSceneBuilder.NewText("PuntosEtiqueta", over, "PUNTOS", 44, new Color(0.8f, 0.7f, 1f, 0.9f));
        CazaSceneBuilder.Place(scoreLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 205f), new Vector2(600f, 60f));
        var scoreTxt = CazaSceneBuilder.NewText("Puntos", over, "0", 140, new Color(1f, 0.92f, 0.35f));
        CazaSceneBuilder.Place(scoreTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), new Vector2(900f, 170f));
        var statsTxt = CazaSceneBuilder.NewText("Estadisticas", over, "", 46, Color.white);
        CazaSceneBuilder.Place(statsTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(1500f, 70f));
        var bestTxt = CazaSceneBuilder.NewText("Record", over, "", 56, new Color(0.35f, 1f, 0.9f));
        CazaSceneBuilder.Place(bestTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(1200f, 80f));

        var screen = hudGo.AddComponent<GameOverScreen>();
        screen.panel = over.gameObject;
        screen.scoreText = scoreTxt;
        screen.statsText = statsTxt;
        screen.bestText = bestTxt;

        MakeButton(over, "BotonOtraVez", "OTRA VEZ", new Vector2(-330f, -270f), new Vector2(560f, 160f), new Color(0.25f, 0.95f, 0.55f), screen.Retry);
        MakeButton(over, "BotonMenu", "MENÚ", new Vector2(330f, -270f), new Vector2(460f, 160f), new Color(0.6f, 0.5f, 1f), screen.ToMenu);

        // ---- orden: los corazones/combo debajo del flash; la pantalla de derrota al final pero antes del flash ----
        if (flash != null)
        {
            heartsRoot.SetSiblingIndex(flash.GetSiblingIndex());
            combo.SetSiblingIndex(flash.GetSiblingIndex());
            over.SetSiblingIndex(flash.GetSiblingIndex());
        }
        over.gameObject.SetActive(false);

        // ---- referencias del HUD ----
        hudCtrl.hearts = hearts;
        hudCtrl.comboRoot = combo.gameObject;
        hudCtrl.comboText = comboText;
        hudCtrl.comboFill = fill;
        EditorUtility.SetDirty(hudCtrl);

        // ---- ritmo mas tranquilo ----
        spawner.maxAlive = 3;
        spawner.spawnGap = new Vector2(4f, 7f);
        EditorUtility.SetDirty(spawner);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Cazafantasmas] Fase 4 lista. Dale Play en la escena Game: deja que un fantasma te alcance para ver el golpe y la derrota.");
    }

    static void MakeButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
    {
        var rt = CazaSceneBuilder.NewUI(name, parent);
        CazaSceneBuilder.Place(rt, new Vector2(0.5f, 0.5f), pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        var tap = rt.gameObject.AddComponent<TapButton>();
        UnityEventTools.AddPersistentListener(tap.onTap, action);
        var txt = CazaSceneBuilder.NewText("Texto", rt, label, 72, new Color(0.04f, 0.08f, 0.1f));
        CazaSceneBuilder.Stretch(txt.rectTransform);
    }

    // Corazon: curva clasica (x^2+y^2-1)^3 - x^2*y^3 <= 0, con borde suave.
    static Color HeartPx(float u, float v)
    {
        float x = (u - 0.5f) * 2.6f;
        float y = (v - 0.5f) * 2.6f + 0.1f;
        float a = x * x + y * y - 1f;
        float f = a * a * a - x * x * y * y * y;
        return new Color(1f, 1f, 1f, Mathf.Clamp01(-f / 0.12f));
    }
}
