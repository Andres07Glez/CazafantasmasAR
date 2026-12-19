using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de escaneo del cuarto (al empezar la partida): marco con esquinas, linea que barre, un telefono
// que se mueve de lado a lado, barra de progreso y contador de superficies detectadas.
// GhostSpawner.ScanRoutine la maneja: Begin() -> SetProgress() cada cuadro -> Finish().
public class ScanScreen : MonoBehaviour
{
    public static ScanScreen Instance { get; private set; }

    public CanvasGroup group;
    public RectTransform frame;              // marco central; la linea y el telefono son hijos suyos
    public RectTransform scanLine;
    public RectTransform phone;
    public RectTransform[] corners;
    public TMP_Text title, instruction, counter, percent, readyText;
    public RectTransform barFill;            // barra: su anchorMax.x es el progreso
    public Image barFillImage;

    static readonly string[] Tips =
    {
        "Mueve el teléfono despacio, de lado a lado",
        "Apunta al piso y a las paredes",
        "Necesito buena luz para ver el cuarto",
    };

    bool active, finishing;
    bool needHelp;
    float shown, target, fillSpeed = 0.75f;
    int planeCount, lastPlaneCount;
    float punch = 1f, tipTimer;
    int tipIndex;

    void Awake()
    {
        Instance = this;
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false; }
        if (readyText != null) readyText.gameObject.SetActive(false);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Begin(bool arAvailable)
    {
        active = true;
        finishing = false;
        needHelp = false;
        shown = target = 0f;
        fillSpeed = 0.75f;
        planeCount = lastPlaneCount = 0;
        tipIndex = 0;
        tipTimer = 0f;
        if (title != null) title.text = arAvailable ? "ESCANEANDO EL CUARTO" : "PREPARANDO EL JUEGO";
        if (instruction != null) instruction.text = Tips[0];
        if (readyText != null) readyText.gameObject.SetActive(false);
        if (counter != null) counter.text = "Superficies detectadas: 0";
        StopAllCoroutines();
        StartCoroutine(Fade(1f, 0.35f));
    }

    // p: avance 0..1 (se suaviza solo); planes: superficies detectadas; help: lleva rato sin encontrar nada
    public void SetProgress(float p, int planes, bool help)
    {
        if (!active || finishing) return;
        target = Mathf.Clamp01(p);
        needHelp = help;
        planeCount = planes;
        if (planes > lastPlaneCount)
        {
            punch = 1.4f;
            Camera cam = Camera.main;
            Sfx.PlayAt(Sfx.Chime, cam != null ? cam.transform.position : Vector3.zero, 0.5f, 1f + Mathf.Min(planes, 6) * 0.06f);
            ScreenFX.Pulse(20, 60);
        }
        lastPlaneCount = planes;
        if (counter != null) counter.text = "Superficies detectadas: " + planes;
    }

    public IEnumerator Finish(bool found)
    {
        if (!active) yield break;
        finishing = true;
        target = 1f;
        fillSpeed = 2.4f;
        while (shown < 0.999f) yield return null;

        Camera cam = Camera.main;
        Vector3 pos = cam != null ? cam.transform.position : Vector3.zero;
        if (readyText != null)
        {
            readyText.text = found ? "¡LISTO!" : "¡JUGAMOS IGUAL!";
            readyText.gameObject.SetActive(true);
        }
        if (!found && instruction != null) instruction.text = "No encontré superficies: los portales flotarán en el aire";
        Sfx.PlayAt(found ? Sfx.PowerUp : Sfx.Chime, pos, 0.8f);
        if (ScreenFX.Instance != null) ScreenFX.Instance.Flash(new Color(0.5f, 1f, 0.8f), 0.3f, 0.4f);

        float t = 0f;
        const float pop = 0.35f, hold = 0.8f;
        while (t < pop + hold)
        {
            t += Time.unscaledDeltaTime;
            if (readyText != null)
            {
                float k = Mathf.Clamp01(t / pop);
                float s = Mathf.Lerp(2f, 1f, 1f - (1f - k) * (1f - k));
                readyText.rectTransform.localScale = Vector3.one * s;
                readyText.alpha = Mathf.Clamp01(k * 2f);
            }
            yield return null;
        }

        yield return Fade(0f, 0.5f);
        active = false;
        if (readyText != null) readyText.gameObject.SetActive(false);
    }

    IEnumerator Fade(float to, float duration)
    {
        if (group == null) yield break;
        float from = group.alpha, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        group.alpha = to;
    }

    void Update()
    {
        if (!active) return;
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        shown = Mathf.MoveTowards(shown, target, dt * fillSpeed);
        if (barFill != null) barFill.anchorMax = new Vector2(Mathf.Max(0.001f, shown), 1f);
        if (barFillImage != null)
            barFillImage.color = shown < 0.5f ? Color.Lerp(new Color(1f, 0.6f, 0.25f), new Color(0.35f, 0.9f, 1f), shown * 2f)
                                              : Color.Lerp(new Color(0.35f, 0.9f, 1f), new Color(0.4f, 1f, 0.55f), (shown - 0.5f) * 2f);
        if (percent != null) percent.text = Mathf.RoundToInt(shown * 100f) + "%";

        if (frame != null && scanLine != null)
        {
            float half = frame.rect.height * 0.5f - 20f;
            scanLine.anchoredPosition = new Vector2(0f, Mathf.Sin(t * 1.8f) * half);
        }
        if (phone != null)
        {
            float s = Mathf.Sin(t * 1.5f);
            phone.anchoredPosition = new Vector2(s * 190f, Mathf.Sin(t * 3f) * 10f);
            phone.localRotation = Quaternion.Euler(0f, 0f, -s * 16f);
        }
        if (corners != null)
        {
            float cs = 1f + 0.05f * Mathf.Sin(t * 3f);
            foreach (var c in corners) if (c != null) c.localScale = Vector3.one * cs;
        }

        punch = Mathf.MoveTowards(punch, 1f, dt * 2.5f);
        if (counter != null) counter.rectTransform.localScale = Vector3.one * punch;

        if (!finishing && instruction != null)
        {
            tipTimer += dt;
            if (needHelp)
            {
                instruction.text = "Apunta al piso o a una pared con textura";
            }
            else if (tipTimer > 3.2f)
            {
                tipTimer = 0f;
                tipIndex = (tipIndex + 1) % Tips.Length;
                instruction.text = Tips[tipIndex];
            }
        }
    }
}
