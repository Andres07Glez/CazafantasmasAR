using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Director de la partida: 5 oleadas con cartel "OLEADA N", pausa para respirar, bonus y el jefe al final.
// Reemplaza al ciclo de practica del GhostSpawner (que queda apagado con practiceMode = false) y le pide
// los fantasmas con GhostSpawner.SpawnGhost. La partida termina cuando cae el jefe (victoria) o te quedas
// sin corazones (derrota, lo maneja GameSession).
public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [System.Serializable]
    public class WaveDef
    {
        public string subtitle;
        public int fantasmitas, timidos, traviesos, escudados;
        public bool boss;
        public int maxAlive = 3;                         // cuantos fantasmas a la vez como maximo
        public Vector2 gap = new Vector2(4f, 6f);        // segundos entre apariciones
        public float speedScale = 1f;                    // oleadas rapidas
        public int inViewFirst = 0;                      // los primeros N salen a la vista (el resto, casi siempre fuera)
        public int clearBonus = 500;                     // puntos al superarla (no pasan por el combo)
        public bool healOnClear;                         // devuelve un corazon al superarla
    }

    [Header("Prefabs (los pone la herramienta del editor)")]
    public Ghost fantasmita;
    public Ghost timido;
    public Ghost travieso;
    public Ghost escudado;
    public Ghost jefe;
    public GameObject burstPrefab;                       // confeti de la victoria

    [Header("Oleadas")]
    public WaveDef[] waves = DefaultWaves();
    public float clearBannerTime = 2f;                   // "OLEADA SUPERADA" + bonus
    public float introBannerTime = 2.2f;                 // "OLEADA N"   (juntos son la pausa de ~4 s)

    [Header("Para probar")]
    public int startAtWave = 1;                          // 5 = ir directo al jefe

    readonly HashSet<Ghost> hinted = new HashSet<Ghost>();

    public static WaveDef[] DefaultWaves()
    {
        return new[]
        {
            new WaveDef { subtitle = "Fantasmitas: apunta y mantén el botón", fantasmitas = 3, maxAlive = 2,
                          gap = new Vector2(5f, 7f), speedScale = 0.9f, inViewFirst = 2, clearBonus = 300 },
            new WaveDef { subtitle = "¡Llegan los Tímidos!", fantasmitas = 3, timidos = 2, maxAlive = 3,
                          gap = new Vector2(4f, 6f), inViewFirst = 1, clearBonus = 500, healOnClear = true },
            new WaveDef { subtitle = "¡Cuidado con los Traviesos!", fantasmitas = 1, timidos = 2, traviesos = 2, maxAlive = 3,
                          gap = new Vector2(4f, 6f), clearBonus = 700 },
            new WaveDef { subtitle = "¡Más rápido y con escudos!", fantasmitas = 2, timidos = 2, traviesos = 1, escudados = 2, maxAlive = 4,
                          gap = new Vector2(3f, 5f), speedScale = 1.2f, clearBonus = 1000, healOnClear = true },
            new WaveDef { subtitle = "El Rey Fantasma quiere tu casa", boss = true, maxAlive = 1,
                          gap = new Vector2(1f, 1f), inViewFirst = 1, clearBonus = 0 },
        };
    }

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }
    void Start() { StartCoroutine(Run()); }

    static Vector3 CamPos()
    {
        Camera c = Camera.main;
        return c != null ? c.transform.position : Vector3.zero;
    }

    IEnumerator Run()
    {
        // esperar a que existan el spawner y la camara
        while (GhostSpawner.Instance == null || Camera.main == null) yield return null;
        var sp = GhostSpawner.Instance;

        // escaneo del cuarto (hasta que ARCore detecte un plano o se acabe el tiempo)
        Debug.Log("[Cazafantasmas] WaveManager: escaneando...");
        yield return sp.ScanRoutine();
        Debug.Log("[Cazafantasmas] WaveManager: escaneo listo. IsOver=" + GameSession.IsOver);
        if (GameSession.IsOver) yield break;

        int first = Mathf.Clamp(startAtWave, 1, waves.Length) - 1;
        for (int i = first; i < waves.Length && !GameSession.IsOver; i++)
        {
            WaveDef w = waves[i];
            GameSession.SetWave(i + 1, waves.Length);
            Debug.Log("[Cazafantasmas] WaveManager: empieza la oleada " + (i + 1));

            yield return Intro(w, i);
            yield return RunWave(w, i);
            if (GameSession.IsOver) yield break;

            if (i < waves.Length - 1) yield return Clear(w, i);
        }

        if (!GameSession.IsOver) yield return Victory();
    }

    // ---------- cartel de inicio ----------
    IEnumerator Intro(WaveDef w, int index)
    {
        string title = w.boss ? "¡JEFE FINAL!" : "OLEADA " + (index + 1);
        Color color = w.boss ? new Color(1f, 0.3f, 0.35f) : new Color(0.45f, 1f, 0.9f);
        if (GameHUD.Instance != null) GameHUD.Instance.ShowBanner(title, w.subtitle, color, introBannerTime);
        Sfx.PlayAt(Sfx.WaveStart, CamPos(), 0.9f);
        ScreenFX.Pulse(60, 150);
        yield return new WaitForSeconds(introBannerTime);
    }

    // ---------- una oleada ----------
    IEnumerator RunWave(WaveDef w, int index)
    {
        var sp = GhostSpawner.Instance;

        var queue = new List<Ghost>();
        Enqueue(queue, fantasmita, w.fantasmitas);
        Enqueue(queue, timido, w.timidos);
        Enqueue(queue, travieso, w.traviesos);
        Enqueue(queue, escudado, w.escudados);
        if (w.boss && jefe != null) queue.Add(jefe);
        Shuffle(queue);

        float speed = w.speedScale;
        System.Action<Ghost> onSpawned = g => { if (g != null) g.speedScale *= speed; };

        int sent = 0;
        float nextSpawn = Time.time;
        while (!GameSession.IsOver)
        {
            int active = sp.ActiveGhosts;
            if (queue.Count == 0 && active == 0) yield break;        // oleada superada

            if (queue.Count > 0)
            {
                // si ya no queda nadie en juego, no hagas esperar de mas al jugador
                if (active == 0 && nextSpawn - Time.time > 1.5f) nextSpawn = Time.time + 1.5f;

                if (Time.time >= nextSpawn && active < w.maxAlive)
                {
                    Ghost prefab = queue[queue.Count - 1];
                    GhostSpawner.Placement placement = sent < w.inViewFirst ? GhostSpawner.Placement.InView
                        : Random.value < 0.65f ? GhostSpawner.Placement.OutOfView : GhostSpawner.Placement.Anywhere;

                    if (sp.SpawnGhost(prefab, placement, onSpawned))
                    {
                        queue.RemoveAt(queue.Count - 1);
                        sent++;
                        ShowTypeHint(prefab, index, sent);
                        nextSpawn = Time.time + Random.Range(w.gap.x, w.gap.y);
                    }
                    else
                    {
                        nextSpawn = Time.time + 0.5f;                // tope de fantasmas: reintenta enseguida
                    }
                }
            }
            yield return null;
        }
    }

    static void Enqueue(List<Ghost> queue, Ghost prefab, int count)
    {
        if (prefab == null) return;
        for (int i = 0; i < count; i++) queue.Add(prefab);
    }

    static void Shuffle(List<Ghost> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Ghost tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    // La primera vez que sale cada tipo, una pista corta de como se juega contra el.
    void ShowTypeHint(Ghost prefab, int waveIndex, int sentInWave)
    {
        if (GameHUD.Instance == null || prefab == null) return;
        string text = null;
        if (prefab == timido) text = "¡Un Tímido! Se queda quieto si lo miras y corre cuando no lo ves";
        else if (prefab == travieso) text = "¡Un Travieso! Va en zigzag y se teletransporta si lo apuntas mucho rato";
        else if (prefab == escudado) text = "¡Un Escudado! Sus orbes cortan el haz: apunta por encima o por debajo, o espera el hueco";
        else if (waveIndex == 0 && sentInWave == 1 && prefab == fantasmita && !GameTutorial.Active)   // con tutorial, lo explica la tarjeta de pasos
            text = "¡Se abre un portal! Apunta con la mira y mantén el botón";
        if (text == null) return;
        if (prefab != fantasmita && !hinted.Add(prefab)) return;     // los tipos nuevos solo la primera vez
        GameHUD.Instance.ShowHint(text, 5.5f);
    }

    // ---------- oleada superada ----------
    IEnumerator Clear(WaveDef w, int index)
    {
        GameSession.AddBonus(w.clearBonus);
        string sub = w.clearBonus > 0 ? "+" + w.clearBonus + " puntos" : "";
        if (w.healOnClear && GameSession.Heal(1)) sub += (sub.Length > 0 ? "   ·   " : "") + "+1 corazón";
        if (sub.Length == 0) sub = "¡Respira!";

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowBanner("¡OLEADA " + (index + 1) + " SUPERADA!", sub, new Color(1f, 0.9f, 0.35f), clearBannerTime);
        Sfx.PlayAt(Sfx.WaveClear, CamPos(), 0.9f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(new Color(0.5f, 1f, 0.8f), 0.25f, 0.4f);
        yield return new WaitForSeconds(clearBannerTime);
    }

    // ---------- victoria: el jefe cayo ----------
    IEnumerator Victory()
    {
        yield return new WaitForSeconds(1f);                 // deja terminar la animacion de captura del jefe
        if (GameSession.IsOver) yield break;

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowBanner("¡JEFE DERROTADO!", "¡Limpiaste la casa!", new Color(1f, 0.9f, 0.35f), 3f);
        Sfx.PlayAt(Sfx.WaveClear, CamPos(), 1f);
        ScreenFX.Vibrate();

        // confeti de particulas delante del jugador
        Camera cam = Camera.main;
        for (int i = 0; i < 10 && cam != null; i++)
        {
            Vector3 p = cam.transform.position + cam.transform.forward * Random.Range(2.2f, 4f)
                      + cam.transform.right * Random.Range(-1.6f, 1.6f) + Vector3.up * Random.Range(-0.6f, 0.9f);
            Fx.Burst(burstPrefab, p, Color.HSVToRGB(Random.value, 0.65f, 1f));
            yield return new WaitForSeconds(0.2f);
        }
        yield return new WaitForSeconds(0.5f);
        GameSession.Win();
    }
}
