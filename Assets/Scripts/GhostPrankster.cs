using System.Collections;
using UnityEngine;

// Fantasma TRAVIESO: avanza en zigzag rapido (el haz NO lo frena) y, si lo apuntas mucho rato,
// desaparece con un "puf" y reaparece en otro lado perdiendo la mitad del progreso de captura.
// Te obliga a seguirlo con pulso firme y a anticipar hacia donde va.
[RequireComponent(typeof(Ghost))]
public class GhostPrankster : MonoBehaviour
{
    [Header("Zigzag")]
    public float lateralSpeed = 1.1f;         // m/s hacia los lados (ademas del avance de Ghost.speed)
    public Vector2 switchEvery = new Vector2(0.5f, 1.0f);   // cada cuanto cambia de lado (segundos)
    public float turnAccel = 6f;
    public float bobAmount = 0.35f;           // sube y baja un poco al zigzaguear (m/s)

    [Header("Teletransporte")]
    public float teleportAfter = 0.8f;        // segundos de haz acumulados antes de huir
    public float keepProgress = 0.8f;         // fraccion del aro de captura que conserva al reaparecer
    public int maxTeleports = 1;              // despues de esto solo hace zigzag (si no, con 50 % el aro nunca llegaba a llenarse)
    public Color puffColor = new Color(1f, 0.5f, 0.85f);

    Ghost ghost;
    Camera cam;
    float side = 1f;
    float nextSwitch;
    float lateral;                            // velocidad lateral actual (suavizada)
    float beamedTime;
    bool teleporting;
    int teleports;

    void Awake()
    {
        ghost = GetComponent<Ghost>();
        ghost.ignoreBeamHold = true;
        side = Random.value < 0.5f ? -1f : 1f;
    }

    void Update()
    {
        if (ghost.IsCaptured) return;
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        float dt = Time.deltaTime;

        // ---- zigzag: velocidad perpendicular a la direccion hacia el jugador ----
        if (Time.time >= nextSwitch)
        {
            side = -side;
            nextSwitch = Time.time + Random.Range(switchEvery.x, switchEvery.y);
        }
        lateral = Mathf.MoveTowards(lateral, side * lateralSpeed, turnAccel * lateralSpeed * dt);

        Vector3 toPlayer = cam.transform.position - transform.position;
        toPlayer.y = 0f;
        Vector3 perp = toPlayer.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, toPlayer.normalized) : Vector3.right;
        ghost.extraVelocity = teleporting ? Vector3.zero : perp * lateral + Vector3.up * (lateral / Mathf.Max(0.01f, lateralSpeed) * bobAmount);

        // ---- teletransporte si lo apuntan demasiado ----
        if (teleporting) return;
        if (ghost.IsBeamed) beamedTime += dt;
        else beamedTime = Mathf.Max(0f, beamedTime - dt * 0.5f);

        if (teleports < maxTeleports && beamedTime >= teleportAfter && ghost.CanBeBeamed)
            StartCoroutine(TeleportRoutine());
    }

    IEnumerator TeleportRoutine()
    {
        teleporting = true;
        teleports++;
        ghost.Untargetable = true;
        beamedTime = 0f;

        Vector3 from = transform.position;
        ghost.Puff(from, puffColor);
        Sfx.PlayAt(Sfx.Pop, from, 0.9f, 1.7f);

        // se encoge de golpe
        float t = 0f;
        while (t < 0.12f)
        {
            t += Time.deltaTime;
            ghost.bodyScale = Vector3.one * Mathf.Max(0.01f, 1f - t / 0.12f);
            yield return null;
        }

        Vector3 to = PickDestination();
        ghost.Teleport(to);
        ghost.ScaleCapture(keepProgress);
        ghost.Puff(to, puffColor);
        Sfx.PlayAt(Sfx.Pop, to, 0.9f, 1.4f);

        // reaparece con rebote
        t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.2f);
            ghost.bodyScale = Vector3.one * Mathf.Max(0.01f, k * (1f + 0.25f * Mathf.Sin(k * Mathf.PI)));
            yield return null;
        }
        ghost.bodyScale = Vector3.one;
        ghost.Untargetable = false;
        teleporting = false;
    }

    // Un punto a 45-100 grados de donde esta ahora (visto desde ti), a una distancia segura (no mas cerca del aviso de ataque).
    Vector3 PickDestination()
    {
        Vector3 cp = cam.transform.position;
        Vector3 flat = transform.position - cp;
        flat.y = 0f;
        float dist = Mathf.Clamp(flat.magnitude, ghost.windupDistance + 0.7f, 3.2f);
        if (flat.sqrMagnitude < 0.01f) flat = cam.transform.forward;
        flat.y = 0f;
        flat.Normalize();

        float angle = Random.Range(45f, 100f) * (Random.value < 0.5f ? -1f : 1f);
        Vector3 pos = cp + Quaternion.Euler(0f, angle, 0f) * flat * dist;
        pos.y = Mathf.Clamp(transform.position.y + Random.Range(-0.25f, 0.25f), cp.y - 0.6f, cp.y + 0.4f);
        return pos;
    }
}
