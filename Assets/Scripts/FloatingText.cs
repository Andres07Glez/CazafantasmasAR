using TMPro;
using UnityEngine;

// Numero/texto 3D que sube, crece con rebote y se desvanece (ej. "+100").
public class FloatingText : MonoBehaviour
{
    TextMeshPro tmp;
    Vector3 start;
    Color color;
    Camera cam;
    float t;
    const float Life = 1.1f;

    public static void Spawn(Vector3 position, string text, Color color, float size = 1.8f)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = position;
        go.AddComponent<FloatingText>().Init(text, color, size);
    }

    void Init(string text, Color c, float size)
    {
        start = transform.position;
        color = c;
        cam = Camera.main;
        tmp = gameObject.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = c;
        tmp.rectTransform.sizeDelta = new Vector2(10f, 2f);
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / Life);

        transform.position = start + Vector3.up * (0.6f * (1f - (1f - k) * (1f - k)));

        // rebote de aparicion en el primer 20 %
        float pop = k < 0.2f ? Mathf.Sin(k / 0.2f * Mathf.PI * 0.5f) * 1.25f : Mathf.Lerp(1.25f, 1f, (k - 0.2f) / 0.2f);
        transform.localScale = Vector3.one * Mathf.Max(0f, pop);

        float alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
        tmp.color = new Color(color.r, color.g, color.b, alpha);

        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            Vector3 dir = transform.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        if (t >= Life) Destroy(gameObject);
    }
}
