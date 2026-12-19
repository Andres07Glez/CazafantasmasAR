using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD del juego: puntaje con "golpecito", corazones, medidor de combo y mensajes cortos (pistas / avisos).
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    public TMP_Text scoreText;
    public TMP_Text hintText;

    [Header("Vidas")]
    public Image[] hearts;                   // el 0 es el de la izquierda; se pierde primero el de la derecha

    [Header("Combo")]
    public GameObject comboRoot;
    public TMP_Text comboText;
    public RectTransform comboFill;          // barra: su anchorMax.x indica el tiempo que queda

    [Header("Oleadas")]
    public TMP_Text waveText;                // "OLEADA 2 / 5"
    public GameObject bannerRoot;            // cartel grande que aparece al empezar / superar una oleada
    public TMP_Text bannerTitle;
    public TMP_Text bannerSub;

    [Header("Jefe")]
    public GameObject bossRoot;
    public TMP_Text bossLabel;
    public RectTransform bossFill;           // barra: su anchorMax.x es la vida que le queda

    [Header("Power-ups")]
    public Image shieldIcon;                 // aparece mientras tengas el escudo
    public Image shieldAura;                 // borde celeste en la pantalla mientras dura el escudo
    public GameObject superRoot;             // barra del Super haz
    public RectTransform superFill;

    static readonly Color HeartOn = new Color(1f, 0.25f, 0.38f, 1f);
    static readonly Color HeartOff = new Color(0.25f, 0.2f, 0.32f, 0.6f);

    float punch = 1f;
    Coroutine hintRoutine;
    int lastLives;
    int lastCaptured;
    float[] heartPunch;

    void Awake()
    {
        Instance = this;
        // partida limpia desde el primer instante (el estado es estatico y sobrevive al recargar la escena)
        Time.timeScale = 1f;
        GameSession.ResetAll();
    }
    // Asegura que haya tantos corazones como GameSession.MaxLives (clona el ultimo si faltan) y los acomoda
    // arriba a la derecha con separacion fija; el icono del escudo queda a la izquierda de la fila.
    // Asi cambiar MaxLives no obliga a re-ejecutar los menus del editor.
    void LayoutHearts()
    {
        if (hearts == null || hearts.Length == 0 || hearts[0] == null) return;
        int want = GameSession.MaxLives;
        if (hearts.Length < want)
        {
            var list = new System.Collections.Generic.List<Image>(hearts);
            var src = hearts[hearts.Length - 1];
            while (list.Count < want)
            {
                var copy = Instantiate(src.gameObject, src.transform.parent);
                copy.name = "Corazon" + list.Count;
                list.Add(copy.GetComponent<Image>());
            }
            hearts = list.ToArray();
        }
        const float size = 76f, step = 84f, margin = 60f, top = -72f;
        for (int i = 0; i < hearts.Length; i++)
        {
            var rt = hearts[i].rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(-(margin + size * 0.5f + (hearts.Length - 1 - i) * step), top);
        }
        if (shieldIcon != null)
        {
            var rt = shieldIcon.rectTransform;
            rt.anchoredPosition = new Vector2(-(margin + size * 0.5f + hearts.Length * step), top);
        }
    }

    void OnEnable() { GameSession.Changed += Refresh; }
    void OnDisable() { GameSession.Changed -= Refresh; }

    void Start()
    {
        GameSession.ResetAll();
        lastLives = GameSession.Lives;
        lastCaptured = GameSession.Captured;
        LayoutHearts();
        heartPunch = new float[hearts != null ? hearts.Length : 0];
        for (int i = 0; i < heartPunch.Length; i++) heartPunch[i] = 1f;
        Refresh();
        if (hintText != null) hintText.text = "";
        if (bannerRoot != null) bannerRoot.SetActive(false);
        if (bossRoot != null) bossRoot.SetActive(false);
        if (superRoot != null) superRoot.SetActive(false);
        if (shieldIcon != null) shieldIcon.enabled = false;
        if (shieldAura != null) shieldAura.enabled = false;
        // las pistas de inicio (escaneo, portal) las muestra GhostSpawner / WaveManager
    }

    void Refresh()
    {
        if (scoreText != null) scoreText.text = GameSession.Score.ToString();
        if (waveText != null) waveText.text = GameSession.Wave > 0 ? "OLEADA " + GameSession.Wave + " / " + GameSession.TotalWaves : "";

        if (GameSession.Captured > lastCaptured)
        {
            punch = 1.4f;
            if (GameSession.Captured == 1) ShowHint("¡Atrapado! Escucha y sigue las flechas para encontrar al siguiente", 4f);
        }
        lastCaptured = GameSession.Captured;

        if (GameSession.Lives < lastLives)
        {
            if (heartPunch != null && GameSession.Lives >= 0 && GameSession.Lives < heartPunch.Length) heartPunch[GameSession.Lives] = 1.8f;
            if (!GameSession.IsOver)
                ShowHint(GameSession.Lives == 1 ? "¡Última vida! Captura rápido" : "¡Te alcanzó! Captúralo antes de que se acerque", 2.5f);
        }
        else if (GameSession.Lives > lastLives)
        {
            // recuperaste un corazon: rebota el que vuelve
            int back = GameSession.Lives - 1;
            if (heartPunch != null && back >= 0 && back < heartPunch.Length) heartPunch[back] = 1.8f;
        }
        lastLives = GameSession.Lives;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (scoreText != null)
        {
            punch = Mathf.MoveTowards(punch, 1f, dt * 2.5f);
            scoreText.rectTransform.localScale = Vector3.one * punch;
        }

        // corazones: llenos / vacios; el ultimo late para avisar que queda poco
        if (hearts != null)
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] == null) continue;
                bool on = i < GameSession.Lives;
                hearts[i].color = on ? HeartOn : HeartOff;
                heartPunch[i] = Mathf.MoveTowards(heartPunch[i], 1f, dt * 3f);
                float s = heartPunch[i];
                if (on && GameSession.Lives == 1 && !GameSession.IsOver) s *= 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 8f);
                hearts[i].rectTransform.localScale = Vector3.one * s;
            }
        }

        // combo: solo se ve mientras se puede encadenar
        float left = GameSession.ComboTimeLeft01;
        bool showCombo = left > 0f && GameSession.Combo >= 1 && !GameSession.IsOver;
        if (comboRoot != null && comboRoot.activeSelf != showCombo) comboRoot.SetActive(showCombo);
        if (showCombo)
        {
            int m = GameSession.Multiplier;
            if (comboText != null)
            {
                comboText.text = m > 1 ? "COMBO  x" + m : "¡Encadena otra!";
                comboText.color = Color.Lerp(new Color(0.5f, 1f, 0.9f), new Color(1f, 0.55f, 0.2f), (m - 1) / (float)(GameSession.MaxMultiplier - 1));
            }
            if (comboFill != null) comboFill.anchorMax = new Vector2(left, 1f);
        }

        // escudo: icono + borde celeste mientras te quede un golpe de proteccion
        bool shield = GameSession.ShieldCharges > 0 && !GameSession.IsOver;
        if (shieldIcon != null)
        {
            shieldIcon.enabled = shield;
            if (shield) shieldIcon.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 5f));
        }
        if (shieldAura != null)
        {
            Color c = shieldAura.color;
            float goal = shield ? 0.5f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f) : 0f;
            c.a = Mathf.MoveTowards(c.a, goal, dt * 3f);
            shieldAura.color = c;
            shieldAura.enabled = c.a > 0.01f;
        }

        // Super haz: barra que se acaba
        float superLeft = PowerUpManager.Instance != null ? PowerUpManager.Instance.SuperLeft01 : 0f;
        bool superOn = superLeft > 0f && !GameSession.IsOver;
        if (superRoot != null && superRoot.activeSelf != superOn) superRoot.SetActive(superOn);
        if (superOn && superFill != null) superFill.anchorMax = new Vector2(superLeft, 1f);
    }

    // ---------- cartel de oleada ----------
    Coroutine bannerRoutine;

    public void ShowBanner(string title, string subtitle, Color color, float seconds)
    {
        if (bannerRoot == null || bannerTitle == null) return;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine(title, subtitle, color, seconds));
    }

    IEnumerator BannerRoutine(string title, string subtitle, Color color, float seconds)
    {
        bannerRoot.SetActive(true);
        bannerTitle.text = title;
        bannerTitle.color = color;
        if (bannerSub != null)
        {
            bannerSub.text = subtitle;
            bannerSub.color = Color.white;
        }
        Transform rt = bannerRoot.transform;

        const float tIn = 0.3f, tOut = 0.45f;
        float hold = Mathf.Max(0f, seconds - tIn - tOut);

        float t = 0f;
        while (t < tIn)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / tIn);
            float e = 1f - (1f - k) * (1f - k);
            rt.localScale = Vector3.one * Mathf.Lerp(1.7f, 1f, e);
            SetBannerAlpha(k);
            yield return null;
        }
        rt.localScale = Vector3.one;
        SetBannerAlpha(1f);
        yield return new WaitForSecondsRealtime(hold);

        t = 0f;
        while (t < tOut)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / tOut);
            rt.localScale = Vector3.one * (1f + 0.15f * k);
            SetBannerAlpha(1f - k);
            yield return null;
        }
        bannerRoot.SetActive(false);
        bannerRoutine = null;
    }

    void SetBannerAlpha(float a)
    {
        if (bannerTitle != null) bannerTitle.alpha = a;
        if (bannerSub != null) bannerSub.alpha = a;
    }

    // ---------- barra del jefe ----------
    // remaining01: vida que le queda (1 = llena). phase/phases solo para el rotulo.
    int lastBossPhase = -1;

    public void SetBoss(float remaining01, int phase, int phases, string bossName)
    {
        if (bossRoot == null) return;
        if (!bossRoot.activeSelf) bossRoot.SetActive(true);
        if (bossFill != null) bossFill.anchorMax = new Vector2(Mathf.Clamp01(remaining01), 1f);
        if (bossLabel != null && phase != lastBossPhase)    // el texto solo se rearma al cambiar de fase
        {
            lastBossPhase = phase;
            bossLabel.text = bossName + "   ·   FASE " + phase + " / " + phases;
        }
    }

    public void HideBoss()
    {
        lastBossPhase = -1;
        if (bossRoot != null && bossRoot.activeSelf) bossRoot.SetActive(false);
    }

    public void ShowHint(string text, float seconds)
    {
        if (hintText == null) return;
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(HintRoutine(text, seconds));
    }

    IEnumerator HintRoutine(string text, float seconds)
    {
        hintText.text = text;
        Color c = hintText.color;
        float t = 0f;
        while (t < 0.25f) { t += Time.unscaledDeltaTime; hintText.color = new Color(c.r, c.g, c.b, t / 0.25f); yield return null; }
        hintText.color = new Color(c.r, c.g, c.b, 1f);
        yield return new WaitForSecondsRealtime(seconds);
        t = 0f;
        while (t < 0.5f) { t += Time.unscaledDeltaTime; hintText.color = new Color(c.r, c.g, c.b, 1f - t / 0.5f); yield return null; }
        hintText.color = new Color(c.r, c.g, c.b, 0f);
        hintRoutine = null;
    }
}
