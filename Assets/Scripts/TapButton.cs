using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Boton de UI que reacciona a un toque (o click del mouse en el editor). Lee el Input System directo:
// en la escena AR el EventSystem usa XRUIInputModule, que no convierte toques en "click" (ver HoldButton).
public class TapButton : MonoBehaviour
{
    public UnityEvent onTap = new UnityEvent();
    public float hitPadding = 1f;

    RectTransform rect;
    float armedAt;
    float punch = 1f;

    void Awake() { rect = (RectTransform)transform; }

    // un instante de gracia al aparecer, para que un toque que venia del juego no lo active solo
    void OnEnable() { armedAt = Time.unscaledTime + 0.7f; punch = 1f; }

    bool Contains(Vector2 screenPos)
    {
        // canvas Overlay: el punto de pantalla se compara directo con el rectangulo
        Vector2 min = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.min));
        Vector2 max = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.max));
        Vector2 c = (min + max) * 0.5f;
        Vector2 h = (max - min) * 0.5f * hitPadding;
        return Mathf.Abs(screenPos.x - c.x) <= h.x && Mathf.Abs(screenPos.y - c.y) <= h.y;
    }

    void Update()
    {
        transform.localScale = Vector3.one * punch;
        punch = Mathf.MoveTowards(punch, 1f, Time.unscaledDeltaTime * 3f);
        if (Time.unscaledTime < armedAt) return;

        bool tapped = false;
        var ts = Touchscreen.current;
        if (ts != null)
        {
            foreach (var t in ts.touches)
                if (t.press.wasPressedThisFrame && Contains(t.position.ReadValue())) tapped = true;
        }
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Contains(mouse.position.ReadValue())) tapped = true;

        if (tapped)
        {
            punch = 0.9f;
            onTap?.Invoke();
        }
    }
}
