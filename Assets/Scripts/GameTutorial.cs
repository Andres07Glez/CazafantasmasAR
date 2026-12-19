using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tutorial integrado en la primera oleada, solo la primera vez (PlayerPrefs "TutorialDone"):
// 1) busca al fantasma  2) apunta la mira  3) mantene el boton HAZ  -> al primer capturado: "¡Muy bien!".
// Cada paso se avanza SOLO cuando el jugador lo hace (no por tiempo). Hay un boton "OMITIR".
// El menu principal tiene "COMO JUGAR" que borra la marca para volver a verlo.
public class GameTutorial : MonoBehaviour
{
    public const string PrefKey = "TutorialDone";

    // true mientras el tutorial esta en marcha: el WaveManager no repite sus propias pistas de la oleada 1
    public static bool Active { get; private set; }

    public CaptureBeam beam;
    public RectTransform card;
    public CanvasGroup cardGroup;
    public TMP_Text stepLabel, title, subtitle;
    public Image[] dots;                     // un punto por paso
    public Image reticlePulse;               // aro que late sobre la mira (paso "apunta")
    public GameObject buttonPulse;           // contenedor: aro + flecha sobre el boton HAZ (paso "mantene")
    public Image buttonRing;                 // el aro que late (hijo de buttonPulse)
    public RectTransform buttonArrow;
    public GameObject skipRoot;              // boton OMITIR (solo se ve mientras hay un paso en pantalla)

    enum Step { Wait, Find, Aim, Hold, Done }
    Step step = Step.Wait;
    float timer, lost, doneTimer;
    float cardScale = 1f;
    Vector2 cardHome, arrowHome;
    bool visible;
    bool holdFiringShown;

    void Awake()
    {
        cardHome = card != null ? card.anchoredPosition : Vector2.zero;
        arrowHome = buttonArrow != null ? buttonArrow.anchoredPosition : Vector2.zero;
    }

    void Start()
    {
        Active = PlayerPrefs.GetInt(PrefKey, 0) == 0;
        if (cardGroup != null) cardGroup.alpha = 0f;
        if (reticlePulse != null) reticlePulse.gameObject.SetActive(false);
        if (buttonPulse != null) buttonPulse.SetActive(false);
        if (!Active) gameObject.SetActive(false);
    }

    void OnDestroy() { Active = false; }

    // boton OMITIR
    public void Skip() { Finish(false); }

    void Finish(bool celebrate)
    {
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
        if (celebrate)
        {
            step = Step.Done;
            doneTimer = 2.6f;
            Show("¡MUY BIEN!", "Ya sabes cazar. ¡Cuidado con los que se acercan!", "TUTORIAL COMPLETO", 3);
            Camera cam = Camera.main;
            Sfx.PlayAt(Sfx.PowerUp, cam != null ? cam.transform.position : Vector3.zero, 0.8f);
        }
        else
        {
            Active = false;
            visible = false;
            gameObject.SetActive(false);
        }
        SetPulses(false, false);
    }

    void SetStep(Step s)
    {
        step = s;
        timer = lost = 0f;
        holdFiringShown = false;
        Camera cam = Camera.main;
        if (s != Step.Wait) Sfx.PlayAt(Sfx.Chime, cam != null ? cam.transform.position : Vector3.zero, 0.55f);

        switch (s)
        {
            case Step.Find:
                Show("¡BUSCA AL FANTASMA!", "Gira despacio o sigue las flechas de los bordes", "PASO 1 DE 3", 0);
                SetPulses(false, false);
                break;
            case Step.Aim:
                Show("APUNTA LA MIRA AL FANTASMA", "Pon el círculo del centro sobre él", "PASO 2 DE 3", 1);
                SetPulses(true, false);
                break;
            case Step.Hold:
                Show("MANTÉN EL BOTÓN «HAZ»", "Sigue apuntando hasta que se llene su aro", "PASO 3 DE 3", 2);
                SetPulses(false, true);
                break;
        }
    }

    void Show(string t, string sub, string label, int dot)
    {
        if (title != null) title.text = t;
        if (subtitle != null) subtitle.text = sub;
        if (stepLabel != null) stepLabel.text = label;
        if (dots != null)
            for (int i = 0; i < dots.Length; i++)
                if (dots[i] != null) dots[i].color = i <= dot ? new Color(0.4f, 1f, 0.9f, 1f) : new Color(1f, 1f, 1f, 0.22f);
        cardScale = 1.14f;
        visible = true;
    }

    void SetPulses(bool reticle, bool button)
    {
        if (reticlePulse != null) reticlePulse.gameObject.SetActive(reticle);
        if (buttonPulse != null) buttonPulse.SetActive(button);
    }

    static bool AnyGhostAlive()
    {
        foreach (var g in Ghost.All) if (g != null && !g.IsCaptured) return true;
        return false;
    }

    static bool AnyGhostOnScreen(Camera cam)
    {
        foreach (var g in Ghost.All)
        {
            if (g == null || g.IsCaptured) continue;
            Vector3 vp = cam.WorldToViewportPoint(g.transform.position);
            if (vp.z > 0f && vp.x > 0.08f && vp.x < 0.92f && vp.y > 0.12f && vp.y < 0.88f) return true;
        }
        return false;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateVisuals(dt);

        if (!Active) return;
        if (GameSession.IsOver)      // la partida termino sin completarlo: se esconde, pero se vuelve a mostrar la proxima vez
        {
            Active = false;
            visible = false;
            SetPulses(false, false);
            return;
        }

        if (step == Step.Done)
        {
            doneTimer -= dt;
            if (doneTimer <= 0f) { Active = false; visible = false; }
            return;
        }

        // si ya capturo uno, el tutorial cumplio su funcion
        if (GameSession.Captured >= 1) { Finish(true); return; }

        Camera cam = Camera.main;
        if (cam == null) return;

        switch (step)
        {
            case Step.Wait:
                if (GameSession.Wave >= 1 && AnyGhostAlive()) SetStep(Step.Find);
                break;

            case Step.Find:
                timer = AnyGhostOnScreen(cam) ? timer + dt : 0f;
                if (timer > 0.4f) SetStep(Step.Aim);
                break;

            case Step.Aim:
                timer = beam != null && beam.Target != null ? timer + dt : 0f;
                lost = AnyGhostOnScreen(cam) ? 0f : lost + dt;
                if (timer > 0.25f) SetStep(Step.Hold);
                else if (lost > 3f) SetStep(Step.Find);
                break;

            case Step.Hold:
                bool onTarget = beam != null && beam.Target != null;
                bool firing = beam != null && beam.IsFiring;
                if (firing && onTarget && !holdFiringShown)
                {
                    holdFiringShown = true;
                    if (title != null) title.text = "¡ASÍ! NO LO SUELTES";
                    if (subtitle != null) subtitle.text = "Mantén el haz sobre él hasta que se llene el aro";
                }
                timer = !onTarget && !firing ? timer + dt : 0f;
                if (timer > 2f) SetStep(Step.Aim);       // perdio al fantasma: vuelve a apuntar
                break;
        }
    }

    void UpdateVisuals(float dt)
    {
        if (cardGroup != null) cardGroup.alpha = Mathf.MoveTowards(cardGroup.alpha, visible ? 1f : 0f, dt * 4f);
        cardScale = Mathf.MoveTowards(cardScale, 1f, dt * 1.2f);
        if (skipRoot != null)
        {
            bool showSkip = visible && Active && step != Step.Done;
            if (skipRoot.activeSelf != showSkip) skipRoot.SetActive(showSkip);
        }
        if (card != null)
        {
            card.localScale = Vector3.one * cardScale;
            float a = cardGroup != null ? cardGroup.alpha : 1f;
            card.anchoredPosition = cardHome + new Vector2(0f, (1f - a) * -70f);
        }

        float t = Time.unscaledTime;
        float pulse = Mathf.Repeat(t * 1.2f, 1f);
        if (reticlePulse != null && reticlePulse.gameObject.activeSelf)
        {
            reticlePulse.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.45f, pulse);
            var c = reticlePulse.color; c.a = 1f - pulse; reticlePulse.color = c;
        }
        if (buttonPulse != null && buttonPulse.activeSelf)
        {
            if (buttonRing != null)
            {
                buttonRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.2f, pulse);
                var c = buttonRing.color; c.a = 1f - pulse; buttonRing.color = c;
            }
            if (buttonArrow != null) buttonArrow.anchoredPosition = arrowHome + new Vector2(0f, Mathf.Sin(t * 6f) * 18f);
        }
    }
}
