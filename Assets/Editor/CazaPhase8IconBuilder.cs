using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

// Menu 13: instala el icono de la app (fantasma dentro de una mira de captura).
// Usa las imagenes de Assets/Art/Icon: icon_background (fondo), icon_foreground (fantasma + mira, con
// transparencia) e icon_full (compuesto). Configura el icono adaptable de Android (en Unity 6 cubre tambien el redondo y el clasico).
public static class CazaPhase8IconBuilder
{
    const string Dir = "Assets/Art/Icon/";

    [MenuItem("Cazafantasmas/13 - Instalar icono de la app")]
    public static void Apply()
    {
        var bg = Import("icon_background.png");
        var fg = Import("icon_foreground.png");
        var full = Import("icon_full.png");
        if (bg == null || fg == null || full == null)
        {
            Debug.LogError("[Cazafantasmas] Faltan imagenes en " + Dir + " (icon_background, icon_foreground, icon_full).");
            return;
        }

        // icono por defecto (todas las plataformas)
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Application);

        var android = NamedBuildTarget.Android;

        var adaptive = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
        foreach (var icon in adaptive) { icon.SetTexture(bg, 0); icon.SetTexture(fg, 1); }
        PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, adaptive);


        AssetDatabase.SaveAssets();
        Debug.Log("[Cazafantasmas] Icono instalado (adaptable: " + adaptive.Length + " tamanos). Compila el APK de nuevo para verlo.");
    }

    static Texture2D Import(string file)
    {
        string path = Dir + file;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
