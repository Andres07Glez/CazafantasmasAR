using UnityEngine;

// Ajusta este RectTransform al area segura de la pantalla (muesca de la camara, bordes redondeados).
// Se pone en un contenedor que ocupa todo el canvas; lo que va dentro nunca queda cortado.
public class SafeAreaFitter : MonoBehaviour
{
    RectTransform rt;
    Rect lastArea;
    Vector2Int lastRes;

    void OnEnable()
    {
        rt = (RectTransform)transform;
        Apply();
    }

    void Update()
    {
        if (Screen.safeArea != lastArea || Screen.width != lastRes.x || Screen.height != lastRes.y) Apply();
    }

    void Apply()
    {
        if (rt == null || Screen.width <= 0 || Screen.height <= 0) return;
        Rect sa = Screen.safeArea;
        lastArea = sa;
        lastRes = new Vector2Int(Screen.width, Screen.height);
        rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
