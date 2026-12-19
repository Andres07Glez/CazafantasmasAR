using System.Collections;
using UnityEngine;

// JEFE: el Rey Fantasma. Tres fases; cada una tiene su propio aro de captura y el progreso NO se vacia
// (es su "barra de vida"). Al llenarse el aro pasa de fase en vez de ser capturado, hasta la ultima.
//   1) Escudo orbital: orbes que giran rapido cortan el haz; hay que apuntar por los huecos.
//   2) Invoca fantasmitas por portales mientras intentas danarlo (hay que repartir la atencion).
//   3) Se enfurece: se acerca sin parar. Si te alcanza te quita un corazon, se echa atras y vuelve.
// Usa Ghost para todo lo demas (movimiento, aro, captura, aviso de ataque) y GhostShielded para los orbes.
[RequireComponent(typeof(Ghost))]
public class GhostBoss : MonoBehaviour, ICaptureGate
{
    public enum Phase { Shield = 0, Summon = 1, Enraged = 2 }

    public static GhostBoss Current { get; private set; }

    [Header("Datos")]
    public string bossName = "REY FANTASMA";
    public float[] phaseSeconds = { 8f, 8f, 9f };   // segundos de haz (poder 1) para vaciar cada fase: ~25 s en total
    public float holdDistance = 3.1f;               // en las fases 1 y 2 se queda a esta distancia de ti

    [Header("Fase 1: escudo orbital")]
    public GhostShielded shield;

    [Header("Fase 2: invoca fantasmitas")]
    public Ghost minionPrefab;
    public float summonEvery = 4.5f;
    public int summonCount = 2;
    public int maxMinions = 3;

    [Header("Fase 3: furia")]
    public float enragedSpeed = 0.55f;
    public float enragedWindup = 1.5f;
    public float enragedScale = 1.2f;
    public Color enragedTint = new Color(1f, 0.2f, 0.2f);

    [Header("Aspecto")]
    public SpriteRenderer aura;                     // halo rojo detras del cuerpo
    public Color auraColor = new Color(1f, 0.1f, 0.2f);

    public Phase CurrentPhase { get; private set; }

    // 0 = sin danar, 1 = derrotado (pesa cada fase segun sus segundos)
    public float Progress01
    {
        get
        {
            float total = 0f, done = 0f;
            for (int i = 0; i < phaseSeconds.Length; i++)
            {
                total += phaseSeconds[i];
                if (i < (int)CurrentPhase) done += phaseSeconds[i];
                else if (i == (int)CurrentPhase) done += phaseSeconds[i] * ghost.Capture01;
            }
            return total > 0f ? Mathf.Clamp01(done / total) : 0f;
        }
    }

    Ghost ghost;
    Camera cam;
    bool transitioning;
    float summonTimer;
    float bodyMul = 1f, bodyMulTarget = 1f;
    float punch;                                    // hinchazon momentanea (rugidos, invocaciones)

    void Awake()
    {
        ghost = GetComponent<Ghost>();
        if (shield == null) shield = GetComponent<GhostShielded>();
    }

    void Start()
    {
        Current = this;
        ApplyPhase(Phase.Shield);
        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowHint("¡" + bossName + "! Sus orbes cortan el haz: apunta por los huecos", 5f);
    }

    void OnEnable() { Ghost.GhostCaptured += OnAnyCaptured; }
    void OnDisable() { Ghost.GhostCaptured -= OnAnyCaptured; }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (GameHUD.Instance != null) GameHUD.Instance.HideBoss();
    }

    void ApplyPhase(Phase p)
    {
        CurrentPhase = p;
        int idx = Mathf.Clamp((int)p, 0, phaseSeconds.Length - 1);
        ghost.captureTime = Mathf.Max(0.5f, phaseSeconds[idx]);
        ghost.ScaleCapture(0f);

        switch (p)
        {
            case Phase.Shield:
                if (shield != null) shield.SetShield(true);
                break;

            case Phase.Summon:
                if (shield != null) shield.SetShield(false);
                summonTimer = 0.6f;                 // la primera invocacion llega enseguida
                break;

            case Phase.Enraged:
                if (shield != null) shield.SetShield(false);
                ghost.speed = enragedSpeed;
                ghost.ignoreBeamHold = true;        // el haz ya no lo frena: hay que ganarle en danio
                ghost.windupTime = enragedWindup;
                ghost.typeTint = enragedTint;
                ghost.typeTintStrength = 0.45f;
                bodyMulTarget = enragedScale;
                break;
        }
    }

    // Lo llama Ghost cuando el aro de la fase se llena.
    public bool OnBarFull()
    {
        if (CurrentPhase == Phase.Enraged) return true;          // ultima fase: queda capturado
        StartCoroutine(Transition((Phase)((int)CurrentPhase + 1)));
        return false;
    }

    void Update()
    {
        if (ghost.IsCaptured) return;
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        float dt = Time.deltaTime;

        // fases 1 y 2: se acerca hasta holdDistance y se queda ahi; fase 3: avanza siempre
        Vector3 flat = cam.transform.position - transform.position;
        flat.y = 0f;
        float goal = CurrentPhase == Phase.Enraged || flat.magnitude > holdDistance ? 1f : 0f;
        ghost.speedMultiplier = Mathf.MoveTowards(ghost.speedMultiplier, goal, 2f * dt);

        // fase 2: invoca fantasmitas cada tanto
        if (CurrentPhase == Phase.Summon && !transitioning && ghost.CanBeBeamed)
        {
            summonTimer -= dt;
            if (summonTimer <= 0f)
            {
                Summon();
                summonTimer = summonEvery;
            }
        }

        // cuerpo que respira (mas rapido en cada fase) + hinchazon puntual
        punch = Mathf.MoveTowards(punch, 0f, dt * 0.8f);
        bodyMul = Mathf.MoveTowards(bodyMul, bodyMulTarget, dt * 0.6f);
        float breathe = 1f + 0.03f * Mathf.Sin(Time.time * (2f + 1.5f * (int)CurrentPhase));
        ghost.bodyScale = Vector3.one * (bodyMul * breathe + punch);

        UpdateAura();

        if (GameHUD.Instance != null)
            GameHUD.Instance.SetBoss(1f - Progress01, (int)CurrentPhase + 1, 3, bossName);
    }

    void UpdateAura()
    {
        if (aura == null) return;
        aura.transform.rotation = cam.transform.rotation;       // el halo siempre de frente
        float speed = 2f + 2f * (int)CurrentPhase;
        float a = (0.3f + 0.12f * Mathf.Sin(Time.time * speed)) * (CurrentPhase == Phase.Enraged ? 1.5f : 1f) * (1f + punch * 2f);
        aura.color = new Color(auraColor.r, auraColor.g, auraColor.b, Mathf.Clamp01(a));
    }

    void Summon()
    {
        var sp = GhostSpawner.Instance;
        if (sp == null || minionPrefab == null) return;

        int minions = sp.Pending;
        for (int i = 0; i < Ghost.All.Count; i++)
        {
            Ghost g = Ghost.All[i];
            if (g != null && g != ghost && !g.IsCaptured) minions++;
        }
        int n = Mathf.Min(summonCount, maxMinions - minions);
        if (n <= 0) return;

        Vector3 pos = transform.position;
        Sfx.PlayAt(Sfx.Roar, pos, 0.55f, 1.5f);
        Fx.Burst(ghost.captureBurstPrefab, pos, new Color(0.8f, 0.4f, 1f));
        ScreenFX.Pulse(50, 140);
        punch = 0.12f;
        for (int i = 0; i < n; i++)
            sp.SpawnGhost(minionPrefab, Random.value < 0.6f ? GhostSpawner.Placement.OutOfView : GhostSpawner.Placement.Anywhere);
    }

    // Cambio de fase: rugido, flash, se hincha, queda intocable un momento y suelta un orbe de ectoplasma.
    IEnumerator Transition(Phase next)
    {
        transitioning = true;
        ghost.Untargetable = true;
        ghost.ScaleCapture(0f);

        Vector3 pos = transform.position;
        Sfx.PlayAt(Sfx.Roar, pos, 1f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(new Color(1f, 0.25f, 0.3f), 0.55f, 0.6f);
        ScreenFX.Vibrate();
        Fx.Burst(ghost.captureBurstPrefab, pos, new Color(1f, 0.3f, 0.35f));

        if (next == Phase.Enraged)
        {
            // se traga a los fantasmitas que habia invocado y ya no salen mas
            Ghost.VanishAll(ghost);
            if (GhostSpawner.Instance != null) GhostSpawner.Instance.CancelPending();
            Portal.CloseAll();
        }

        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            punch = 0.35f * Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI);
            yield return null;
        }
        punch = 0f;

        ApplyPhase(next);
        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.ShowHint(next == Phase.Summon
                ? "¡Rompiste su escudo! Ahora invoca fantasmitas: atrápalos o sigue dañándolo"
                : "¡Se enfureció! ¡Dale con todo antes de que te alcance!", 4.5f);
        }
        if (PowerUpManager.Instance != null) PowerUpManager.Instance.Drop(transform.position + Vector3.up * 0.2f);

        yield return new WaitForSeconds(0.4f);
        ghost.Untargetable = false;
        transitioning = false;
    }

    // El jefe cayo (ultima fase llena): todo lo demas se desvanece y estalla la celebracion.
    void OnAnyCaptured(Ghost g)
    {
        if (g != ghost) return;
        Vector3 pos = transform.position;
        Ghost.VanishAll(ghost);
        if (GhostSpawner.Instance != null) GhostSpawner.Instance.CancelPending();
        Portal.CloseAll();
        if (GameHUD.Instance != null) GameHUD.Instance.HideBoss();

        Sfx.PlayAt(Sfx.Roar, pos, 1f, 0.7f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(Color.white, 0.8f, 0.8f);
        Fx.Burst(ghost.captureBurstPrefab, pos, new Color(1f, 0.85f, 0.3f));
        Fx.Burst(ghost.captureBurstPrefab, pos + Vector3.up * 0.3f, new Color(1f, 0.3f, 0.35f));
        Fx.Burst(ghost.captureBurstPrefab, pos + Vector3.down * 0.3f, new Color(0.4f, 1f, 0.9f));
    }
}
