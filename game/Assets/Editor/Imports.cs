using UnityEditor;
using UnityEngine;

/// <summary>Import settings by folder, so that nobody has to click them together.</summary>
public class Imports : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Icons/")) return; var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.GUI; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ; t.maxTextureSize = 2048;
    }
}

/// <summary>The same for sounds and music. Raise the version after a change, so that the sounds are imported again.</summary>
public class SoundImports : AssetPostprocessor
{
    public override uint GetVersion() => 1;
    void OnPreprocessAudio()
    {
        var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("/Music/"), web = context.selectedBuildTarget == BuildTarget.WebGL, mono = web && assetPath.Contains("/Music/valley_") && !assetPath.Contains("valley_0"); s.loadType = music && !web ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = !music ? .62f : mono ? .2f : web ? .4f : .55f; s.preloadAudioData = !music; a.defaultSampleSettings = s; a.loadInBackground = music;
        // Browsers keep music unpacked in memory, and only then can layers start at the same moment. The first layer of the valley is the wide one; the others lose next to nothing in mono and take half the room, also in the download.
        a.forceToMono = mono; var o = new SerializedObject(a); o.FindProperty("m_Normalize").boolValue = false; o.ApplyModifiedPropertiesWithoutUndo();
    }
}
