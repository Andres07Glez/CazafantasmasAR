using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// El Haz de captura: mientras mantenes el boton, sale un haz desde el centro de la mira.
// Si apunta a un fantasma, llena su aro. Gasta energia y se sobrecalienta si se agota.
public class CaptureBeam : MonoBehaviour
{
    [Header("Controles")]
    public HoldButton button;

    [Header("Haz")]
    public LineRenderer line;
    public ParticleSystem impactFx;
    public Vector3 muzzleLocal = new Vector3(0.12f, -0.14f, 0.35f); // punto de salida respecto a la camara
    public float range = 10f;
    public float beamPower = 1f;                // 1 = normal; el "Super haz" lo subira
    public float humVolume = 0.9f;              // volumen del zumbido del haz (0 a 1)
    public Color superColorA = new Color(1f, 0.85f, 0.2f);   // colores del haz mientras dura el Super haz
    public Color superColorB = new Color(1f, 0.3f, 0.9f);

    [Header("Energia")]
    public float energyDuration = 8f;           // segundos de haz continuo con la energia llena
    public float rechargeTime = 2.5f;           // segundos para recargar de 0 a 100 %
    public float overheatResume = 0.3f;         // al sobrecalentarse, se puede volver a usar al llegar a esto
    public float overheatTime = 1.5f;           // segundos de castigo

    [Header("HUD")]
    public Image energyFill;
    public Image reticle;

    public float Energy01 => energy;
    public bool Overheated => overheated;
    public bool IsFiring { get; private set; }
    public Ghost Target { get; private set; }
    public Ghost BlockedBy { get; private set; }        // fantasma cuyo escudo esta cortando el haz ahora
    public Vector3 BlockedPoint { get; private set; }
    public bool Super { get; private set; }            // power-up Super haz activo: mas poder, sin gastar energia

    Camera cam;
    float energy = 1f;
    bool overheated;
    AudioSource hum;
    Gradient normalGradient;

    // Lo prende y apaga el PowerUpManager (el poder extra lo pone el mismo en beamPower).
    public void SetSuper(bool on)
    {
        Super = on;
        if (line == null) return;
        if (normalGradient == null) normalGradient = line.colorGradient;
        if (!on) { line.colorGradient = normalGradient; return; }
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(superColorA, 0f), new GradientColorKey(superColorB, 0.55f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        line.colorGradient = g;
    }

    void Awake()
    {
        hum = gameObject.AddComponent<AudioSource>();
        hum.clip = Sfx.Hum;
        hum.loop = true;
        hum.volume = 0f;
        hum.spatialBlend = 0f;
        hum.playOnAwake = false;
        hum.Play();
    }

    void Start()
    {
        if (impactFx != null)
        {
            var em = impactFx.emission;
            em.enabled = false;
        }
        if (line != null)
        {
            line.enabled = false;
            if (normalGradient == null) normalGradient = line.colorGradient;
        }
    }

    void OnDisable()
    {
        if (line != null) line.enabled = false;
    }

    void Update()
    {
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        float dt = Time.deltaTime;

        bool want = ((button != null && button.IsHeld)
                 || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)) // espacio para probar en el editor
                 && !GameSession.IsOver;

        Target = FindTarget();

        bool firing = want && !overheated && energy > 0f;
        if (firing)
        {
            if (!Super) energy -= dt / energyDuration;   // el Super haz no gasta energia
            if (energy <= 0f)
            {
                energy = 0f;
                overheated = true;
                firing = false;
                Sfx.PlayAt(Sfx.Overheat, cam.transform.position, 0.7f);
                ScreenFX.Vibrate();
                if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(new Color(1f, 0.2f, 0.1f), 0.25f, 0.3f);
                if (GameHUD.Instance != null) GameHUD.Instance.ShowHint("¡Sobrecalentado! Espera un momento", 1.5f);
            }
        }
        else if (overheated)
        {
            energy += dt * (overheatResume / overheatTime);
            if (energy >= overheatResume) overheated = false;
        }
        else
        {
            energy = Mathf.Min(1f, energy + dt / rechargeTime);
        }

        IsFiring = firing;
        if (firing) GameSession.AddBeamTime(dt, Target != null);
        if (firing && Target != null) Target.ReceiveBeam(dt, beamPower);
        if (firing && BlockedBy != null && BlockedBy.Blocker != null) BlockedBy.Blocker.OnBlocked();

        UpdateBeamVisual();
        UpdateAudio(dt);
        UpdateHud();
    }

    // Fantasma mas cercano cuya "esfera de punteria" cruza el rayo del centro de la pantalla.
    Ghost FindTarget()
    {
        Ghost best = null;
        float bestDist = range;
        Vector3 o = cam.transform.position;
        Vector3 f = cam.transform.forward;
        Ghost blocked = null;
        float blockedDist = range;
        Vector3 blockedAt = default;
        foreach (var g in Ghost.All)
        {
            if (g == null || !g.CanBeBeamed) continue;
            Vector3 to = g.transform.position - o;
            float d = Vector3.Dot(to, f);
            if (d < 0.2f || d > range) continue;
            float lateral = (to - f * d).magnitude;
            if (lateral > g.hitRadius) continue;

            // un escudo (orbes) puede cortar el haz antes de llegar al fantasma
            if (g.Blocker != null && g.Blocker.Blocks(o, f, out Vector3 point))
            {
                if (d < blockedDist) { blocked = g; blockedDist = d; blockedAt = point; }
                continue;
            }
            if (d < bestDist) { best = g; bestDist = d; }
        }

        BlockedBy = blocked != null && blockedDist < bestDist ? blocked : null;
        BlockedPoint = blockedAt;
        return best;
    }

    void UpdateBeamVisual()
    {
        bool show = IsFiring;
        if (line != null)
        {
            line.enabled = show;
            if (show)
            {
                Vector3 start = cam.transform.TransformPoint(muzzleLocal);
                Vector3 end = Target != null
                    ? Target.transform.position
                    : BlockedBy != null
                        ? BlockedPoint
                        : cam.transform.position + cam.transform.forward * 3.5f;

                int n = line.positionCount;
                float time = Time.time;
                float amp = Target != null ? 0.06f : 0.1f;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)(n - 1);
                    float env = Mathf.Sin(k * Mathf.PI); // los extremos quedan fijos
                    float ox = Mathf.PerlinNoise(i * 0.6f, time * 9f) - 0.5f;
                    float oy = Mathf.PerlinNoise(i * 0.6f + 10f, time * 9f) - 0.5f;
                    Vector3 off = (cam.transform.right * ox + cam.transform.up * oy) * (amp * 2f * env);
                    line.SetPosition(i, Vector3.Lerp(start, end, k) + off);
                }
                line.widthMultiplier = (Target != null ? 0.09f : 0.06f) * (0.85f + 0.15f * Mathf.Sin(time * 40f)) * (Super ? 1.7f : 1f);
            }
        }

        if (impactFx != null)
        {
            var em = impactFx.emission;
            em.enabled = show && (Target != null || BlockedBy != null);
            if (Target != null) impactFx.transform.position = Target.transform.position;
            else if (BlockedBy != null) impactFx.transform.position = BlockedPoint;
        }
    }

    void UpdateAudio(float dt)
    {
        if (hum == null) return;
        hum.volume = Mathf.MoveTowards(hum.volume, IsFiring ? humVolume : 0f, dt * 4f);
        float progress = Target != null ? Target.Capture01 : 0f;
        hum.pitch = Mathf.Lerp(hum.pitch, (0.85f + progress * 0.9f) * (Super ? 1.3f : 1f), dt * 10f);
    }

    void UpdateHud()
    {
        if (energyFill != null)
        {
            energyFill.fillAmount = energy;
            if (overheated)
                energyFill.color = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? new Color(1f, 0.15f, 0.1f) : new Color(0.5f, 0.05f, 0.05f);
            else if (Super)
                energyFill.color = Color.Lerp(superColorA, superColorB, 0.5f + 0.5f * Mathf.Sin(Time.time * 10f));
            else
                energyFill.color = Color.Lerp(new Color(1f, 0.6f, 0.2f), new Color(0.3f, 1f, 0.9f), energy);
        }

        if (reticle != null)
        {
            Color c = overheated ? new Color(1f, 0.3f, 0.2f, 0.9f)
                    : Target != null ? new Color(0.4f, 1f, 0.55f, 1f)
                    : new Color(1f, 1f, 1f, 0.8f);
            reticle.color = Color.Lerp(reticle.color, c, 15f * Time.deltaTime);
            float scale = Target != null ? 0.85f : 1f;
            if (IsFiring) scale *= 1f + 0.06f * Mathf.Sin(Time.time * 30f);
            reticle.rectTransform.localScale = Vector3.Lerp(reticle.rectTransform.localScale, Vector3.one * scale, 15f * Time.deltaTime);
            if (IsFiring) reticle.rectTransform.Rotate(0f, 0f, -120f * Time.deltaTime);
        }
    }
}
