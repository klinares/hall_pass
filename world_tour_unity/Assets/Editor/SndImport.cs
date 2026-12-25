using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WorldTour.Game.Audio;

/// <summary>SND1: import settings for recordings in Assets/World/Audio/Slots. Effects: mono, 22.05 kHz, decompressed. Music (the Music folder): mono, kept compressed, loaded only where it plays.</summary>
public class SndImport : AssetPostprocessor
{
    public const string Dir = "Assets/World/Audio/Slots";

    void OnPreprocessAudio()
    {
        string path = assetPath.Replace((char)92, '/');
        if (!path.StartsWith(Dir + "/")) return;
        bool music = path.StartsWith(Dir + "/Music/");
        var imp = (AudioImporter)assetImporter;
        imp.forceToMono = true;
        imp.loadInBackground = music;
        var s = imp.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = music ? 0.3f : 0.5f;
        s.sampleRateSetting = music ? AudioSampleRateSetting.PreserveSampleRate : AudioSampleRateSetting.OverrideSampleRate;
        s.sampleRateOverride = 22050;
        s.preloadAudioData = !music;
        imp.defaultSampleSettings = s;
        foreach (string platform in new[] { "WebGL", "Standalone" }) imp.ClearSampleSettingOverride(platform);
    }
}

/// <summary>Puts the recordings on the audio bank scene's object; called by WorldAudioBankBuilder.Make. No files: nothing is added.</summary>
public static class SndBankBuilder
{
    public static void Fill(GameObject host)
    {
        if (!AssetDatabase.IsValidFolder(Dir())) return;
        var clips = new List<AudioClip>();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Dir() }))
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
            string id; int slot;
            if (c == null || !Snd.ParseSlotName(c.name, out id, out slot) || (Snd.Find(id) == null && !id.StartsWith("music.")))
                throw new System.Exception("sound slot: no event for the file " + AssetDatabase.GUIDToAssetPath(guid));
            clips.Add(c);
        }
        if (clips.Count == 0) return;
        clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        host.AddComponent<SndBank>().clips = clips.ToArray();
        Debug.Log("SndBankBuilder: " + clips.Count + " recordings");
    }

    static string Dir() { return SndImport.Dir; }
}
