using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Fase 8: ajustes globales de pulido que NO dependen de que se re-ejecuten los menus del editor.
//  - 60 fps objetivo y pantalla siempre encendida (no se atenua mientras juegas).
//  - En la escena Game crea un Volume global con Bloom moderado y activa el post-proceso en la camara AR,
//    para que fantasmas, portales, haz y particulas aditivas "brillen" sin lavar la imagen de la camara.
// Si el bloom molesta o baja los fps, poner Enabled = false aqui o bajar Intensity.
public static class PostFX
{
    public static bool Enabled = true;
    public static float Intensity = 0.7f;      // fuerza del brillo
    public static float Scatter = 0.55f;       // que tan lejos se esparce
    public static float ThresholdHdr = 1.0f;   // con HDR: solo brilla lo que supera 1 (fantasmas, FX aditivos), no la camara
    public static float ThresholdLdr = 0.88f;  // sin HDR: umbral mas bajo (algo de la camara tambien brilla)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Game" || !Enabled) return;
        try { Apply(scene); }
        catch (System.Exception e) { Debug.LogWarning("[Cazafantasmas] PostFX desactivado por error: " + e.Message); }
    }

    static void Apply(Scene scene)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var data = cam.GetUniversalAdditionalCameraData();
        if (data == null) return;
        data.renderPostProcessing = true;

        var go = new GameObject("PostFX (Bloom)");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.layer = 0;
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;

        bool hdr = UniversalRenderPipeline.asset != null && UniversalRenderPipeline.asset.supportsHDR;
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(hdr ? ThresholdHdr : ThresholdLdr);
        bloom.intensity.Override(Intensity);
        bloom.scatter.Override(Scatter);
        bloom.clamp.Override(8f);
        bloom.highQualityFiltering.Override(false);   // rapido en movil
        bloom.maxIterations.Override(5);              // menos pasadas = mas barato
    }
}
