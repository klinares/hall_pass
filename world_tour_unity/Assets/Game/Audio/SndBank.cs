using UnityEngine;

namespace WorldTour.Game.Audio
{
    /// <summary>
    /// SND1: the recordings, held by reference in the WorldAudioBank scene next to the cue clips (not in Resources, so the 2D tour build has none).
    /// Filled by the editor (SndBankBuilder.Fill) from Assets/World/Audio/Slots; no file, no component, no change.
    /// </summary>
    public sealed class SndBank : MonoBehaviour
    {
        public AudioClip[] clips;

        void Awake()
        {
            if (clips == null) return;
            foreach (AudioClip c in clips) Snd.AddRecording(c);
            Debug.Log("WT_AUDIO snd bank clips=" + clips.Length);
        }
    }
}
