using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena de Resultados: lee la partida de GameSession (estatica, sobrevive al cambio de escena) y la presenta
// como una secuencia: titulo -> puntaje que "cuenta" -> record -> estadisticas -> rango con sello -> botones.
// Tocar la pantalla (o espacio) salta la animacion y muestra todo al instante.
public class ResultsController : MonoBehaviour
{
    [Header("Titulo")]
    public TMP_Text titleText;
    public CanvasGroup titleGroup;
    public RectTransform titleRect;
    public TMP_Text subtitleText;
    public CanvasGroup subtitleGroup;

    [Header("Puntaje y record")]
    public TMP_Text scoreText;
    public CanvasGroup scoreGroup;
    public TMP_Text recordText;
    public CanvasGroup recordGroup;
    public RectTransform recordRect;

    [Header("Estadisticas")]
    public CanvasGroup statsGroup;
    public TMP_Text capturedText, comboText, accuracyText;

    [Header("Rango")]
    public CanvasGroup rankGroup;
    public TMP_Text rankText;
    public RectTransform rankStamp;
    public RectTransform rankFill;           // barra: su anchorMax.x es el avance hacia el siguiente rango
    public Image rankFillImage;
    public TMP_Text rankNextText;
    public TMP_Text rankUpText;
    public CanvasGroup rankUpGroup;
    public RectTransform rankUpRect;

    [Header("Botones y ambiente")]
    public CanvasGroup buttonsGroup;
    public CanvasGroup fader;
    public Graphic halo;
    public RectTransform confettiRoot;

    [Header("Para probar en el editor (sin haber jugado)")]
    public bool previewIfEmpty = true;
    public bool previewWon = true;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    bool won;
    int score, captured, bestCombo, wave, totalWaves, previousBest;
    float accuracy;
    bool skip, leaving;

    class Piece { public RectTransform rt; public Vector2 vel; public float spin, phase; }
    readonly List<Piece> confetti = new List<Piece>();

    void Start()
    {
        Time.timeScale = 1f;
        LoadData();
        StartCoroutine(Run());
    }

    void LoadData()
    {
        won = GameSession.Won;
        score = GameSession.Score;
        captured = GameSession.Captured;
        bestCombo = GameSession.BestCombo;
        wave = Mathf.Max(1, GameSession.Wave);
        totalWaves = GameSession.TotalWaves;
        previousBest = GameSession.PreviousBest;
        accuracy = GameSession.Accuracy01;
#if UNITY_EDITOR
        if (previewIfEmpty && !GameSession.IsOver)
        {
            won = previewWon;
            score = 8420; captured = 17; bestCombo = 4; wave = previewWon ? 5 : 3; totalWaves = 5;
            previousBest = 3100; accuracy = 0.68f;
        }
#endif
    }

    void Update()
    {
        var ptr = Pointer.current;
        var kb = Keyboard.current;
        if ((ptr != null && ptr.press.wasPressedThisFrame) || (kb != null && kb.spaceKey.wasPressedThisFrame)) skip = true;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) ToMenu();   // boton "atras" de Android

        UpdateConfetti();
    }

    // ---------------------------------------------------------------- secuencia
    IEnumerator Run()
    {
        // todo oculto al empezar
        foreach (var g in new[] { titleGroup, subtitleGroup, scoreGroup, recordGroup, statsGroup, rankGroup, rankUpGroup, buttonsGroup })
            if (g != null) g.alpha = 0f;
        if (buttonsGroup != null) { buttonsGroup.blocksRaycasts = false; buttonsGroup.interactable = false; }
        if (fader != null) { fader.alpha = 1f; fader.blocksRaycasts = false; }

        // textos que no cambian
        Color main = won ? new Color(0.45f, 1f, 0.6f) : new Color(1f, 0.38f, 0.45f);
        if (titleText != null) { titleText.text = won ? "¡VICTORIA!" : "¡TE ATRAPARON!"; titleText.color = main; }
        if (subtitleText != null)
            subtitleText.text = won ? "¡Limpiaste la casa de fantasmas!" : "Llegaste a la oleada " + wave + " de " + totalWaves;
        if (halo != null) halo.color = won ? new Color(0.35f, 0.95f, 0.55f, 0.5f) : new Color(1f, 0.25f, 0.4f, 0.5f);

        bool isRecord = score > previousBest && score > 0;
        int rankIdx = GameRank.Index(score);
        bool rankUp = score > 0 && rankIdx > GameRank.Index(previousBest);
        if (recordText != null)
        {
            recordText.text = isRecord ? "¡NUEVO RÉCORD!" : "RÉCORD: " + Mathf.Max(previousBest, score).ToString("N0", Inv);
            recordText.color = isRecord ? new Color(1f, 0.9f, 0.35f) : new Color(0.8f, 0.75f, 1f);
        }
        if (scoreText != null) scoreText.text = "0";
        if (capturedText != null) capturedText.text = "0";
        if (comboText != null) comboText.text = "x0";
        if (accuracyText != null) accuracyText.text = "0%";
        if (rankFill != null) rankFill.anchorMax = new Vector2(0.001f, 1f);
        if (rankNextText != null) rankNextText.text = "";

        StartCoroutine(FadeCanvas(fader, 0f, 0.6f));
        yield return Wait(0.5f);

        // titulo con golpe
        Sfx.PlayAt(won ? Sfx.Victory : Sfx.GameOver, ListenerPos(), 1f);
        if (!won) ScreenFX.Pulse(60, 150);
        yield return Pop(titleGroup, titleRect, 2.4f, 0.4f);
        if (won) StartCoroutine(ConfettiRoutine());
        yield return Pop(subtitleGroup, null, 1f, 0.35f);
        yield return Wait(0.35f);

        // puntaje
        yield return Pop(scoreGroup, null, 1f, 0.3f);
        yield return CountUp(scoreText, score, 1.5f, "", "", true);
        yield return Wait(0.2f);

        // record
        yield return Pop(recordGroup, recordRect, isRecord ? 2.2f : 1.2f, 0.35f);
        if (isRecord && !skip) Sfx.PlayAt(Sfx.PowerUp, ListenerPos(), 0.8f);
        yield return Wait(0.4f);

        // estadisticas
        yield return Pop(statsGroup, null, 1f, 0.35f);
        StartCoroutine(CountUp(capturedText, captured, 0.9f, "", "", false));
        StartCoroutine(CountUp(comboText, bestCombo, 0.9f, "x", "", false));
        yield return CountUp(accuracyText, Mathf.RoundToInt(accuracy * 100f), 0.9f, "", "%", false);
        yield return Wait(0.35f);

        // rango: la barra se llena y el nombre cae como un sello
        Color rankColor = GameRank.ColorOf(score);
        if (rankText != null) { rankText.text = GameRank.Name(score); rankText.color = rankColor; }
        if (rankFillImage != null) rankFillImage.color = rankColor;
        if (rankNextText != null)
        {
            int next = GameRank.NextThreshold(score);
            rankNextText.text = next < 0 ? "¡Rango máximo!" : "Faltan " + (next - score).ToString("N0", Inv) + " para " + GameRank.Names[rankIdx + 1];
        }
        yield return Pop(rankGroup, null, 1f, 0.3f);
        float target = GameRank.Progress01(score);
        float t = 0f;
        while (t < 0.9f && !skip)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.9f), 3f);
            if (rankFill != null) rankFill.anchorMax = new Vector2(Mathf.Max(0.001f, target * k), 1f);
            yield return null;
        }
        if (rankFill != null) rankFill.anchorMax = new Vector2(Mathf.Max(0.001f, target), 1f);
        if (rankStamp != null)
        {
            if (!skip) { Sfx.PlayAt(Sfx.Hit, ListenerPos(), 0.7f, 0.8f); ScreenFX.Pulse(40, 120); }
            yield return PopStamp();
        }

        if (rankUp)
        {
            if (rankUpText != null) rankUpText.text = "¡SUBISTE DE RANGO!";
            if (!skip) Sfx.PlayAt(Sfx.WaveClear, ListenerPos(), 0.9f);
            yield return Pop(rankUpGroup, rankUpRect, 1.8f, 0.4f);
        }
        yield return Wait(0.3f);

        // botones
        if (buttonsGroup != null)
        {
            t = 0f;
            while (t < 0.4f && !skip)
            {
                t += Time.unscaledDeltaTime;
                buttonsGroup.alpha = Mathf.Clamp01(t / 0.4f);
                yield return null;
            }
            buttonsGroup.alpha = 1f;
            buttonsGroup.blocksRaycasts = true;
            buttonsGroup.interactable = true;
        }
        // si la animacion se salto, que todo quede en su valor final
        FinalState(rankIdx, rankUp, isRecord);
    }

    void FinalState(int rankIdx, bool rankUp, bool isRecord)
    {
        foreach (var g in new[] { titleGroup, subtitleGroup, scoreGroup, recordGroup, statsGroup, rankGroup })
            if (g != null) g.alpha = 1f;
        if (rankUpGroup != null) rankUpGroup.alpha = rankUp ? 1f : 0f;
        foreach (var r in new[] { titleRect, recordRect, rankStamp, rankUpRect })
            if (r != null) r.localScale = Vector3.one;
        if (scoreText != null) scoreText.text = score.ToString("N0", Inv);
        if (capturedText != null) capturedText.text = captured.ToString();
        if (comboText != null) comboText.text = "x" + bestCombo;
        if (accuracyText != null) accuracyText.text = Mathf.RoundToInt(accuracy * 100f) + "%";
        if (rankFill != null) rankFill.anchorMax = new Vector2(Mathf.Max(0.001f, GameRank.Progress01(score)), 1f);
    }

    // ---------------------------------------------------------------- piezas de animacion
    // espera, pero termina enseguida si el jugador toco la pantalla
    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skip) { t += Time.unscaledDeltaTime; yield return null; }
    }

    // aparece con fundido y un golpe de escala (fromScale -> 1)
    IEnumerator Pop(CanvasGroup g, RectTransform r, float fromScale, float duration)
    {
        if (g == null) yield break;
        float t = 0f;
        while (t < duration && !skip)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float e = 1f - (1f - k) * (1f - k);
            g.alpha = Mathf.Clamp01(k * 2.5f);
            if (r != null) r.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, e);
            yield return null;
        }
        g.alpha = 1f;
        if (r != null) r.localScale = Vector3.one;
    }

    // el sello del rango: cae grande y rebota un poco
    IEnumerator PopStamp()
    {
        float t = 0f;
        const float dur = 0.45f;
        while (t < dur && !skip)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            float s = k < 0.7f ? Mathf.Lerp(3.2f, 0.9f, k / 0.7f) : Mathf.Lerp(0.9f, 1f, (k - 0.7f) / 0.3f);
            rankStamp.localScale = Vector3.one * s;
            yield return null;
        }
        rankStamp.localScale = Vector3.one;
    }

    IEnumerator CountUp(TMP_Text txt, int target, float duration, string prefix, string suffix, bool tick)
    {
        if (txt == null) yield break;
        float t = 0f;
        int last = -1;
        float nextTick = 0f;
        while (t < duration && !skip)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f);
            int v = Mathf.RoundToInt(target * k);
            if (v != last)
            {
                last = v;
                txt.text = prefix + v.ToString("N0", Inv) + suffix;
                if (tick && Time.unscaledTime >= nextTick)
                {
                    nextTick = Time.unscaledTime + 0.055f;
                    Sfx.PlayAt(Sfx.Click, ListenerPos(), 0.18f, 0.8f + 0.9f * k);
                }
            }
            yield return null;
        }
        txt.text = prefix + target.ToString("N0", Inv) + suffix;
    }

    IEnumerator FadeCanvas(CanvasGroup g, float to, float duration)
    {
        if (g == null) yield break;
        float from = g.alpha, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        g.alpha = to;
    }

    // ---------------------------------------------------------------- confeti (solo en la victoria)
    IEnumerator ConfettiRoutine()
    {
        if (confettiRoot == null) yield break;
        for (int i = 0; i < 90; i++)
        {
            SpawnPiece();
            yield return new WaitForSecondsRealtime(0.03f);
        }
    }

    void SpawnPiece()
    {
        Rect r = confettiRoot.rect;
        var go = new GameObject("Confeti", typeof(RectTransform));
        go.transform.SetParent(confettiRoot, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(Random.Range(12f, 20f), Random.Range(20f, 34f));
        rt.anchoredPosition = new Vector2(Random.Range(-r.width * 0.5f, r.width * 0.5f), r.height * 0.5f + 40f);
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        var img = go.AddComponent<Image>();
        img.color = Color.HSVToRGB(Random.value, 0.65f, 1f);
        img.raycastTarget = false;
        confetti.Add(new Piece { rt = rt, vel = new Vector2(Random.Range(-50f, 50f), -Random.Range(260f, 620f)), spin = Random.Range(-360f, 360f), phase = Random.value * 6.28f });
    }

    void UpdateConfetti()
    {
        if (confettiRoot == null || confetti.Count == 0) return;
        float dt = Time.unscaledDeltaTime;
        float bottom = -confettiRoot.rect.height * 0.5f - 60f;
        for (int i = confetti.Count - 1; i >= 0; i--)
        {
            var p = confetti[i];
            Vector2 pos = p.rt.anchoredPosition + p.vel * dt;
            pos.x += Mathf.Sin(Time.unscaledTime * 3f + p.phase) * 40f * dt;
            p.rt.anchoredPosition = pos;
            p.rt.Rotate(0f, 0f, p.spin * dt);
            if (pos.y < bottom) { Destroy(p.rt.gameObject); confetti.RemoveAt(i); }
        }
    }

    // ---------------------------------------------------------------- botones
    public void Retry() { Leave("Game"); }
    public void ToMenu() { Leave("MainMenu"); }

    void Leave(string scene)
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(LeaveRoutine(scene));
    }

    IEnumerator LeaveRoutine(string scene)
    {
        if (fader != null) fader.blocksRaycasts = true;
        yield return FadeCanvas(fader, 1f, 0.45f);
        SceneManager.LoadScene(scene);
    }

    static Vector3 ListenerPos()
    {
        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }
}
