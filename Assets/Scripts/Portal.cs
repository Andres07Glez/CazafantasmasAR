using System.Collections.Generic;
using UnityEngine;

// Portal por el que sale un fantasma. Se abre con rebote, gira, y se cierra solo cuando se lo piden.
// Es un disco (SpriteRenderers apilados) que mira hacia "normal": lo orienta GhostSpawner.
public class Portal : MonoBehaviour
{
    public static readonly List<Portal> All = new List<Portal>();

    [Header("Capas (las arma la herramienta del editor)")]
    public Transform swirlA;                 // remolino exterior
    public Transform swirlB;                 // remolino interior (gira al reves)
    public Transform rim;                    // aro del borde
    public SpriteRenderer[] sprites;         // todas las capas, para el desvanecido
    public ParticleSystem sparks;

    [Header("Ajustes")]
    public float diameter = 0.95f;           // tamano final en metros
    public float openDuration = 0.6f;
    public float closeDuration = 0.5f;

    // true mientras el fantasma todavia no sale: la flecha del borde de pantalla apunta al portal
    public bool Pending { get; private set; } = true;
    public bool IsClosing => state == State.Closing;

    enum State { Opening, Open, Closing }
    State state = State.Opening;
    float t;
    Color[] baseColors;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        if (sprites != null)
        {
            baseColors = new Color[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
                if (sprites[i] != null) baseColors[i] = sprites[i].color;
        }
        transform.localScale = Vector3.zero;
    }

    void Start()
    {
        Sfx.PlayAt(Sfx.PortalOpen, transform.position, 1f);
        ScreenFX.Pulse(40, 120);
    }

    public void MarkGhostEmerged() { Pending = false; }

    public static void CloseAll()
    {
        foreach (var p in new List<Portal>(All))
            if (p != null) p.Close();
    }

    public void Close()
    {
        if (state == State.Closing) return;
        state = State.Closing;
        t = 0f;
        Pending = false;
        if (sparks != null)
        {
            var em = sparks.emission;
            em.enabled = false;
        }
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float scale;
        float alpha = 1f;

        switch (state)
        {
            case State.Opening:
                t += dt / openDuration;
                scale = Mathf.Max(0f, EaseOutBack(Mathf.Clamp01(t)));
                alpha = Mathf.Clamp01(t * 2.5f);
                if (t >= 1f) { state = State.Open; t = 0f; }
                break;

            case State.Closing:
                t += dt / closeDuration;
                float k = Mathf.Clamp01(t);
                scale = 1f - k * k;
                alpha = 1f - k;
                if (t >= 1f) { Destroy(gameObject); return; }
                break;

            default:
                scale = 1f + 0.025f * Mathf.Sin(Time.time * 7f);
                break;
        }

        transform.localScale = Vector3.one * (diameter * scale);

        if (swirlA != null) swirlA.Rotate(0f, 0f, -75f * dt, Space.Self);
        if (swirlB != null) swirlB.Rotate(0f, 0f, 120f * dt, Space.Self);
        if (rim != null) rim.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.time * 9f));

        if (sprites != null && baseColors != null)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Color c = baseColors[i];
                c.a *= alpha;
                sprites[i].color = c;
            }
        }
    }
}
