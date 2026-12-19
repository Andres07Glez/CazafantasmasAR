using TMPro;
using UnityEngine;

// Orbe de ectoplasma flotante: lo suelta un fantasma al ser capturado. Sale disparado a un lado y se queda
// flotando unos segundos; si lo apuntas con la mira un instante lo recoges (no hace falta el boton del haz).
// Parpadea al final y se apaga solo. Se arma por codigo; el arte (sprites) lo pone el PowerUpManager.
public class EctoOrb : MonoBehaviour
{
    const float AimNeeded = 0.3f;      // segundos apuntandolo para recogerlo
    const float AimAngle = 7f;         // tolerancia en grados respecto al centro de la pantalla (~0.4 m a 3.5 m)

    PowerUpManager owner;
    PowerUpType type;
    Color color;
    float life, t, seed, aimTime;
    Vector3 from, to;
    Camera cam;
    bool collected;

    SpriteRenderer glow, core, ring;
    TextMeshPro label;
    float glowBase, coreBase, ringBase;

    public static EctoOrb Spawn(PowerUpManager owner, PowerUpType type, Vector3 position, float lifetime)
    {
        var go = new GameObject("EctoOrb_" + type);
        go.transform.position = position;
        var orb = go.AddComponent<EctoOrb>();
        orb.Init(owner, type, position, lifetime);
        return orb;
    }

    void Init(PowerUpManager o, PowerUpType tp, Vector3 position, float lifetime)
    {
        owner = o;
        type = tp;
        color = PowerUpManager.ColorOf(tp);
        life = lifetime;
        seed = Random.value * 10f;
        cam = Camera.main;

        // sale disparado hacia un lado y un poco arriba, para que haya que mover la mira para recogerlo
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        float side = Random.value < 0.5f ? -1f : 1f;
        from = position;
        to = position + right * (side * Random.Range(0.45f, 0.85f)) + Vector3.up * Random.Range(0.05f, 0.4f);

        glow = MakeSprite("Halo", o.glowSprite, 0.75f, 0, out glowBase);
        ring = MakeSprite("Aro", o.ringSprite, 0.5f, 1, out ringBase);
        core = MakeSprite("Nucleo", o.coreSprite, 0.2f, 2, out coreBase);

        var lgo = new GameObject("Etiqueta");
        lgo.transform.SetParent(transform, false);
        lgo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        label = lgo.AddComponent<TextMeshPro>();
        label.text = PowerUpManager.NameOf(tp);
        label.fontSize = 1.1f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);

        Sfx.PlayAt(Sfx.OrbSpawn, position, 0.8f);
    }

    SpriteRenderer MakeSprite(string spriteName, Sprite sp, float meters, int order, out float baseScale)
    {
        var go = new GameObject(spriteName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = color;
        sr.sortingOrder = order;
        if (owner != null && owner.additiveMaterial != null) sr.sharedMaterial = owner.additiveMaterial;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
        float size = sp != null ? Mathf.Max(0.0001f, sp.bounds.size.x) : 1f;
        baseScale = meters / size;
        go.transform.localScale = Vector3.one * baseScale;
        return sr;
    }

    void Update()
    {
        if (collected) return;
        if (GameSession.IsOver) { Destroy(gameObject); return; }
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        float dt = Time.deltaTime;
        t += dt;

        // vuela desde donde estaba el fantasma hasta su sitio de flote, y despues se mece
        float k = Mathf.Clamp01(t / 0.55f);
        float e = 1f - Mathf.Pow(1f - k, 3f);
        Vector3 pos = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(Time.time * 3f + seed) * 0.04f);
        transform.position = pos;
        transform.rotation = cam.transform.rotation;   // siempre de frente a la camara

        float left = life - t;
        if (left <= 0f) { Destroy(gameObject); return; }
        float blink = left < 2.5f ? (Mathf.Repeat(Time.time * (left < 1f ? 14f : 7f), 1f) < 0.5f ? 0.3f : 1f) : 1f;
        float appear = Mathf.Clamp01(t / 0.25f);

        // apuntado: dentro de unos grados del centro de la pantalla
        Vector3 toOrb = pos - cam.transform.position;
        bool aimed = t > 0.5f && toOrb.sqrMagnitude > 0.09f && Vector3.Angle(cam.transform.forward, toOrb) < AimAngle;
        aimTime = aimed ? aimTime + dt : Mathf.Max(0f, aimTime - dt * 1.5f);
        float p = Mathf.Clamp01(aimTime / AimNeeded);

        // aspecto: al apuntarlo crece, el aro se cierra y gira mas rapido
        float pulse = 1f + 0.1f * Mathf.Sin(Time.time * 6f + seed);
        float grow = (1f + 0.5f * p) * appear;
        glow.transform.localScale = Vector3.one * (glowBase * pulse * grow);
        core.transform.localScale = Vector3.one * (coreBase * grow);
        ring.transform.localScale = Vector3.one * (ringBase * Mathf.Lerp(1f, 0.6f, p) * appear);
        ring.transform.Rotate(0f, 0f, (90f + 500f * p) * dt, Space.Self);

        glow.color = new Color(color.r, color.g, color.b, 0.55f * blink * appear);
        ring.color = new Color(color.r, color.g, color.b, 0.9f * blink * appear);
        Color c = Color.Lerp(color, Color.white, 0.55f + 0.45f * p);
        core.color = new Color(c.r, c.g, c.b, blink * appear);
        label.color = new Color(color.r, color.g, color.b, blink * appear);

        if (aimTime >= AimNeeded)
        {
            collected = true;
            owner.Collect(type, pos);
            Destroy(gameObject);
        }
    }
}
