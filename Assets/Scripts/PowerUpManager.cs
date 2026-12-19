using UnityEngine;
using UnityEngine.InputSystem;

public enum PowerUpType { Flash, Shield, SuperBeam }

// Power-ups de la Fase 6. Algunos fantasmas sueltan un orbe de ectoplasma al ser capturados (EctoOrb);
// apuntarlo con la mira un instante lo recoge. Hay tres:
//   FLASH      aturde a todos los fantasmas que ves (no avanzan ni atacan unos segundos; los muy cerca retroceden).
//   ESCUDO     absorbe el proximo golpe que te darian.
//   SUPER HAZ  8 s de haz con el doble de poder y sin gastar energia.
// En el editor: teclas 1, 2 y 3 sueltan un orbe de cada tipo delante de la camara (para probar).
public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }

    [Header("Referencias")]
    public CaptureBeam beam;

    [Header("Arte de los orbes (los pone la herramienta del editor)")]
    public Sprite glowSprite;            // halo suave
    public Sprite coreSprite;            // nucleo (disco)
    public Sprite ringSprite;            // aro que gira
    public Material additiveMaterial;
    public GameObject burstPrefab;       // explosion de particulas (CaptureBurst)

    [Header("Caida de orbes")]
    public int guaranteeAfter = 6;       // si pasan tantas capturas sin orbe, la siguiente suelta uno seguro
    public float orbLifetime = 9f;       // segundos que dura un orbe antes de apagarse

    [Header("Efectos")]
    public float superDuration = 8f;
    public float superPower = 2f;
    public float flashStunSeconds = 4f;
    public float flashPushExtra = 1.2f;  // los aturdidos quedan, como minimo, a windupDistance + esto

    // 1 = recien activado, 0 = se acabo
    public float SuperLeft01 => superLeft > 0f ? Mathf.Clamp01(superLeft / Mathf.Max(0.01f, superDuration)) : 0f;

    float superLeft;
    float basePower = 1f;
    int sinceDrop;
    bool orbHinted;

    public static Color ColorOf(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.Flash: return new Color(1f, 0.95f, 0.45f);
            case PowerUpType.Shield: return new Color(0.3f, 0.85f, 1f);
            default: return new Color(1f, 0.4f, 0.95f);
        }
    }

    public static string NameOf(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.Flash: return "FLASH";
            case PowerUpType.Shield: return "ESCUDO";
            default: return "SUPER HAZ";
        }
    }

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable() { Ghost.GhostCaptured += OnGhostCaptured; }

    void OnDisable()
    {
        Ghost.GhostCaptured -= OnGhostCaptured;
        if (superLeft > 0f) EndSuper();
    }

    void Update()
    {
        if (superLeft > 0f)
        {
            superLeft -= Time.deltaTime;
            if (superLeft <= 0f || GameSession.IsOver) EndSuper();
        }

#if UNITY_EDITOR
        // atajos para probar en el editor: 1 = Flash, 2 = Escudo, 3 = Super haz
        var kb = Keyboard.current;
        Camera cam = Camera.main;
        if (kb != null && cam != null && !GameSession.IsOver)
        {
            Vector3 p = cam.transform.position + cam.transform.forward * 3f;
            if (kb.digit1Key.wasPressedThisFrame) EctoOrb.Spawn(this, PowerUpType.Flash, p, orbLifetime);
            if (kb.digit2Key.wasPressedThisFrame) EctoOrb.Spawn(this, PowerUpType.Shield, p, orbLifetime);
            if (kb.digit3Key.wasPressedThisFrame) EctoOrb.Spawn(this, PowerUpType.SuperBeam, p, orbLifetime);
        }
#endif
    }

    void OnGhostCaptured(Ghost g)
    {
        if (GameSession.IsOver || g == null) return;
        sinceDrop++;
        if (g.dropChance <= 0f) return;                  // el jefe no suelta
        if (Random.value < g.dropChance || sinceDrop >= guaranteeAfter)
            Drop(g.transform.position);
    }

    // Suelta un orbe (de un tipo al azar, con un poco de criterio) en "position".
    public void Drop(Vector3 position)
    {
        sinceDrop = 0;
        EctoOrb.Spawn(this, PickType(), position, orbLifetime);
        if (!orbHinted && GameHUD.Instance != null)
        {
            orbHinted = true;
            GameHUD.Instance.ShowHint("¡Un orbe de ectoplasma! Apúntalo con la mira para recogerlo", 4f);
        }
    }

    // Reparte los tipos segun lo que te haga falta: Escudo si te queda un corazon, Flash si hay muchos fantasmas.
    PowerUpType PickType()
    {
        float wFlash = 1f, wShield = 1f, wSuper = 0.9f;
        int alive = 0;
        for (int i = 0; i < Ghost.All.Count; i++)
            if (Ghost.All[i] != null && !Ghost.All[i].IsCaptured) alive++;
        if (alive >= 3) wFlash += 0.8f;
        if (GameSession.ShieldCharges > 0) wShield = 0f;
        else if (GameSession.Lives <= 1) wShield += 1.2f;
        if (superLeft > 0f) wSuper = 0.15f;

        float r = Random.value * (wFlash + wShield + wSuper);
        if (r < wFlash) return PowerUpType.Flash;
        r -= wFlash;
        if (r < wShield) return PowerUpType.Shield;
        return PowerUpType.SuperBeam;
    }

    // Lo llama EctoOrb al ser apuntado el tiempo suficiente.
    public void Collect(PowerUpType type, Vector3 at)
    {
        if (GameSession.IsOver) return;
        Sfx.PlayAt(Sfx.Chime, at, 0.9f);
        ScreenFX.Pulse(40, 160);
        Fx.Burst(burstPrefab, at, ColorOf(type));
        switch (type)
        {
            case PowerUpType.Flash: DoFlash(); break;
            case PowerUpType.Shield: DoShield(); break;
            default: StartSuper(); break;
        }
    }

    void DoFlash()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Sfx.PlayAt(Sfx.FlashBang, cam.transform.position, 1f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(Color.white, 0.95f, 0.55f);
        ScreenFX.Vibrate();

        int stunned = 0;
        for (int i = 0; i < Ghost.All.Count; i++)
        {
            Ghost g = Ghost.All[i];
            if (g == null || g.IsCaptured) continue;
            Vector3 vp = cam.WorldToViewportPoint(g.transform.position);
            if (vp.z <= 0f || vp.x < -0.05f || vp.x > 1.05f || vp.y < -0.05f || vp.y > 1.05f) continue;   // solo los que ves
            if (!g.Stun(flashStunSeconds, g.windupDistance + flashPushExtra)) continue;
            g.Puff(g.transform.position, ColorOf(PowerUpType.Flash));
            stunned++;
        }

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowHint(stunned > 0 ? "¡FLASH! Aturdiste a " + stunned + (stunned == 1 ? " fantasma" : " fantasmas") : "¡FLASH! No había fantasmas a la vista", 2.5f);
    }

    void DoShield()
    {
        GameSession.GrantShield();
        Camera cam = Camera.main;
        if (cam != null) Sfx.PlayAt(Sfx.ShieldUp, cam.transform.position, 1f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(ColorOf(PowerUpType.Shield), 0.35f, 0.45f);
        if (GameHUD.Instance != null) GameHUD.Instance.ShowHint("¡ESCUDO! Absorbe el próximo golpe", 2.5f);
    }

    void StartSuper()
    {
        if (beam == null) return;
        if (superLeft <= 0f) basePower = beam.beamPower;          // el poder normal se guarda solo la primera vez
        superLeft = superDuration;
        beam.beamPower = basePower * superPower;
        beam.SetSuper(true);
        Camera cam = Camera.main;
        if (cam != null) Sfx.PlayAt(Sfx.PowerUp, cam.transform.position, 1f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(ColorOf(PowerUpType.SuperBeam), 0.3f, 0.4f);
        if (GameHUD.Instance != null) GameHUD.Instance.ShowHint("¡SUPER HAZ! Doble de poder y sin gastar energía", 2.5f);
    }

    void EndSuper()
    {
        superLeft = 0f;
        if (beam != null)
        {
            beam.beamPower = basePower;
            beam.SetSuper(false);
        }
    }
}
