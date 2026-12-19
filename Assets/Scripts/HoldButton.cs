using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Boton de UI que se "mantiene apretado" (para el Haz de captura).
// Lee el tacto/mouse directamente del Input System: NO depende del EventSystem, porque el modulo de UI
// de XR (que exige la escena AR) no convierte los toques en "click" con el Input System nuevo.
public class HoldButton : MonoBehaviour
{
    public bool IsHeld { get; private set; }

    public Image tint;
    public Color idleColor = new Color(0.1f, 0.9f, 0.8f, 0.55f);
    public Color heldColor = new Color(0.4f, 1f, 0.9f, 0.95f);
    public float heldScale = 0.92f;
    public float hitPadding = 1.25f;    // zona tactil un poco mas grande que el dibujo (comodo para el pulgar)

    RectTransform rect;
    Canvas rootCanvas;
    int trackedTouchId = -1;
    bool mouseTracked;

    void Awake()
    {
        rect = (RectTransform)transform;
        rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
    }

    void OnDisable()
    {
        IsHeld = false;
        trackedTouchId = -1;
        mouseTracked = false;
    }

    bool Contains(Vector2 screenPos)
    {
        Vector2 center = RectTransformUtility.WorldToScreenPoint(null, rect.position); // canvas Overlay
        float radius = rect.rect.width * 0.5f * rootCanvas.scaleFactor * hitPadding;
        return (screenPos - center).sqrMagnitude <= radius * radius;
    }

    void Update()
    {
        bool held = false;

        // --- tactil (telefono): se queda "agarrado" al dedo que empezo sobre el boton ---
        var ts = Touchscreen.current;
        if (ts != null)
        {
            foreach (var t in ts.touches)
            {
                if (!t.press.isPressed) continue;
                int id = t.touchId.ReadValue();
                if (id == trackedTouchId)
                {
                    held = true;
                }
                else if (trackedTouchId < 0 && t.press.wasPressedThisFrame && Contains(t.position.ReadValue()))
                {
                    trackedTouchId = id;
                    held = true;
                }
            }
            if (!held) trackedTouchId = -1;
        }

        // --- mouse (para probar en el editor) ---
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame && Contains(mouse.position.ReadValue())) mouseTracked = true;
            if (mouseTracked && mouse.leftButton.isPressed) held = true;
            else mouseTracked = false;
        }

        IsHeld = held;

        float k = 20f * Time.unscaledDeltaTime;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (IsHeld ? heldScale : 1f), k);
        if (tint != null) tint.color = Color.Lerp(tint.color, IsHeld ? heldColor : idleColor, k);
    }
}
