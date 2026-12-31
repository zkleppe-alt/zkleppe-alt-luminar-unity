using UnityEditor;
using UnityEngine;

// The surf's tunes are streamed from disk; its loops and splashes sit ready in memory.
public sealed class LuminarSurfAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Surf/") && !assetPath.Contains("/Resources/Joust/") && !assetPath.Contains("/Resources/Duel/") && !assetPath.Contains("/Resources/Melee/") && !assetPath.Contains("/Resources/Homestead/") && !assetPath.Contains("/Resources/World/")) return;
        var im = (AudioImporter)assetImporter; bool tune = assetPath.Contains("-") && !assetPath.Contains("/World/tune-"); var s = im.defaultSampleSettings;
        s.loadType = tune ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; im.defaultSampleSettings = s;
    }
}
