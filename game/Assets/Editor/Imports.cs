using UnityEditor;
using UnityEngine;

/// <summary>Import settings by folder, so that nobody has to click them together.</summary>
public class Imports : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Icons/")) return; var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.GUI; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ; t.maxTextureSize = 2048;
    }
    void OnPreprocessAudio()
    {
        var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("/Music/"); s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .55f : .62f; s.preloadAudioData = !music; a.defaultSampleSettings = s; a.loadInBackground = music; a.forceToMono = false;
    }
}
