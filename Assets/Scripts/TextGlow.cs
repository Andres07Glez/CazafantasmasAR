using TMPro;
using UnityEngine;

// Le da a un texto TMP contorno oscuro y un resplandor de color (underlay) al arrancar.
// Se hace por codigo porque los cambios al material del texto no se guardan bien en la escena.
[RequireComponent(typeof(TMP_Text))]
public class TextGlow : MonoBehaviour
{
    public Color outlineColor = new Color(0.05f, 0.02f, 0.15f, 1f);
    [Range(0f, 1f)] public float outlineWidth = 0.18f;

    public bool underlay = true;
    public Color underlayColor = new Color(0.35f, 1f, 0.9f, 0.6f);
    public Vector2 underlayOffset = Vector2.zero;
    [Range(-1f, 1f)] public float underlayDilate = 0.3f;
    [Range(0f, 1f)] public float underlaySoftness = 0.6f;

    void Awake()
    {
        var t = GetComponent<TMP_Text>();
        if (outlineWidth > 0f)
        {
            t.outlineColor = (Color32)outlineColor;
            t.outlineWidth = outlineWidth;
        }
        if (underlay)
        {
            Material m = t.fontMaterial; // copia propia de este texto
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", underlayColor);
            m.SetFloat("_UnderlayOffsetX", underlayOffset.x);
            m.SetFloat("_UnderlayOffsetY", underlayOffset.y);
            m.SetFloat("_UnderlayDilate", underlayDilate);
            m.SetFloat("_UnderlaySoftness", underlaySoftness);
            t.UpdateMeshPadding();
        }
        t.SetVerticesDirty();
    }
}
