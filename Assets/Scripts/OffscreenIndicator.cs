using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Flechas en el borde de la pantalla que apuntan a los fantasmas (y portales por abrirse) que no estas viendo.
// En AR no ves lo que tienes detras: esto te dice hacia donde girar. Cuanto mas cerca, mas rapido
// parpadea la flecha y mas rojo se pone. Si hay uno cerca y fuera de vista, el telefono vibra suave.
// Va en un RectTransform que ocupa toda la pantalla (dentro del canvas del HUD).
public class OffscreenIndicator : MonoBehaviour
{
    public Sprite arrowSprite;                 // apunta hacia ARRIBA
    public int maxArrows = 4;
    public float arrowSize = 120f;             // en unidades del canvas (1920x1080)
    public float edgeMargin = 100f;            // distancia del centro de la flecha al borde de la pantalla
    public float onScreenMargin = 0.05f;       // un fantasma a menos de esto del borde ya cuenta como "fuera"
    public Color farColor = new Color(0.3f, 1f, 0.9f);
    public Color nearColor = new Color(1f, 0.3f, 0.2f);
    public Color portalColor = new Color(0.8f, 0.5f, 1f);
    public float nearDistance = 1.5f;          // a esta distancia (o menos) la flecha ya es "roja"
    public float farDistance = 6f;             // desde esta distancia es "turquesa" y lenta

    [Header("Vibracion de aviso")]
    public bool vibrateWhenNear = true;
    public float vibrateDistance = 2.2f;

    struct Target
    {
        public Vector3 pos;
        public float dist;
        public Color color;
        public Object key;
        public bool isGhost;
    }

    RectTransform area;
    Image[] arrows;
    Camera cam;
    readonly List<Target> targets = new List<Target>(8);
    readonly Dictionary<Object, float> sideMemory = new Dictionary<Object, float>(); // lado (+1 derecha, -1 izquierda) para los que estan justo detras
    float nextPulse;

    void Awake()
    {
        area = (RectTransform)transform;
        arrows = new Image[maxArrows];
        for (int i = 0; i < maxArrows; i++)
        {
            var go = new GameObject("Flecha" + i, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(arrowSize, arrowSize);
            var img = go.AddComponent<Image>();
            img.sprite = arrowSprite;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            img.enabled = false;
            arrows[i] = img;
        }
    }

    void LateUpdate()
    {
        if (cam == null) { cam = Camera.main; if (cam == null) return; }
        float dt = Time.deltaTime;
        Vector3 camPos = cam.transform.position;

        // ---- reunir objetivos que estan fuera de pantalla ----
        targets.Clear();
        foreach (var g in Ghost.All)
        {
            if (g == null || g.IsCaptured) continue;
            TryAdd(g.transform.position, g, true, camPos, FarNearColor(Vector3.Distance(camPos, g.transform.position)));
        }
        foreach (var p in Portal.All)
        {
            if (p == null || !p.Pending) continue;
            TryAdd(p.transform.position, p, false, camPos, portalColor);
        }
        targets.Sort((a, b) => a.dist.CompareTo(b.dist));

        // ---- dibujar flechas ----
        Rect r = area.rect;
        Vector2 half = new Vector2(r.width * 0.5f - edgeMargin, r.height * 0.5f - edgeMargin);

        for (int i = 0; i < arrows.Length; i++)
        {
            Image img = arrows[i];
            if (i >= targets.Count)
            {
                FadeOut(img, dt);
                continue;
            }

            Target t = targets[i];
            Vector2 dir = ScreenDirection(t, r);
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
            dir.Normalize();

            float tx = Mathf.Abs(dir.x) > 1e-4f ? half.x / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 1e-4f ? half.y / Mathf.Abs(dir.y) : float.MaxValue;
            Vector2 target = dir * Mathf.Min(tx, ty);

            var rt = img.rectTransform;
            if (!img.enabled)
            {
                img.enabled = true;
                rt.anchoredPosition = target; // aparece directamente en su sitio
            }
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, target, 14f * dt);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

            // cuanto mas cerca, mas rapido late
            float closeness = 1f - Mathf.InverseLerp(nearDistance, farDistance, t.dist); // 0 lejos .. 1 cerca
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(3f, 14f, closeness));
            float alpha = Mathf.Lerp(0.55f, 1f, pulse);
            rt.localScale = Vector3.one * (1f + 0.15f * pulse * closeness);

            Color c = t.color;
            c.a = Mathf.MoveTowards(img.color.a, alpha, 6f * dt);
            img.color = c;
        }

        // ---- vibracion suave de proximidad ----
        if (vibrateWhenNear)
        {
            float nearest = float.MaxValue;
            foreach (var t in targets) if (t.isGhost && t.dist < nearest) nearest = t.dist;
            if (nearest < vibrateDistance && Time.time >= nextPulse)
            {
                float k = Mathf.InverseLerp(nearDistance * 0.6f, vibrateDistance, nearest); // 0 muy cerca .. 1 al limite
                nextPulse = Time.time + Mathf.Lerp(0.3f, 1.1f, k);
                ScreenFX.Pulse(30, 90);
            }
        }
    }

    void TryAdd(Vector3 pos, Object key, bool isGhost, Vector3 camPos, Color color)
    {
        Vector3 vp = cam.WorldToViewportPoint(pos);
        bool onScreen = vp.z > 0.05f
                     && vp.x > onScreenMargin && vp.x < 1f - onScreenMargin
                     && vp.y > onScreenMargin && vp.y < 1f - onScreenMargin;
        if (onScreen) return;
        targets.Add(new Target { pos = pos, dist = Vector3.Distance(camPos, pos), color = color, key = key, isGhost = isGhost });
    }

    // Direccion en pantalla (x derecha, y arriba) hacia donde hay que girar.
    Vector2 ScreenDirection(Target t, Rect r)
    {
        Vector3 v = cam.transform.InverseTransformPoint(t.pos);
        if (v.z > 0.05f)
        {
            // delante pero fuera de cuadro: la proyeccion normal es exacta
            Vector3 vp = cam.WorldToViewportPoint(t.pos);
            return new Vector2((vp.x - 0.5f) * r.width, (vp.y - 0.5f) * r.height);
        }

        // a un lado o detras: manda el lado (izquierda/derecha); la altura cuenta poco
        float x = v.x;
        if (Mathf.Abs(x) < 0.15f)
        {
            if (!sideMemory.TryGetValue(t.key, out float side))
            {
                side = Random.value < 0.5f ? -1f : 1f;
                if (sideMemory.Count > 64) sideMemory.Clear();
                sideMemory[t.key] = side;
            }
            x = 0.15f * side;
        }
        else
        {
            sideMemory[t.key] = Mathf.Sign(x);
        }
        return new Vector2(x, v.y * 0.3f);
    }

    Color FarNearColor(float dist)
    {
        return Color.Lerp(nearColor, farColor, Mathf.InverseLerp(nearDistance, farDistance, dist));
    }

    static void FadeOut(Image img, float dt)
    {
        if (!img.enabled) return;
        Color c = img.color;
        c.a = Mathf.MoveTowards(c.a, 0f, 8f * dt);
        img.color = c;
        if (c.a <= 0.001f) img.enabled = false;
    }
}
