using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Fantasma base (el "Fantasmita"). Sale de un portal, flota hacia el jugador, se llena su aro de
// captura cuando el haz le apunta, y al llenarse es succionado hacia el aparato.
// Si llega cerca, AVISA (se pone rojo, se infla y suena una sirena) y despues se lanza: te quita un corazon.
// Durante el aviso todavia puedes capturarlo. Tiene una voz 3D en bucle: se oye antes de verlo.
public class Ghost : MonoBehaviour
{
    public static readonly List<Ghost> All = new List<Ghost>();
    public static event System.Action<Ghost> GhostCaptured;   // lo escuchan los power-ups (soltar orbes) y el jefe

    enum State { Spawning, Alive, Attacking, Lunging, Captured, Exploded }

    [Header("Captura")]
    public float captureTime = 1.2f;        // segundos de haz continuo para capturarlo
    public float decayDelay = 0.3f;         // espera antes de que el aro empiece a vaciarse
    public float decayPerSecond = 0.4f;     // cuanto se vacia el aro por segundo
    public int points = 100;
    public float hitRadius = 0.35f;         // que tan "generosa" es la mira

    [Header("Movimiento")]
    public float speed = 0.3f;
    public float speedMultiplier = 1f;      // los tipos (Timido...) lo cambian en vivo
    public Vector3 extraVelocity;           // movimiento adicional en m/s (el zigzag del Travieso)
    public bool ignoreBeamHold = false;     // true = el haz NO lo frena (Travieso)
    public float separationRadius = 0.7f;   // los fantasmas se apartan un poco entre si para no amontonarse
    public float bobHeight = 0.05f;
    public float bobSpeed = 2f;
    public float swayDegrees = 6f;
    public float popDuration = 0.5f;

    [Header("Ataque")]
    public float windupDistance = 1.3f;     // a esta distancia del jugador empieza el aviso
    public float windupTime = 0.9f;         // tiempo para capturarlo antes de que te golpee
    public float lungeTime = 0.15f;         // lo que tarda en lanzarse sobre ti
    public float holdSlowdown = 0.3f;       // velocidad de la cuenta del ataque mientras el haz lo sujeta (0 = congelado)
    public Color warnColor = new Color(1f, 0.15f, 0.1f);

    [Header("Oleadas, power-ups y jefe")]
    public float speedScale = 1f;           // el WaveManager lo sube en las oleadas rapidas (afecta todo el movimiento)
    public float dropChance = 0.15f;        // probabilidad de soltar un orbe de ectoplasma al ser capturado
    public float stunResist = 1f;           // multiplica la duracion del aturdimiento del Flash (el jefe: menos)
    public bool pushable = true;            // false = el Flash no lo empuja hacia atras (el jefe)
    public bool survivesHit = false;        // true = al golpearte no desaparece: se echa atras y sigue (el jefe)
    public float retreatDistance = 3.4f;    // a que distancia queda despues de golpearte (si survivesHit)
    public float portalScale = 1f;          // los grandes (jefe) abren un portal mas ancho
    public Color stunColor = new Color(1f, 0.95f, 0.5f);

    [Header("Aspecto del tipo")]
    public Color typeTint = Color.white;    // tinte permanente para distinguir tipos a simple vista
    [Range(0f, 1f)] public float typeTintStrength = 0f;
    public Vector3 bodyScale = Vector3.one; // los tipos lo usan para aplastarse/estirarse
    public float shiver = 0f;               // temblor del cuerpo (metros)

    [Header("Voz 3D")]
    public Vector2 voicePitchRange = new Vector2(0.85f, 1.2f);
    public float voiceVolume = 0.6f;
    public float voiceMinDistance = 0.8f;
    public float voiceMaxDistance = 9f;

    [Header("Referencias")]
    public Transform model;
    public float facingOffset = 0f;          // si el modelo mira hacia otro lado, corregir aqui (grados en Y)
    public Canvas ringCanvas;
    public Image ringFill;
    public GameObject captureBurstPrefab;

    public float Capture01 { get; private set; }
    public bool Untargetable { get; set; }            // mientras es true el haz no lo toca (ej. se esta teletransportando)
    public bool CanBeBeamed => (state == State.Alive || state == State.Attacking) && !Untargetable;
    public bool IsBeamed => Time.time - lastBeamTime < 0.1f;
    public IBeamBlocker Blocker { get; private set; }   // proteccion que tapa el haz (Escudado), si la tiene
    public ICaptureGate Gate { get; private set; }      // decide si "aro lleno" = captura (el jefe pasa de fase), si la tiene
    public bool IsStunned => Time.time < stunUntil;
    public bool IsCaptured => state == State.Captured || state == State.Exploded;   // ya no cuenta como fantasma activo
    public bool IsAttacking => state == State.Attacking;

    State state = State.Spawning;
    Camera cam;
    Vector3 modelBasePos;
    Vector3 modelBaseScale;
    float spawnT;
    float attackT;
    float lastBeamTime = -10f;
    float phase;

    // aturdimiento del Flash
    float stunUntil = -1f;
    bool knocking;
    Vector3 knockTarget;

    // salida del portal (la pone GhostSpawner con Emerge)
    bool emerging;
    Vector3 emergeFrom, emergeTo;

    AudioSource voice;
    AudioLowPassFilter voiceFilter;
    float voicePitch = 1f;

    // tinte rojo del aviso
    Renderer[] renderers;
    Color[] baseColors;
    MaterialPropertyBlock block;
    bool tinted;
    bool warnApplied;
    int[] colorIds;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int MainColorId = Shader.PropertyToID("_MainColor");

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        phase = Random.value * 10f;
        Blocker = GetComponent<IBeamBlocker>();
        Gate = GetComponent<ICaptureGate>();
        windupDistance += Random.Range(0f, 0.3f);   // cada uno empieza el aviso a una distancia un poco distinta
        if (model != null)
        {
            modelBasePos = model.localPosition;
            modelBaseScale = model.localScale;
        }
        transform.localScale = Vector3.zero;
        if (ringCanvas != null) ringCanvas.enabled = false;

        // para teñir de rojo: se guarda el color base de cada renderer (si su shader tiene _BaseColor)
        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        colorIds = new int[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            // los materiales Shader Graph (GhostCharacter_Free) usan _MainColor; los URP/Lit usan _BaseColor
            var m = renderers[i].sharedMaterial;
            int id = m == null ? 0 : m.HasProperty(MainColorId) ? MainColorId : m.HasProperty(BaseColorId) ? BaseColorId : 0;
            colorIds[i] = id;
            baseColors[i] = id != 0 ? m.GetColor(id) : Color.clear;
        }
        block = new MaterialPropertyBlock();

        // voz 3D en bucle, con un punto de inicio y tono al azar para que no suenen todos iguales
        voice = gameObject.AddComponent<AudioSource>();
        voice.clip = Sfx.GhostLoop;
        voice.loop = true;
        voice.playOnAwake = false;
        voice.spatialBlend = 1f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = voiceMinDistance;
        voice.maxDistance = voiceMaxDistance;
        voice.dopplerLevel = 0f;
        voice.volume = 0f;
        voicePitch = Random.Range(voicePitchRange.x, voicePitchRange.y);
        voice.pitch = voicePitch;
        voice.time = Random.value * voice.clip.length * 0.99f;
        voiceFilter = gameObject.AddComponent<AudioLowPassFilter>();
        voiceFilter.cutoffFrequency = 10000f;
        voice.Play();
    }

    void Start()
    {
        Sfx.PlayAt(Sfx.Pop, transform.position, 0.6f);
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    static float EaseOutCubic(float k)
    {
        float x = 1f - k;
        return 1f - x * x * x;
    }

    // Lo llama GhostSpawner justo despues de crearlo: sale del portal deslizandose de "from" a "to".
    // Mientras sale no se le puede apuntar ni se mueve hacia el jugador.
    public void Emerge(Vector3 from, Vector3 to, float duration)
    {
        emerging = true;
        emergeFrom = from;
        emergeTo = to;
        popDuration = Mathf.Max(0.1f, duration);
        transform.position = from;

        // ya mira al jugador desde el primer cuadro
        Camera c = cam != null ? cam : Camera.main;
        if (c != null)
        {
            Vector3 flat = c.transform.position - to;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat);
        }
    }

    // Usado por tipos con teletransporte: lo mueve de golpe; si estaba atacando, se echa para atras y vuelve a acercarse.
    public void Teleport(Vector3 position)
    {
        transform.position = position;
        if (state == State.Attacking) state = State.Alive;
        attackT = 0f;
    }

    public void ScaleCapture(float factor) { Capture01 = Mathf.Clamp01(Capture01 * factor); }

    public void Puff(Vector3 position, Color color) { SpawnBurst(position, color); }

    // Power-up Flash: lo deja inmovil (sin avanzar ni atacar) unos segundos. Si estaba mas cerca de "minDistance",
    // ademas lo empuja hacia atras para darte aire. Devuelve false si no se pudo aturdir (naciendo, capturado...).
    public bool Stun(float seconds, float minDistance)
    {
        if (IsCaptured || state == State.Spawning || state == State.Lunging) return false;
        stunUntil = Time.time + seconds * stunResist;
        if (state == State.Attacking) { state = State.Alive; attackT = 0f; }   // el aviso de ataque se cancela

        Camera c = cam != null ? cam : Camera.main;
        if (c != null && pushable)
        {
            Vector3 cp = c.transform.position;
            Vector3 flat = transform.position - cp;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0025f) { flat = c.transform.forward; flat.y = 0f; }
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            float d = new Vector2(transform.position.x - cp.x, transform.position.z - cp.z).magnitude;
            if (d < minDistance)
            {
                flat.Normalize();
                knockTarget = new Vector3(cp.x + flat.x * minDistance, transform.position.y, cp.z + flat.z * minDistance);
                knocking = true;
            }
        }
        return true;
    }

    // Al terminar la partida (o al caer el jefe) los fantasmas desaparecen con una explosion. "except" se salva.
    public static void VanishAll(Ghost except = null)
    {
        var copy = new List<Ghost>(All);
        foreach (var g in copy)
            if (g != null && g != except && !g.IsCaptured) g.Vanish();
    }

    void Vanish()
    {
        state = State.Exploded;
        StopAllCoroutines();
        SpawnBurst(transform.position, warnColor);
        Destroy(gameObject);
    }

    // Lo llama CaptureBeam cada frame que el haz esta sobre este fantasma.
    public void ReceiveBeam(float dt, float power)
    {
        if (!CanBeBeamed) return;
        lastBeamTime = Time.time;
        Capture01 += dt * power / captureTime;
        if (Capture01 >= 1f)
        {
            Capture01 = 1f;
            if (Gate != null && !Gate.OnBarFull()) return;   // el jefe pasa de fase en vez de ser capturado
            state = State.Captured;
            StartCoroutine(CaptureRoutine());
        }
    }

    void Update()
    {
        if (IsCaptured || state == State.Lunging) return;
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        float dt = Time.deltaTime;
        Vector3 camPos = cam.transform.position;

        // --- aparicion ---
        if (state == State.Spawning)
        {
            spawnT += dt / popDuration;
            float k = Mathf.Clamp01(spawnT);
            if (emerging)
            {
                transform.position = Vector3.Lerp(emergeFrom, emergeTo, EaseOutCubic(k));
                transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, EaseOutCubic(k));
            }
            else
            {
                transform.localScale = Vector3.one * Mathf.Max(0f, EaseOutBack(k));
            }
            if (spawnT >= 1f) { state = State.Alive; transform.localScale = Vector3.one; }
        }

        bool beamed = Time.time - lastBeamTime < 0.1f;

        // --- el aro se vacia si no lo apuntan ---
        if (!beamed && Time.time - lastBeamTime > decayDelay)
            Capture01 = Mathf.Max(0f, Capture01 - decayPerSecond * dt);

        // --- aturdido (Flash): no avanza ni ataca; si estaba muy cerca, lo empujan hacia atras ---
        bool stunned = IsStunned;
        if (stunned && knocking)
        {
            transform.position = Vector3.MoveTowards(transform.position, knockTarget, 6f * dt);
            if ((transform.position - knockTarget).sqrMagnitude < 0.0001f) knocking = false;
        }
        if (!stunned) knocking = false;

        // --- movimiento: flota hacia el jugador; al llegar a windupDistance empieza el aviso ---
        // mientras el haz lo sujeta se detiene (no avanza ni se aparta)
        if (!stunned && !(emerging && state == State.Spawning) && state != State.Attacking && (!beamed || ignoreBeamHold))
        {
            Vector3 goal = camPos + Vector3.down * 0.1f;
            Vector3 to = goal - transform.position;
            if (to.magnitude > windupDistance)
                transform.position += (to.normalized * (speed * speedMultiplier) + extraVelocity) * (dt * speedScale);
            else if (state == State.Alive && !GameSession.IsOver)
                BeginAttack();

            // separacion suave respecto a los otros fantasmas
            for (int i = 0; i < All.Count; i++)
            {
                Ghost o = All[i];
                if (o == this || o.IsCaptured) continue;
                Vector3 away = transform.position - o.transform.position;
                float d = away.magnitude;
                if (d > 0.001f && d < separationRadius)
                    transform.position += away / d * ((separationRadius - d) * 1.5f * dt);
            }
        }

        // --- aviso de ataque: se tine de rojo y se infla; al terminar se lanza ---
        float warn = 0f;
        if (state == State.Attacking)
        {
            // el haz lo frena: la cuenta del ataque avanza solo a un 30 % mientras lo estas sujetando
            attackT += dt * (beamed && !ignoreBeamHold ? holdSlowdown : 1f);
            warn = Mathf.Clamp01(attackT / windupTime);
            if (attackT >= windupTime)
            {
                state = survivesHit ? State.Lunging : State.Exploded;   // el jefe sobrevive al golpe
                StartCoroutine(HitRoutine());
                return;
            }
        }
        ApplyTint(warn);

        // mira al jugador (solo giro horizontal)
        Vector3 flat = camPos - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 6f * dt);

        // --- balanceo, flote y reaccion al haz ---
        if (model != null)
        {
            float t = Time.time + phase;
            Vector3 p = modelBasePos + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);
            Vector3 s = Vector3.Scale(modelBaseScale, bodyScale);
            if (shiver > 0f) p += Random.insideUnitSphere * shiver;
            if (beamed)
            {
                p += Random.insideUnitSphere * (0.008f + 0.02f * Capture01);
                s *= 1f + Mathf.Sin(Time.time * 45f) * 0.05f * (0.4f + Capture01);
            }
            if (stunned)
            {
                // aturdido: vibra rapido y se achata un poco
                p += Random.insideUnitSphere * 0.02f;
                s *= 1f + Mathf.Sin(Time.time * 32f) * 0.04f;
            }
            if (warn > 0f)
            {
                // se infla y tiembla cada vez mas rapido
                s *= 1f + warn * 0.25f + Mathf.Sin(Time.time * (18f + 22f * warn)) * 0.06f * warn;
                p += Random.insideUnitSphere * (0.015f * warn);
            }
            model.localPosition = p;
            model.localScale = s;
            model.localRotation = Quaternion.Euler(0f, facingOffset, Mathf.Sin(t * 1.3f) * swayDegrees);
        }

        // --- aro de captura (billboard hacia la camara) ---
        if (ringCanvas != null)
        {
            bool show = Capture01 > 0.001f;
            ringCanvas.enabled = show;
            if (show)
            {
                Vector3 toCam = (camPos - transform.position).normalized;
                var rt = ringCanvas.transform;
                rt.position = transform.position + toCam * (hitRadius * 0.6f);
                rt.rotation = Quaternion.LookRotation(rt.position - camPos);
                if (ringFill != null)
                {
                    ringFill.fillAmount = Capture01;
                    ringFill.color = Color.Lerp(new Color(0.3f, 1f, 0.9f), new Color(1f, 0.9f, 0.3f), Capture01);
                }
            }
        }

        UpdateVoice(camPos, dt);
    }

    void BeginAttack()
    {
        state = State.Attacking;
        attackT = 0f;
        Sfx.PlayAt(Sfx.Warn, transform.position, 0.8f);
        ScreenFX.Pulse(60, 160);
    }

    // 0 = color normal, 1 = rojo del todo (solo si el shader del modelo tiene _BaseColor)
    void ApplyTint(float k)
    {
        if (renderers == null) return;
        bool stun = IsStunned;
        bool need = k > 0f || stun || typeTintStrength > 0f;
        if (!need && !tinted) return;
        if (need && k <= 0f && !stun && tinted && !warnApplied) return;   // el tinte fijo del tipo ya esta puesto
        tinted = need;
        warnApplied = k > 0f || stun;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || colorIds[i] == 0) continue;
            if (!need)
            {
                renderers[i].SetPropertyBlock(null);
                continue;
            }
            Color c = Color.Lerp(baseColors[i], typeTint, typeTintStrength);
            if (k > 0f) c = Color.Lerp(c, warnColor, k * (0.6f + 0.4f * Mathf.Sin(Time.time * 20f)));
            if (stun) c = Color.Lerp(c, stunColor, 0.7f + 0.3f * Mathf.Sin(Time.time * 25f));
            c.a = baseColors[i].a;
            block.SetColor(colorIds[i], c);
            renderers[i].SetPropertyBlock(block);
        }
    }

    // La voz entra con fuerza al salir del portal y suena apagada (filtro de agudos) si esta detras de ti:
    // con eso se distingue "delante / detras" aun con un solo parlante de telefono.
    void UpdateVoice(Vector3 camPos, float dt)
    {
        if (voice == null) return;
        float target = voiceVolume * (state == State.Spawning ? Mathf.Clamp01(spawnT) : 1f);
        voice.volume = Mathf.MoveTowards(voice.volume, target, dt * 1.5f);

        Vector3 to = transform.position - camPos;
        if (to.sqrMagnitude > 0.0001f && voiceFilter != null)
        {
            float front = Vector3.Dot(cam.transform.forward, to.normalized); // 1 = de frente, -1 = a tu espalda
            float open = Mathf.InverseLerp(-0.4f, 0.5f, front);
            float cutoff = Mathf.Lerp(700f, 10000f, open * open);
            voiceFilter.cutoffFrequency = Mathf.Lerp(voiceFilter.cutoffFrequency, cutoff, 8f * dt);
        }
    }

    void SpawnBurst(Vector3 pos, Color color)
    {
        if (captureBurstPrefab == null) return;
        var go = Instantiate(captureBurstPrefab, pos, Quaternion.identity);
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            ps.Play();
        }
    }

    // El fantasma se lanza contra la camara; al llegar te quita un corazon.
    IEnumerator HitRoutine()
    {
        if (ringCanvas != null) ringCanvas.enabled = false;
        if (cam == null) cam = Camera.main;
        if (voice != null) voice.volume = 0f;

        Vector3 start = transform.position;
        Vector3 end = cam != null ? cam.transform.position + cam.transform.forward * 0.2f : start;
        float t = 0f;
        while (t < lungeTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / lungeTime);
            transform.position = Vector3.Lerp(start, end, k * k);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.4f, k);
            yield return null;
        }

        Vector3 at = cam != null ? cam.transform.position + cam.transform.forward * 0.6f : transform.position;
        bool damaged = GameSession.HitPlayer();
        if (damaged)
        {
            Sfx.PlayAt(Sfx.Hit, at, 1f);
            if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(new Color(1f, 0.05f, 0.05f), 0.6f, 0.7f);
            ScreenFX.Vibrate();
            SpawnBurst(at, warnColor);
        }
        else if (!GameSession.IsOver)
        {
            // el power-up Escudo absorbio el golpe
            Color shieldColor = new Color(0.3f, 0.9f, 1f);
            Sfx.PlayAt(Sfx.ShieldBreak, at, 1f);
            if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(shieldColor, 0.5f, 0.6f);
            ScreenFX.Pulse(90, 220);
            SpawnBurst(at, shieldColor);
            if (GameHUD.Instance != null) GameHUD.Instance.ShowHint("¡Tu escudo absorbió el golpe!", 2f);
        }

        if (survivesHit && !GameSession.IsOver && cam != null)
        {
            // el jefe no desaparece: se echa hacia atras (con un "puf") y vuelve a acercarse
            SpawnBurst(transform.position, warnColor);
            Vector3 dir = cam.transform.forward;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            Vector3 dest = cam.transform.position + dir * retreatDistance + Vector3.down * 0.1f;
            transform.position = dest;
            transform.localScale = Vector3.one;
            SpawnBurst(dest, warnColor);
            attackT = 0f;
            state = State.Alive;
            yield break;
        }
        Destroy(gameObject);
    }

    IEnumerator CaptureRoutine()
    {
        stunUntil = -1f;
        ApplyTint(0f);
        if (ringCanvas != null) ringCanvas.enabled = false;
        if (cam == null) cam = Camera.main;

        Vector3 start = transform.position;
        int awarded = GameSession.AddCapture(points);
        GhostCaptured?.Invoke(this);   // los power-ups sueltan un orbe; el jefe limpia el campo
        int mult = GameSession.Multiplier;
        Color textColor = Color.Lerp(new Color(1f, 0.92f, 0.35f), new Color(1f, 0.5f, 0.15f), (mult - 1) / (float)(GameSession.MaxMultiplier - 1));
        FloatingText.Spawn(start + Vector3.up * 0.25f, "+" + awarded + (mult > 1 ? "  x" + mult : ""), textColor, 1.8f + 0.2f * (mult - 1));
        Sfx.PlayAt(Sfx.Capture, start, 0.9f, 1f + 0.1f * (mult - 1));   // el sonido sube de tono con el combo
        SpawnBurst(start, new Color(0.3f, 1f, 0.9f));
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(Color.white, 0.35f, 0.25f);
        ScreenFX.Vibrate();

        const float duration = 0.55f;
        float t = 0f;
        float startVolume = voice != null ? voice.volume : 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            float e = k * k; // acelera hacia el final (efecto succion)

            Vector3 device = cam != null ? cam.transform.TransformPoint(0.12f, -0.16f, 0.3f) : start;
            Vector3 dir = device - start;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
            transform.position = Vector3.Lerp(start, device, e);

            // se estira hacia el aparato y se afina
            float thin = Mathf.Lerp(1f, 0.15f, e);
            transform.localScale = new Vector3(thin, thin, Mathf.Lerp(1f, 2.2f, e)) * Mathf.Lerp(1f, 0.2f, e * e);

            // la voz sube de tono y se apaga mientras lo succionan
            if (voice != null)
            {
                voice.pitch = voicePitch * Mathf.Lerp(1f, 2.2f, e);
                voice.volume = startVolume * (1f - k);
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}

// Algo que decide si "aro de captura lleno" significa capturado. El jefe lo usa para pasar de fase
// en vez de ser capturado en las dos primeras.
public interface ICaptureGate
{
    // true = el fantasma queda capturado. false = no: quien lo implementa ya reinicio el aro (ScaleCapture(0)).
    bool OnBarFull();
}
