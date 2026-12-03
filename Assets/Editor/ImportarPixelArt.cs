using UnityEditor;
using UnityEngine;


public class ImportarPixelArt : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        bool personagem = assetPath.StartsWith("Assets/Resources/Personagens/");
        bool efeito = assetPath.StartsWith("Assets/Resources/Efeitos/");
        if (!personagem && !efeito) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = personagem ? 128f : 100f;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
    }
}
