using System.IO;
using UnityEditor;
using UnityEngine;

public class BoomImport : AssetPostprocessor
{
    const string Root = "Assets/Boomasaur/Resources/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var i = (TextureImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(assetPath);
        bool ui = assetPath.StartsWith(Root + "UI/"), icon = assetPath.StartsWith(Root + "Icons/"), data = file is "scales" or "cracks";
        i.textureType = ui || icon ? TextureImporterType.Sprite : TextureImporterType.Default;
        i.sRGBTexture = !data;
        i.npotScale = TextureImporterNPOTScale.None;
        i.alphaIsTransparency = ui || icon;
        i.mipmapEnabled = !ui;
        i.filterMode = data || !ui && !icon ? FilterMode.Trilinear : FilterMode.Bilinear;
        i.anisoLevel = ui || icon ? 1 : 4;
        i.wrapMode = data ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        i.textureCompression = ui || file == "cracks" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        if (!ui && !icon) return;
        i.spriteImportMode = SpriteImportMode.Single;
        i.spritePixelsPerUnit = 100f;
        i.spriteBorder = ui ? Border(file) : Vector4.zero;
        var s = new TextureImporterSettings();
        i.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        i.SetTextureSettings(s);
    }

    static Vector4 Border(string f)
    {
        if (f.StartsWith("btn_")) return Vector4.one * 32f;
        if (f.StartsWith("fill_")) return Vector4.one * 13f;
        return f switch
        {
            "panel" => Vector4.one * 40f, "panel_deep" => Vector4.one * 36f, "bubble" => Vector4.one * 42f,
            "card" or "card_on" or "card_off" or "tab" or "tab_on" => Vector4.one * 30f,
            "pill" => Vector4.one * 26f, "trough" => Vector4.one * 17f, "zone" => Vector4.one * 18f,
            _ => Vector4.zero
        };
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var i = (ModelImporter)assetImporter;
        i.bakeAxisConversion = true;
        i.materialImportMode = ModelImporterMaterialImportMode.None;
        i.importAnimation = false;
        i.importBlendShapes = i.importCameras = i.importLights = false;
        i.importNormals = ModelImporterNormals.Import;
        i.importTangents = ModelImporterTangents.None;
        bool dino = assetPath.StartsWith(Root + "Dinos/");
        i.animationType = dino ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        i.optimizeGameObjects = false;
        i.isReadable = assetPath.Contains("/land_");
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Root)) return;
        var i = (AudioImporter)assetImporter;
        var s = i.defaultSampleSettings;
        s.loadType = assetPath.Contains("/Music/") ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        i.defaultSampleSettings = s;
    }
}
