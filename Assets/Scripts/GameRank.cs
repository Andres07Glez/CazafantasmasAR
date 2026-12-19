using UnityEngine;

// Rangos de cazafantasmas segun el puntaje. Lo usan el menu principal (rango del mejor puntaje) y
// la pantalla de Resultados. Los umbrales se ajustan en la Fase 8 al probar el balance.
public static class GameRank
{
    public static readonly string[] Names = { "APRENDIZ", "CAZADOR", "MAESTRO" };
    public static readonly int[] Thresholds = { 0, 2500, 8000 };
    static readonly Color[] Colors =
    {
        new Color(0.62f, 0.82f, 1f),     // aprendiz: azul hielo
        new Color(1f, 0.82f, 0.28f),     // cazador: dorado
        new Color(1f, 0.45f, 0.95f),     // maestro: magenta neon
    };

    public static int Index(int score)
    {
        int idx = 0;
        for (int i = 0; i < Thresholds.Length; i++)
            if (score >= Thresholds[i]) idx = i;
        return idx;
    }

    public static string Name(int score) { return Names[Index(score)]; }
    public static Color ColorOf(int score) { return Colors[Index(score)]; }

    // puntaje que hace falta para el siguiente rango (-1 si ya es el maximo)
    public static int NextThreshold(int score)
    {
        int idx = Index(score);
        return idx + 1 < Thresholds.Length ? Thresholds[idx + 1] : -1;
    }

    // avance dentro del rango actual (1 si ya es el maximo)
    public static float Progress01(int score)
    {
        int idx = Index(score);
        if (idx + 1 >= Thresholds.Length) return 1f;
        float from = Thresholds[idx], to = Thresholds[idx + 1];
        return Mathf.Clamp01((score - from) / (to - from));
    }
}
