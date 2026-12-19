using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controla la escena del menu principal: entrada animada de los elementos, tarjeta con rango /
// mejor puntaje / mejor racha (los numeros "cuentan" hasta su valor) y la salida con fundido al juego.
public class MainMenuController : MonoBehaviour
{
    [Serializable]
    public class IntroItem
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Vector2 offset;               // de donde viene (relativo a su posicion final)
        public float delay;
        public float duration = 0.6f;
        [NonSerialized] public Vector2 home;
    }

    public TMP_Text bestScoreText;
    public TMP_Text bestComboText;
    public TMP_Text rankText;
    public TMP_Text rankNextText;
    public RectTransform rankFill;           // barra: su anchorMax.x es el avance hacia el siguiente rango
    public Image rankFillImage;
    public CanvasGroup fader;                // negro a pantalla completa
    public IntroItem[] intro;
    [Range(0f, 1f)] public float ambienceVolume = 0.12f;

    bool loading;
    AudioSource ambience;

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    void Awake()
    {
        Time.timeScale = 1f; // por si se llega desde una partida pausada o terminada
        if (intro != null)
            foreach (var it in intro)
                if (it.rect != null) it.home = it.rect.anchoredPosition;
    }

    void Start()
    {
        int best = PlayerPrefs.GetInt("BestScore", 0);
        int combo = PlayerPrefs.GetInt("BestCombo", 0);

        // todo oculto hasta que le toque entrar
        if (intro != null)
            foreach (var it in intro)
            {
                if (it.group != null) it.group.alpha = 0f;
                if (it.rect != null) it.rect.anchoredPosition = it.home + it.offset;
            }
        if (fader != null) { fader.alpha = 1f; fader.blocksRaycasts = false; }
        SetStats(0, 0, best, 0f);

        if (ambienceVolume > 0f)
        {
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = Sfx.GhostLoop;
            ambience.loop = true;
            ambience.spatialBlend = 0f;
            ambience.volume = 0f;
            ambience.Play();
        }

        StartCoroutine(IntroRoutine(best, combo));
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Application.Quit(); // boton "atras" de Android
    }

    // ---------------- entrada ----------------
    IEnumerator IntroRoutine(int best, int combo)
    {
        Vector3 listener = ListenerPos();
        StartCoroutine(FadeFader(0f, 0.7f));
        StartCoroutine(FadeAmbience(ambienceVolume, 1.5f));

        yield return new WaitForSeconds(0.3f);
        Sfx.PlayAt(Sfx.PortalOpen, listener, 0.45f);

        float longest = 0f;
        if (intro != null)
            foreach (var it in intro)
            {
                StartCoroutine(AnimateItem(it));
                longest = Mathf.Max(longest, it.delay + it.duration);
            }

        yield return new WaitForSeconds(Mathf.Max(0.6f, longest - 0.2f));
        yield return CountUp(best, combo, 1.1f);
    }

    IEnumerator AnimateItem(IntroItem it)
    {
        if (it.delay > 0f) yield return new WaitForSeconds(it.delay);
        float t = 0f;
        while (t < it.duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / it.duration);
            float e = EaseOutBack(k);
            if (it.rect != null) it.rect.anchoredPosition = it.home + it.offset * (1f - e);
            if (it.group != null) it.group.alpha = Mathf.Clamp01(k * 3f);
            yield return null;
        }
        if (it.rect != null) it.rect.anchoredPosition = it.home;
        if (it.group != null) it.group.alpha = 1f;
    }

    static float EaseOutBack(float k)
    {
        const float c1 = 1.4f, c3 = c1 + 1f;
        k -= 1f;
        return 1f + c3 * k * k * k + c1 * k * k;
    }

    // ---------------- tarjeta de estadisticas ----------------
    IEnumerator CountUp(int best, int combo, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f); // frena al final
            SetStats(Mathf.RoundToInt(best * k), Mathf.RoundToInt(combo * k), best, k);
            yield return null;
        }
        SetStats(best, combo, best, 1f);
    }

    // shownScore/shownCombo son los numeros que se ven ahora; "best" decide rango y barra; k anima la barra
    void SetStats(int shownScore, int shownCombo, int best, float k)
    {
        if (bestScoreText != null) bestScoreText.text = shownScore.ToString("N0", Inv);
        if (bestComboText != null) bestComboText.text = "x" + shownCombo;

        Color rankColor = GameRank.ColorOf(best);
        if (rankText != null)
        {
            rankText.text = GameRank.Name(best);
            rankText.color = rankColor;
        }
        if (rankFill != null) rankFill.anchorMax = new Vector2(Mathf.Max(0.001f, GameRank.Progress01(best) * k), 1f);
        if (rankFillImage != null) rankFillImage.color = rankColor;
        if (rankNextText != null)
        {
            int next = GameRank.NextThreshold(best);
            if (best <= 0) rankNextText.text = "¡Juega tu primera partida!";
            else if (next < 0) rankNextText.text = "¡Rango máximo!";
            else rankNextText.text = "Faltan " + (next - best).ToString("N0", Inv) + " para " + GameRank.Names[GameRank.Index(best) + 1];
        }
    }

    // ---------------- salida ----------------
    // Boton "JUGAR": fundido a negro y carga de la escena del juego (la AR arranca alli).
    public void Play()
    {
        if (loading) return;
        loading = true;
        StartCoroutine(PlayRoutine());
    }

    // Boton "COMO JUGAR": borra la marca del tutorial y entra al juego, que lo vuelve a mostrar.
    public void PlayWithTutorial()
    {
        PlayerPrefs.DeleteKey(GameTutorial.PrefKey);
        Play();
    }

    IEnumerator PlayRoutine()
    {
        Sfx.PlayAt(Sfx.PowerUp, ListenerPos(), 0.8f);
        if (fader != null) fader.blocksRaycasts = true;
        StartCoroutine(FadeAmbience(0f, 0.5f));
        yield return FadeFader(1f, 0.55f);
        SceneManager.LoadScene("Game");
    }

    IEnumerator FadeFader(float to, float duration)
    {
        if (fader == null) yield break;
        float from = fader.alpha, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            fader.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        fader.alpha = to;
    }

    IEnumerator FadeAmbience(float to, float duration)
    {
        if (ambience == null) yield break;
        float from = ambience.volume, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            ambience.volume = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        ambience.volume = to;
    }

    static Vector3 ListenerPos()
    {
        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }
}
