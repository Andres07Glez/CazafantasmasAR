using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ambiente vivo del menu principal: luciernagas de ectoplasma que suben, siluetas de fantasmas que
// pasean por el fondo, haces de luz que barren, halo que late, titulo con color cambiante y el
// fantasma 3D de la derecha, que flota y reacciona si lo tocas.
public class MenuAmbience : MonoBehaviour
{
    public Camera cam;
    public RectTransform backdrop;           // canvas de fondo (Screen Space - Camera)
    public Sprite glowSprite;
    public Sprite ghostSprite;
    public RectTransform[] beams;            // haces de luz (pivote abajo): se balancean
    public Graphic halo;                     // resplandor detras del fantasma

    [Header("Fantasma 3D")]
    public Transform hero;
    public Vector2 heroViewport = new Vector2(0.77f, 0.5f);
    public float heroDistance = 6f;
    public float heroScale = 1.15f;
    public float heroYaw = 200f;             // 180 = mira a la camara; un poco mas lo gira hacia el texto
    public Color heroEmission = new Color(0.10f, 0.13f, 0.22f);
    public float heroIntroDelay = 0.4f;

    [Header("Titulo")]
    public TMP_Text title;                   // con enableVertexGradient activado

    [Header("Particulas")]
    public int wispCount = 36;
    public int silhouetteCount = 5;

    class Drifter
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float phase, swayAmp, swaySpeed, alpha;
        public bool twinkle;
    }

    readonly List<Drifter> drifters = new List<Drifter>();
    float startTime;
    float punch, punchVel;          // resorte de "susto" al tocar el fantasma
    float jumpY, jumpVel;           // saltito
    float spin, spinVel;            // vuelta extra

    void Start()
    {
        startTime = Time.time;
        BuildDrifters();

        if (hero != null)
        {
            // un poco de brillo propio para que se vea fantasmal aunque la luz sea poca
            foreach (var r in hero.GetComponentsInChildren<Renderer>())
            {
                var m = r.material;
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", heroEmission);
                }
            }
        }
    }

    void BuildDrifters()
    {
        if (backdrop == null) return;
        Rect r = backdrop.rect;
        var rng = new System.Random(42);
        float F(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        if (ghostSprite != null)
        {
            for (int i = 0; i < silhouetteCount; i++)
            {
                float size = F(170f, 420f);
                float dir = rng.NextDouble() < 0.5 ? -1f : 1f;
                Add("Silueta", ghostSprite, size, size,
                    new Vector2(F(-r.width * 0.5f, r.width * 0.5f), F(-r.height * 0.4f, r.height * 0.4f)),
                    new Vector2(dir * F(14f, 40f), F(-4f, 4f)),
                    new Color(0.62f, 0.72f, 1f), F(0.05f, 0.11f), F(10f, 22f), F(0.3f, 0.8f), false, F(0f, 6.28f));
            }
        }
        if (glowSprite != null)
        {
            for (int i = 0; i < wispCount; i++)
            {
                float size = F(10f, 46f);
                bool cyan = rng.NextDouble() < 0.6;
                Add("Luz", glowSprite, size, size,
                    new Vector2(F(-r.width * 0.5f, r.width * 0.5f), F(-r.height * 0.5f, r.height * 0.5f)),
                    new Vector2(F(-6f, 6f), F(18f, 70f)),
                    cyan ? new Color(0.45f, 1f, 0.92f) : new Color(0.8f, 0.55f, 1f), F(0.35f, 0.9f), F(8f, 26f), F(0.4f, 1.4f), true, F(0f, 6.28f));
            }
        }
    }

    void Add(string name, Sprite sprite, float w, float h, Vector2 pos, Vector2 vel, Color color, float alpha,
             float swayAmp, float swaySpeed, bool twinkle, float phase)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(backdrop, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        color.a = alpha;
        img.color = color;
        drifters.Add(new Drifter { rt = rt, img = img, vel = vel, phase = phase, swayAmp = swayAmp, swaySpeed = swaySpeed, alpha = alpha, twinkle = twinkle });
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        k = Mathf.Clamp01(k) - 1f;
        return 1f + c3 * k * k * k + c1 * k * k;
    }

    void Update()
    {
        float t = Time.time;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        UpdateDrifters(t, dt);

        if (beams != null)
        {
            for (int i = 0; i < beams.Length; i++)
                if (beams[i] != null)
                    beams[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.35f + i * 2.1f) * 14f * (i % 2 == 0 ? 1f : -1f));
        }

        if (halo != null)
        {
            float s = 1f + 0.07f * Mathf.Sin(t * 1.3f);
            halo.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        if (title != null)
        {
            float s = 0.5f + 0.5f * Mathf.Sin(t * 0.9f);
            Color cyan = new Color(0.30f, 1f, 0.90f), violet = new Color(0.80f, 0.45f, 1f);
            Color left = Color.Lerp(cyan, violet, s), right = Color.Lerp(violet, cyan, s);
            title.colorGradient = new VertexGradient(Color.Lerp(left, Color.white, 0.55f), Color.Lerp(right, Color.white, 0.55f), left, right);
        }

        UpdateHero(t, dt);
    }

    void UpdateDrifters(float t, float dt)
    {
        if (backdrop == null) return;
        Rect r = backdrop.rect;
        float hw = r.width * 0.5f, hh = r.height * 0.5f;
        foreach (var d in drifters)
        {
            Vector2 p = d.rt.anchoredPosition;
            float margin = d.rt.sizeDelta.x;
            p += d.vel * dt;
            p.x += Mathf.Sin(t * d.swaySpeed + d.phase) * d.swayAmp * dt;
            if (p.y > hh + margin) { p.y = -hh - margin; p.x = Random.Range(-hw, hw); }
            if (p.y < -hh - margin) p.y = hh + margin;
            if (p.x > hw + margin) p.x = -hw - margin;
            if (p.x < -hw - margin) p.x = hw + margin;
            d.rt.anchoredPosition = p;

            if (d.twinkle)
            {
                Color c = d.img.color;
                c.a = d.alpha * (0.45f + 0.55f * Mathf.Sin(t * (1.2f + d.swaySpeed) + d.phase));
                d.img.color = c;
            }
        }
    }

    void UpdateHero(float t, float dt)
    {
        if (hero == null || cam == null) return;

        // resortes del susto
        punchVel += (-punch * 190f - punchVel * 11f) * dt;
        punch += punchVel * dt;
        jumpVel -= 16f * dt;
        jumpY += jumpVel * dt;
        if (jumpY < 0f) { jumpY = 0f; jumpVel = 0f; }
        spinVel *= Mathf.Exp(-2.6f * dt);
        spin += spinVel * dt;

        float intro = EaseOutBack((t - startTime - heroIntroDelay) / 0.9f);
        Vector3 basePos = cam.ViewportToWorldPoint(new Vector3(heroViewport.x, heroViewport.y, heroDistance));
        hero.position = basePos + Vector3.up * (Mathf.Sin(t * 1.4f) * 0.12f + jumpY);
        hero.rotation = Quaternion.Euler(0f, heroYaw + Mathf.Sin(t * 0.8f) * 10f + spin, Mathf.Sin(t * 1.1f) * 3f);
        float s = heroScale * Mathf.Max(0f, intro) * (1f + Mathf.Sin(t * 2.2f) * 0.015f + punch * 0.3f);
        hero.localScale = new Vector3(s * (1f - punch * 0.12f), s, s * (1f - punch * 0.12f));

        // tocar al fantasma: salta, gira y suelta un "pop"
        var ptr = Pointer.current;
        if (ptr != null && ptr.press.wasPressedThisFrame && intro > 0.8f)
        {
            Vector3 sp = cam.WorldToScreenPoint(hero.position);
            Vector2 tap = ptr.position.ReadValue();
            if (Vector2.Distance(tap, new Vector2(sp.x, sp.y)) < Screen.height * 0.24f)
            {
                punchVel += 5f;
                jumpVel = 2.6f;
                spinVel += (Random.value < 0.5f ? -1f : 1f) * 720f;
                Sfx.PlayAt(Sfx.Pop, cam.transform.position, 0.9f, Random.Range(0.8f, 1.5f));
                ScreenFX.Pulse();
            }
        }
    }
}
