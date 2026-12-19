using UnityEngine;

// Algo que puede interponerse entre el haz y un fantasma (los orbes del Escudado, y mas adelante el escudo del jefe).
public interface IBeamBlocker
{
    // true si el rayo (origin, dir normalizado) choca con la proteccion antes de llegar al fantasma; "point" es donde choca.
    bool Blocks(Vector3 origin, Vector3 dir, out Vector3 point);
    void OnBlocked();
}

// Fantasma ESCUDADO: unos orbes giran alrededor de el (y suben y bajan) y cortan el haz si cruzan la mira.
// Hay que apuntar por encima/debajo del anillo o esperar a que pase el hueco entre orbes.
[RequireComponent(typeof(Ghost))]
public class GhostShielded : MonoBehaviour, IBeamBlocker
{
    public Transform[] orbs;
    public float orbitRadius = 0.45f;        // radio del anillo (m)
    public float orbRadius = 0.17f;          // lo que "mide" cada orbe para bloquear el haz (m)
    public float degreesPerSecond = 85f;
    public float bobAmount = 0.12f;          // el anillo sube y baja (m) para que el hueco no sea fijo
    public float bobSpeed = 1.4f;

    [Header("Encendido (el jefe lo apaga al romperse el escudo)")]
    public bool startActive = true;
    public float toggleTime = 0.45f;         // lo que tardan los orbes en aparecer / salir disparados al apagarse

    Ghost ghost;
    float angle;
    float flash;
    float lastClink;
    Vector3[] orbPos;
    float active = 1f;                       // 0 = apagado, 1 = encendido (animado)
    bool wanted = true;

    public bool IsActive => wanted;
    public void SetShield(bool on) { wanted = on; }

    void Awake()
    {
        ghost = GetComponent<Ghost>();
        angle = Random.value * 360f;
        wanted = startActive;
        active = startActive ? 1f : 0f;
    }

    void Start() { PlaceOrbs(); }

    void LateUpdate()
    {
        if (orbs == null) return;
        if (ghost.IsCaptured)
        {
            foreach (var o in orbs) if (o != null && o.gameObject.activeSelf) o.gameObject.SetActive(false);
            return;
        }
        angle += degreesPerSecond * Time.deltaTime;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
        active = Mathf.MoveTowards(active, wanted ? 1f : 0f, Time.deltaTime / Mathf.Max(0.05f, toggleTime));
        PlaceOrbs();
    }

    void PlaceOrbs()
    {
        if (orbs == null || orbs.Length == 0) return;
        if (orbPos == null || orbPos.Length != orbs.Length) orbPos = new Vector3[orbs.Length];
        Vector3 c = transform.position;
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        float scale = transform.localScale.x;   // al aparecer el fantasma crece: los orbes tambien
        float spread = Mathf.Lerp(1.9f, 1f, active);   // al apagarse salen disparados hacia afuera mientras se encogen
        bool visible = active > 0.001f;
        for (int i = 0; i < orbs.Length; i++)
        {
            float a = (angle + i * 360f / orbs.Length) * Mathf.Deg2Rad;
            Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (orbitRadius * scale * spread) + Vector3.up * bob;
            orbPos[i] = p;
            if (orbs[i] == null) continue;
            if (orbs[i].gameObject.activeSelf != visible) orbs[i].gameObject.SetActive(visible);
            orbs[i].position = p;
            orbs[i].localScale = Vector3.one * (orbRadius * 2f * (1f + 0.3f * flash) * active);
        }
    }

    public bool Blocks(Vector3 origin, Vector3 dir, out Vector3 point)
    {
        point = default;
        if (orbPos == null || ghost.IsCaptured || active < 0.6f) return false;
        float ghostDepth = Vector3.Dot(transform.position - origin, dir);
        for (int i = 0; i < orbPos.Length; i++)
        {
            Vector3 v = orbPos[i] - origin;
            float d = Vector3.Dot(v, dir);
            if (d < 0.1f || d > ghostDepth + 0.05f) continue;           // detras de la mira o detras del fantasma: no tapa
            if ((v - dir * d).sqrMagnitude < orbRadius * orbRadius)
            {
                point = orbPos[i];
                return true;
            }
        }
        return false;
    }

    public void OnBlocked()
    {
        flash = 1f;
        if (Time.time - lastClink > 0.25f)
        {
            lastClink = Time.time;
            Sfx.PlayAt(Sfx.Clink, transform.position, 0.6f, Random.Range(0.9f, 1.2f));
        }
    }
}
