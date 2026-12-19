using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pantalla de derrota (provisional: la de Resultados completa con rango llega en la Fase 7).
// Al quedarte sin corazones: los fantasmas explotan, suena el jingle y aparece el resumen con
// los botones "Otra vez" y "Menu".
public class GameOverScreen : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text titleText;
    public TMP_Text scoreText;
    public TMP_Text statsText;
    public TMP_Text bestText;

    void OnEnable() { GameSession.GameOver += OnGameOver; }
    void OnDisable() { GameSession.GameOver -= OnGameOver; }

    void Start()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnGameOver()
    {
        Ghost.VanishAll();
        Portal.CloseAll();
        StartCoroutine(ShowRoutine());
    }

    IEnumerator ShowRoutine()
    {
        bool won = GameSession.Won;
        yield return new WaitForSecondsRealtime(won ? 1.2f : 1.1f);

        // Fase 7: la pantalla de fin es la escena Results (si no esta en Build Settings, queda el panel provisional)
        if (SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Results.unity") >= 0)
        {
            yield return FadeAndLoad("Results");
            yield break;
        }

        Camera cam = Camera.main;
        Sfx.PlayAt(won ? Sfx.Victory : Sfx.GameOver, cam != null ? cam.transform.position : Vector3.zero, 1f);

        if (titleText != null)
        {
            titleText.text = won ? "¡VICTORIA!" : "¡TE ATRAPARON!";
            titleText.color = won ? new Color(0.45f, 1f, 0.6f) : new Color(1f, 0.35f, 0.4f);
        }

        int best = PlayerPrefs.GetInt("BestScore", 0);
        if (scoreText != null) scoreText.text = GameSession.Score.ToString();
        if (statsText != null)
            statsText.text = (won ? "¡Limpiaste la casa!   ·   " : "Oleada " + GameSession.Wave + " de " + GameSession.TotalWaves + "   ·   ")
                           + "Capturados: " + GameSession.Captured + "   ·   Mejor racha: " + GameSession.BestCombo;
        if (bestText != null) bestText.text = GameSession.Score >= best && GameSession.Score > 0 ? "¡NUEVO RÉCORD!" : "RÉCORD: " + best;
        if (panel != null) panel.SetActive(true);
    }

    // fundido a negro y carga de la escena (el canvas se crea aqui mismo, no hace falta nada en la escena)
    IEnumerator FadeAndLoad(string scene)
    {
        var go = new GameObject("FundidoFinal");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        var imgGo = new GameObject("Negro", typeof(RectTransform));
        imgGo.transform.SetParent(go.transform, false);
        var rt = (RectTransform)imgGo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = imgGo.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = false;

        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / 0.5f));
            yield return null;
        }
        SceneManager.LoadScene(scene);
    }

    // los llama TapButton (se enlazan en la herramienta del editor)
    public void Retry() { SceneManager.LoadScene("Game"); }
    public void ToMenu() { SceneManager.LoadScene("MainMenu"); }
}
