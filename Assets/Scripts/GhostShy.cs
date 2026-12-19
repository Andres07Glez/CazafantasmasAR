using UnityEngine;

// Fantasma TIMIDO: se congela (y tiembla de verguenza) mientras esta dentro de tu pantalla,
// y avanza rapido en cuanto dejas de mirarlo. Te obliga a girar y a vigilar tu espalda.
[RequireComponent(typeof(Ghost))]
public class GhostShy : MonoBehaviour
{
    public float unseenSpeed = 0.9f;        // m/s cuando no lo miras
    public float screenMargin = 0.03f;      // cuanto cuenta como "en pantalla" (0 = borde exacto)
    public float freezeTime = 0.08f;        // se congela casi de golpe
    public float thawTime = 0.35f;          // y arranca con un poco de inercia

    Ghost ghost;
    Camera cam;

    void Awake() { ghost = GetComponent<Ghost>(); }

    // true si esta dentro del encuadre de la camara
    public bool IsLooked
    {
        get
        {
            if (cam == null) { cam = Camera.main; if (cam == null) return false; }
            Vector3 vp = cam.WorldToViewportPoint(transform.position);
            return vp.z > 0f
                && vp.x > screenMargin && vp.x < 1f - screenMargin
                && vp.y > screenMargin && vp.y < 1f - screenMargin;
        }
    }

    void Update()
    {
        if (ghost.IsCaptured) return;

        bool looked = IsLooked;
        float target = looked || ghost.speed <= 0f ? 0f : unseenSpeed / ghost.speed;
        float rate = (looked ? 1f / freezeTime : 1f / thawTime) * Mathf.Max(0.01f, Mathf.Abs(unseenSpeed / Mathf.Max(0.01f, ghost.speed)));
        ghost.speedMultiplier = Mathf.MoveTowards(ghost.speedMultiplier, target, rate * Time.deltaTime);

        // mirado: tiembla y se achica un poco; sin mirar: se estira, listo para correr
        ghost.shiver = looked ? 0.018f : 0f;
        Vector3 goal = looked ? new Vector3(1.05f, 0.9f, 1.05f) : new Vector3(0.92f, 1.1f, 0.92f);
        ghost.bodyScale = Vector3.Lerp(ghost.bodyScale, goal, 10f * Time.deltaTime);
    }
}
