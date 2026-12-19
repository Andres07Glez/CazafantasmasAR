using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Boton de menu con "juice": crece al pasar el dedo/mouse, se hunde al apretar, rebota al soltar,
// respira suavemente y hace "tic". Sirve en escenas con InputSystemUIInputModule (menu, resultados).
// (En la escena Game se usa TapButton / HoldButton, ver notas del plan.)
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public UnityEvent onClick = new UnityEvent();
    public Graphic glow;                     // aura detras del boton (opcional)
    public float hoverScale = 1.06f;
    public float pressScale = 0.93f;
    public float idlePulse = 0.02f;          // "respiracion" en reposo
    public bool playSound = true;

    float scale = 1f, velocity;
    bool hover, down;
    Vector3 baseScale = Vector3.one;
    Color glowBase = Color.white;
    float phase;

    void Awake()
    {
        baseScale = transform.localScale;
        if (glow != null) glowBase = glow.color;
        phase = Random.value * 6.28f;
    }

    void OnEnable() { scale = 0.85f; velocity = 0f; hover = down = false; }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        float target = down ? pressScale : hover ? hoverScale : 1f;
        // resorte: llega al objetivo con un pequeno rebote
        float acc = (target - scale) * 260f - velocity * 17f;
        velocity += acc * dt;
        scale += velocity * dt;

        float breathe = 1f + idlePulse * Mathf.Sin(Time.unscaledTime * 3f + phase);
        transform.localScale = baseScale * (scale * breathe);

        if (glow != null)
        {
            float g = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f + phase) + (hover ? 0.2f : 0f) + (down ? 0.3f : 0f);
            var c = glowBase;
            c.a = Mathf.Clamp01(glowBase.a * g);
            glow.color = c;
        }
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }

    public void OnPointerClick(PointerEventData e)
    {
        velocity += 3.2f; // rebote al soltar
        if (playSound)
        {
            Camera cam = Camera.main;
            Sfx.PlayAt(Sfx.Click, cam != null ? cam.transform.position : Vector3.zero, 0.8f);
        }
        onClick?.Invoke();
    }
}
