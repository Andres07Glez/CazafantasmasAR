using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Crea fantasmas saliendo de portales.
//  - Si ARCore ya detecto planos (pared, piso, mesa, techo), el portal se abre sobre uno de ellos y el
//    fantasma sale "desde dentro" de la superficie (el plano de oclusion tapa la parte que aun esta detras).
//  - Si no hay planos (o estas en el editor), el portal flota en el aire alrededor del jugador.
// En la Fase 6 el WaveManager llamara a SpawnGhost(); mientras tanto "practiceMode" mantiene un
// ciclo simple para probar la busqueda de fantasmas.
public class GhostSpawner : MonoBehaviour
{
    public enum Placement { Anywhere, InView, OutOfView }
    enum Kind { Air, Floor, Table, Wall, Ceiling }

    struct SpawnPoint
    {
        public Vector3 pos;       // centro del portal
        public Vector3 normal;    // hacia donde mira el portal (hacia el cuarto)
        public Kind kind;
        public float score;
    }

    public static GhostSpawner Instance { get; private set; }

    [Header("Prefabs")]
    public Ghost ghostPrefab;               // el Fantasmita basico
    public Portal portalPrefab;

    // Tipos extra que el ciclo de practica mezcla poco a poco (la herramienta del editor los rellena).
    [System.Serializable]
    public class TypeEntry
    {
        public string name;
        public Ghost prefab;
        public int minCaptured = 2;         // desde cuantas capturas empieza a salir
        public float weight = 1f;           // probabilidad relativa frente al Fantasmita (peso 2)
        [TextArea] public string firstHint; // aviso la primera vez que aparece
    }
    public TypeEntry[] practiceTypes = new TypeEntry[0];

    [Header("Donde aparecen")]
    public float minDistance = 2.4f;        // nunca mas cerca que esto (el minimo del plan es 1.2 m)
    public float maxDistance = 6.5f;
    public float preferredDistance = 3.8f;
    public float minGap = 1.2f;             // separacion minima respecto a otros fantasmas/portales
    public float minPlaneArea = 0.25f;      // m2: ignora planos diminutos
    public int samplesPerPlane = 3;
    public int hardCap = 6;                 // maximo de fantasmas a la vez (rendimiento)

    [Header("Secuencia del portal")]
    public float portalLeadTime = 0.55f;    // el portal se abre antes de que salga el fantasma
    public float emergeTime = 0.9f;
    public float surfaceOffset = 0.05f;     // el portal flota un poco delante de la pared para no tapar con el plano
    public float emergeDistance = 0.55f;    // hasta donde sale el fantasma (centro) respecto a la superficie

    [Header("Modo practica (Fase 3)")]
    public bool practiceMode = true;
    public int maxAlive = 3;
    public float scanMinSeconds = 2f;
    public float scanTimeout = 8f;
    public Vector2 spawnGap = new Vector2(4f, 7f);

    [Header("Depuracion en pantalla")]
    public bool showDebug = true;
    public TMP_Text debugLabel;

    public int Pending { get; private set; }

    public int ActiveGhosts
    {
        get
        {
            int n = Pending;
            foreach (var g in Ghost.All) if (g != null && !g.IsCaptured) n++;
            return n;
        }
    }

    ARPlaneManager planes;
    string lastSpawnInfo = "-";
    float nextDebug;

    bool PlanesAvailable => planes != null && planes.enabled && planes.subsystem != null && planes.subsystem.running;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        planes = FindAnyObjectByType<ARPlaneManager>();
        if (practiceMode) StartCoroutine(PracticeLoop());
    }

    // =====================================================================
    //  Ciclo de practica: escanea, y mantiene algunos fantasmas apareciendo
    // =====================================================================
    // Escaneo del cuarto: espera a que ARCore detecte al menos un plano (o se acabe el tiempo).
    // Lo usa el WaveManager antes de la primera oleada (y el modo practica).
    public IEnumerator ScanRoutine()
    {
        Camera cam = null;
        while (cam == null) { cam = Camera.main; yield return null; }

        // el subsistema de planos puede tardar unos cuadros en arrancar: se le da un momento antes de decidir "no hay AR"
        float wait = 0f;
        while (!PlanesAvailable && wait < 1.5f) { wait += Time.deltaTime; yield return null; }

        var scan = ScanScreen.Instance;   // pantalla de escaneo de la Fase 7 (si no esta, queda la pista de texto de antes)
        bool ar = PlanesAvailable;
        if (scan != null) scan.Begin(ar);

        bool found = true;
        if (ar)
        {
            if (scan == null && GameHUD.Instance != null)
                GameHUD.Instance.ShowHint("Mueve el teléfono despacio para escanear el cuarto", scanTimeout + 1f);
            float t = 0f;
            float timeout = scanTimeout;
            float minTime = scan != null ? Mathf.Max(scanMinSeconds, 3.5f) : scanMinSeconds;   // con la pantalla, un rato para que se vea la barra
#if UNITY_EDITOR
            timeout = Mathf.Min(timeout, 3f);   // en el editor el entorno simulado a veces no re-detecta planos al recargar: no esperar 8 s
            minTime = Mathf.Min(minTime, timeout);
#endif
            while (t < timeout && (t < minTime || planes.trackables.count == 0))
            {
                t += Time.deltaTime;
                if (scan != null)
                {
                    ScanStats(out int count, out float area);
                    // 55 % por tiempo de movimiento + 45 % por superficies encontradas (2.5 m2 = completo)
                    float p = 0.55f * Mathf.Clamp01(t / minTime) + 0.45f * Mathf.Clamp01(area / 2.5f);
                    scan.SetProgress(p, count, t > minTime && count == 0);
                }
                yield return null;
            }
            found = planes.trackables.count > 0;
        }
        else
        {
            float t = 0f;
            const float fakeScan = 1.6f;   // sin AR (editor): una barra falsa corta para ver la pantalla
            while (t < fakeScan)
            {
                t += Time.deltaTime;
                if (scan != null) scan.SetProgress(t / fakeScan, 0, false);
                yield return null;
            }
        }

        if (scan != null) yield return scan.Finish(found);
    }

    // superficies detectadas (sin contar las absorbidas por otra) y su area total
    void ScanStats(out int count, out float area)
    {
        count = 0;
        area = 0f;
        foreach (var plane in planes.trackables)
        {
            if (plane == null || plane.subsumedBy != null) continue;
            float a = plane.size.x * plane.size.y;
            if (a < 0.1f) continue;
            count++;
            area += a;
        }
    }

    IEnumerator PracticeLoop()
    {
        // 1) escaneo
        yield return ScanRoutine();

        // 2) el primero se abre a la vista, para que aprendas como funciona un portal
        if (GameHUD.Instance != null) GameHUD.Instance.ShowHint("¡Se abre un portal! Apunta con la mira y mantén el botón", 7f);
        SpawnGhost(ghostPrefab, Placement.InView);
        yield return new WaitForSeconds(2f);

        // 3) despues: mas fantasmas segun cuantos hayas atrapado; casi siempre fuera de tu vista
        while (practiceMode && !GameSession.IsOver)
        {
            int target = Mathf.Clamp(1 + GameSession.Captured / 3, 1, maxAlive);
            if (ActiveGhosts < target)
            {
                Placement pl = Random.value < 0.7f ? Placement.OutOfView : Placement.Anywhere;
                TypeEntry entry = PickType();
                SpawnGhost(entry != null ? entry.prefab : ghostPrefab, pl);
                if (entry != null && !string.IsNullOrEmpty(entry.firstHint) && shownHints.Add(entry.name) && GameHUD.Instance != null)
                    GameHUD.Instance.ShowHint(entry.firstHint, 5f);
                yield return new WaitForSeconds(Random.Range(spawnGap.x, spawnGap.y));
            }
            else
            {
                yield return new WaitForSeconds(0.25f);
            }
        }
    }

    readonly HashSet<string> shownHints = new HashSet<string>();

    // Elige un tipo extra (o null = Fantasmita) segun cuantos llevas capturados.
    TypeEntry PickType()
    {
        float total = 2f;   // peso del Fantasmita
        foreach (var t in practiceTypes)
            if (t != null && t.prefab != null && GameSession.Captured >= t.minCaptured) total += t.weight;
        float r = Random.value * total;
        if (r < 2f) return null;
        r -= 2f;
        foreach (var t in practiceTypes)
        {
            if (t == null || t.prefab == null || GameSession.Captured < t.minCaptured) continue;
            if (r < t.weight) return t;
            r -= t.weight;
        }
        return null;
    }

    // =====================================================================
    //  API publica
    // =====================================================================
    // "onSpawned" se llama justo despues de crear el fantasma (el WaveManager lo usa para subirle la velocidad).
    public bool SpawnGhost(Ghost prefab, Placement placement = Placement.Anywhere, System.Action<Ghost> onSpawned = null)
    {
        if (prefab == null || GameSession.IsOver || ActiveGhosts >= hardCap) return false;
        StartCoroutine(SpawnRoutine(prefab, placement, onSpawned));
        return true;
    }

    // Cancela los fantasmas que todavia estan saliendo de un portal (su portal se cierra vacio).
    // Se usa cuando cae el jefe o cambia de fase, para que no salgan invocados "tarde".
    public void CancelPending() { epoch++; }

    int epoch;

    IEnumerator SpawnRoutine(Ghost prefab, Placement placement, System.Action<Ghost> onSpawned)
    {
        Pending++;
        int myEpoch = epoch;
        Camera cam = Camera.main;
        if (cam == null) { Pending--; yield break; }

        SpawnPoint sp = PickSpawnPoint(cam, placement);
        lastSpawnInfo = KindName(sp.kind) + " a " + Vector3.Distance(cam.transform.position, sp.pos).ToString("0.0") + " m"
                      + (placement == Placement.OutOfView ? " (fuera de vista)" : placement == Placement.InView ? " (a la vista)" : "");

        Portal portal = null;
        if (portalPrefab != null)
        {
            Vector3 up = Mathf.Abs(Vector3.Dot(sp.normal, Vector3.up)) > 0.95f ? FlatForward(cam) : Vector3.up;
            Vector3 center = sp.pos + (sp.kind == Kind.Air ? Vector3.zero : sp.normal * surfaceOffset);
            // el sprite se ve por su cara -Z, asi que el portal "mira" al reves de la normal
            portal = Instantiate(portalPrefab, center, Quaternion.LookRotation(-sp.normal, up));
            if (!Mathf.Approximately(prefab.portalScale, 1f)) portal.diameter *= prefab.portalScale;   // el jefe abre uno mas ancho
        }
        else
        {
            Sfx.PlayAt(Sfx.PortalOpen, sp.pos, 1f);
        }

        yield return new WaitForSeconds(portalLeadTime);

        if (GameSession.IsOver || myEpoch != epoch)    // la partida termino (o se cancelo) mientras el portal se abria
        {
            Pending--;
            if (portal != null) portal.Close();
            yield break;
        }

        // el fantasma nace un poco detras del portal y sale hacia el cuarto
        Vector3 from = sp.pos - sp.normal * 0.3f;
        Vector3 to = sp.pos + sp.normal * (sp.kind == Kind.Air ? 0.4f : emergeDistance);
        Ghost ghost = Instantiate(prefab, from, Quaternion.identity);
        ghost.Emerge(from, to, emergeTime);
        onSpawned?.Invoke(ghost);
        Pending--;
        if (portal != null) portal.MarkGhostEmerged();

        yield return new WaitForSeconds(emergeTime + 0.15f);
        if (portal != null) portal.Close();
    }

    // =====================================================================
    //  Elegir donde abrir el portal
    // =====================================================================
    SpawnPoint PickSpawnPoint(Camera cam, Placement placement)
    {
        if (PlanesAvailable)
        {
            bool found = false;
            SpawnPoint best = default;
            foreach (var plane in planes.trackables)
            {
                if (plane == null || plane.subsumedBy != null) continue;
                if (plane.trackingState != TrackingState.Tracking) continue;
                Vector2 size = plane.size;
                if (size.x * size.y < minPlaneArea) continue;

                for (int i = 0; i < samplesPerPlane; i++)
                {
                    if (!TrySamplePlane(plane, cam, placement, out SpawnPoint sp)) continue;
                    if (!found || sp.score > best.score) { best = sp; found = true; }
                }
            }
            if (found) return best;
        }
        return AirPoint(cam, placement);
    }

    bool TrySamplePlane(ARPlane plane, Camera cam, Placement placement, out SpawnPoint sp)
    {
        sp = default;

        NativeArray<Vector2> boundary = plane.boundary;
        if (!boundary.IsCreated || boundary.Length < 3) return false;

        // punto al azar dentro del plano (sin pegarse a los bordes)
        Vector2 c = plane.centerInPlaneSpace;
        Vector2 e = plane.extents;
        Vector2 p = c + new Vector2(Random.Range(-e.x, e.x), Random.Range(-e.y, e.y)) * 0.8f;
        if (!InsidePolygon(p, boundary)) return false;

        Vector3 world = plane.transform.TransformPoint(new Vector3(p.x, 0f, p.y));
        Vector3 camPos = cam.transform.position;

        // la normal siempre apunta hacia donde estas tu
        Vector3 normal = plane.normal;
        if (Vector3.Dot(normal, camPos - world) < 0f) normal = -normal;

        Kind kind;
        float weight;
        switch (plane.alignment)
        {
            case PlaneAlignment.Vertical:
                if (world.y < camPos.y - 1.0f || world.y > camPos.y + 0.8f) return false; // a la altura del cuerpo
                kind = Kind.Wall; weight = 1f;
                break;
            case PlaneAlignment.HorizontalUp:
                if (world.y < camPos.y - 0.95f) { kind = Kind.Floor; weight = 1f; }
                else if (world.y < camPos.y - 0.2f) { kind = Kind.Table; weight = 0.9f; }
                else return false;                                                          // repisa sobre tu cabeza: no
                break;
            case PlaneAlignment.HorizontalDown:
                if (world.y < camPos.y + 0.4f) return false;
                kind = Kind.Ceiling; weight = 0.35f;
                break;
            default:
                return false;
        }

        float dist = Vector3.Distance(camPos, world);
        if (dist < minDistance || dist > maxDistance) return false;
        if (!ViewOk(cam, world, placement)) return false;
        if (TooCloseToOthers(world)) return false;

        float distScore = Mathf.Clamp01(1f - Mathf.Abs(dist - preferredDistance) / 3f) + 0.15f;
        sp = new SpawnPoint
        {
            pos = world,
            normal = normal,
            kind = kind,
            score = weight * distScore * Random.Range(0.6f, 1f),
        };
        return true;
    }

    // Plano "fantasma": un punto flotando en el aire alrededor del jugador (sin AR o si no hay planos).
    SpawnPoint AirPoint(Camera cam, Placement placement)
    {
        Vector3 camPos = cam.transform.position;
        Vector3 fwd = FlatForward(cam);

        float yaw;
        switch (placement)
        {
            case Placement.InView: yaw = Random.Range(-20f, 20f); break;
            case Placement.OutOfView: yaw = Random.Range(70f, 180f) * (Random.value < 0.5f ? -1f : 1f); break;
            default: yaw = Random.Range(-180f, 180f); break;
        }

        // se prueban varias veces para no caer encima de otro fantasma
        Vector3 pos = camPos;
        for (int i = 0; i < 8; i++)
        {
            float dist = placement == Placement.InView
                ? Random.Range(minDistance + 0.6f, preferredDistance + 0.4f)
                : Random.Range(minDistance + 0.3f, maxDistance - 1.5f);
            float floorY = EstimateFloorY(camPos);
            pos = camPos + Quaternion.Euler(0f, yaw, 0f) * fwd * dist;
            pos.y = Mathf.Clamp(camPos.y + Random.Range(-0.45f, 0.35f), floorY + 0.4f, floorY + 2f);
            if (!TooCloseToOthers(pos)) break;
            yaw += 40f;
        }

        Vector3 n = camPos - pos;
        n.y = 0f;
        n = n.sqrMagnitude > 0.001f ? n.normalized : -fwd;
        return new SpawnPoint { pos = pos, normal = n, kind = Kind.Air, score = 1f };
    }

    float EstimateFloorY(Vector3 camPos)
    {
        float floor = camPos.y - 1.4f;
        if (!PlanesAvailable) return floor;
        float lowest = float.MaxValue;
        foreach (var plane in planes.trackables)
        {
            if (plane == null || plane.alignment != PlaneAlignment.HorizontalUp) continue;
            if (plane.size.x * plane.size.y < 0.4f) continue;
            float y = plane.transform.position.y;
            if (y < camPos.y - 0.9f && y < lowest) lowest = y;
        }
        return lowest < float.MaxValue ? lowest : floor;
    }

    static bool ViewOk(Camera cam, Vector3 world, Placement placement)
    {
        if (placement == Placement.Anywhere) return true;
        Vector3 vp = cam.WorldToViewportPoint(world);
        if (placement == Placement.InView)
            return vp.z > 0f && vp.x > 0.2f && vp.x < 0.8f && vp.y > 0.15f && vp.y < 0.85f;
        // OutOfView: detras de ti, o claramente fuera de los bordes de la pantalla
        return vp.z < 0f || vp.x < -0.05f || vp.x > 1.05f || vp.y < -0.05f || vp.y > 1.05f;
    }

    bool TooCloseToOthers(Vector3 pos)
    {
        float r2 = minGap * minGap;
        foreach (var g in Ghost.All)
            if (g != null && !g.IsCaptured && (g.transform.position - pos).sqrMagnitude < r2) return true;
        foreach (var po in Portal.All)
            if (po != null && (po.transform.position - pos).sqrMagnitude < r2) return true;
        return false;
    }

    static string KindName(Kind k)
    {
        switch (k)
        {
            case Kind.Floor: return "piso";
            case Kind.Table: return "mesa";
            case Kind.Wall: return "pared";
            case Kind.Ceiling: return "techo";
            default: return "aire";
        }
    }

    static Vector3 FlatForward(Camera cam)
    {
        Vector3 f = cam.transform.forward;
        f.y = 0f;
        return f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
    }

    // punto dentro de un poligono (en coordenadas del plano)
    static bool InsidePolygon(Vector2 p, NativeArray<Vector2> poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Vector2 a = poly[i], b = poly[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }

    // =====================================================================
    //  Texto de depuracion (para ver en el telefono si detecto planos)
    // =====================================================================
    void Update()
    {
        if (debugLabel == null) return;
        debugLabel.enabled = showDebug;
        if (!showDebug || Time.unscaledTime < nextDebug) return;
        nextDebug = Time.unscaledTime + 0.4f;

        string planeInfo;
        if (PlanesAvailable)
        {
            int horizontal = 0, vertical = 0;
            foreach (var plane in planes.trackables)
            {
                if (plane == null || plane.subsumedBy != null) continue;
                if (plane.alignment == PlaneAlignment.Vertical) vertical++; else horizontal++;
            }
            planeInfo = "Planos: " + horizontal + " horizontales, " + vertical + " verticales";
        }
        else
        {
            planeInfo = "Planos: sin AR (modo editor)";
        }
        debugLabel.text = planeInfo
                        + "\nFantasmas: " + Ghost.All.Count + "   Portales: " + Portal.All.Count
                        + "\nUltimo portal: " + lastSpawnInfo;
    }
}
