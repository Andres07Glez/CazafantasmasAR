using UnityEditor;
using UnityEngine;

// Para moviles: limita el tamano de las texturas que estan bajo Assets/Models
// (los modelos descargados suelen traer texturas de 4K, muy pesadas para el telefono).
public class ModelImportSettings : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Models/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.crunchedCompression = false;
        if (assetPath.Contains("_Normal")) importer.textureType = TextureImporterType.NormalMap;
    }
}
