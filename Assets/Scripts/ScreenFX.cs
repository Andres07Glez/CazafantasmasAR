using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Efectos de pantalla: flash de color y vibracion.
public class ScreenFX : MonoBehaviour
{
    public static ScreenFX Instance { get; private set; }

    public Image flash;

    Coroutine running;

    void Awake()
    {
        Instance = this;
        if (flash != null) flash.color = new Color(1f, 1f, 1f, 0f);
    }

    public void Flash(Color color, float peakAlpha = 0.5f, float duration = 0.3f)
    {
        if (flash == null) return;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(FlashRoutine(color, peakAlpha, duration));
    }

    IEnumerator FlashRoutine(Color color, float peakAlpha, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float a = peakAlpha * (1f - Mathf.Clamp01(t / duration));
            flash.color = new Color(color.r, color.g, color.b, a);
            yield return null;
        }
        flash.color = new Color(color.r, color.g, color.b, 0f);
        running = null;
    }

    public static void Vibrate()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static bool pulseBroken;
#endif

    // Vibracion corta y suave (Handheld.Vibrate es un zumbido largo y fijo). Se usa para avisar
    // que un fantasma esta cerca. Si el telefono no lo permite, simplemente no hace nada.
    public static void Pulse(int milliseconds = 30, int amplitude = 90)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (pulseBroken) return;
        try
        {
            if (vibrator == null)
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            if (vibrator == null) { pulseBroken = true; return; }
            using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, amplitude))
                vibrator.Call("vibrate", effect);
        }
        catch (System.Exception)
        {
            pulseBroken = true;
        }
#endif
    }
}
