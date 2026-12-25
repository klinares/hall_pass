using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.Game.Audio
{
    /// <summary>One named sound. Level is a peak sample (linear, 1 = full scale) at full slider; a recording is taken to peak at full scale, so it is never louder than this.</summary>
    public sealed class SndEvent
    {
        public string Id;
        public int Slots;
        public float Peak, PitchVar, VolVar, MinGap;
        public int MaxVoices;
        public bool Ambience;            // the "music + ambience" slider, else the effects slider
        public Func<float[]> Code;       // the code-made sound; null = silence until a recording is there
        public bool CodeOn;              // false: made, but likely to sound cheap, so off until someone has listened
        public bool On = true;           // the item's own switch
    }

    /// <summary>The repeat and voice limits of one event, on plain numbers so it can be tested.</summary>
    public sealed class SndGate
    {
        float _last = -1000f;
        readonly List<float> _ends = new List<float>();

        public bool TryStart(float now, float minGap, int maxVoices, float length)
        {
            if (now - _last < minGap) return false;
            _ends.RemoveAll(e => e <= now);
            if (_ends.Count >= maxVoices) return false;
            _last = now;
            _ends.Add(now + length);
            return true;
        }
    }

    /// <summary>
    /// SND1: the sound map. Game code names an event; a recording (a clip called "&lt;event&gt;_1" to "_4") plays if there is one, else the code-made sound, else nothing.
    /// Obeys the sound switch, both sliders and the first-tap rule of <see cref="Sfx"/>. Four shared voices, so the caps (none over 0.2 but the applause) never stack far.
    /// </summary>
    public static class Snd
    {
        // ---------------- switches ----------------
        /// <summary>All of SND1. False: the game sounds exactly as before.</summary>
        public static bool On = true;
        /// <summary>Recordings in Assets/World/Audio/Slots are used.</summary>
        public static bool Recordings = true;
        /// <summary>Code-made sounds are used where a slot is empty (each event also has CodeOn).</summary>
        public static bool CodeSounds = true;
        /// <summary>The soft music per place (silent anyway until files exist).</summary>
        public static bool Music = true;
        /// <summary>Doors, coins, far-off sounds and music zones watched from the world (SoundHooks).</summary>
        public static bool WorldHooks = true;
        /// <summary>A purchase plays the short till sound instead of the guitar strum.</summary>
        public static bool BuyWithoutGuitar = true;

        /// <summary>PREP27: the old code-made refuel hiss (noise). Off (the owner's static complaint): the station is silent until a recording is in brass.refuel.</summary>
        public static bool OldHiss = false;

        /// <summary>Set by the world: she walks on snow (only used when a step.snow recording exists).</summary>
        public static bool OnSnow;

        public const int VoiceCount = 4;
        public const int MaxSlots = 4;

        static readonly Dictionary<string, SndEvent> s_Events = new Dictionary<string, SndEvent>();
        static readonly Dictionary<string, SortedList<int, AudioClip>> s_Rec = new Dictionary<string, SortedList<int, AudioClip>>();
        static readonly Dictionary<string, AudioClip> s_Code = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, SndGate> s_Gates = new Dictionary<string, SndGate>();
        static readonly Dictionary<string, int> s_LastPick = new Dictionary<string, int>();
        static readonly System.Random s_Rng = new System.Random();
        static readonly HashSet<string> s_StepLogged = new HashSet<string>();
        static SndPlayer s_Player;
        static bool s_Scanned;

        static Snd() { Define(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            On = Recordings = CodeSounds = Music = WorldHooks = BuyWithoutGuitar = true;
            OldHiss = false;
            OnSnow = false; s_Player = null; s_Scanned = false;
            s_Rec.Clear(); s_Code.Clear(); s_Gates.Clear(); s_LastPick.Clear(); s_StepLogged.Clear();
        }

        static void E(string id, int slots, float peak, float pitch, float vol, float gap, int voices, Func<float[]> code = null, bool codeOn = false, bool ambience = false)
        {
            s_Events[id] = new SndEvent { Id = id, Slots = slots, Peak = peak, PitchVar = pitch, VolVar = vol, MinGap = gap, MaxVoices = voices, Code = code, CodeOn = codeOn, Ambience = ambience };
        }

        static void Define()
        {
            // these replace a sound the game already makes: recording only, the old code plays when the slot is empty
            E("ui.tap", 4, 0.087f, 0.04f, 0.1f, 0.05f, 2);
            E("ui.tick", 2, 0.1f, 0f, 0f, 0.05f, 2);
            E("ui.pop", 4, 0.15f, 0.05f, 0.1f, 0.1f, 2);
            E("sticker.peel", 2, 0.1f, 0.05f, 0.1f, 0.2f, 1);
            E("chime.win", 4, 0.2f, 0f, 0f, 6f, 1, null, false, true);
            E("chime.big", 4, 0.2f, 0f, 0f, 6f, 1, null, false, true);
            E("card.open", 3, 0.12f, 0.03f, 0.1f, 0.15f, 1);
            E("card.close", 3, 0.12f, 0.03f, 0.1f, 0.15f, 1);
            E("bus.go", 2, 0.15f, 0.03f, 0.1f, 1f, 1);
            E("gig.done", 2, 0.2f, 0f, 0f, 2f, 1);
            E("stop.unlocked", 2, 0.2f, 0f, 0f, 2f, 1);
            E("crowd.cheer", 4, 0.4f, 0.02f, 0.1f, 1.2f, 1);
            E("brass.refuel", 3, 0.14f, 0.05f, 0.1f, 0.8f, 1);
            E("step.stone", 4, 0.09f, 0.06f, 0.15f, 0.2f, 2);
            E("step.wood", 4, 0.1f, 0.06f, 0.15f, 0.2f, 2);
            E("step.carpet", 4, 0.06f, 0.06f, 0.15f, 0.2f, 2);
            E("step.grass", 4, 0.07f, 0.06f, 0.15f, 0.2f, 2);
            E("step.hard", 4, 0.1f, 0.06f, 0.15f, 0.2f, 2);
            E("step.snow", 4, 0.07f, 0.06f, 0.15f, 0.2f, 2);
            // events that were silent
            E("answer.right", 4, 0.14f, 0f, 0.1f, 0.5f, 1, SndSynth.Right, true);
            E("answer.wrong", 2, 0.16f, 0.03f, 0.1f, 0.5f, 1);                                  // empty slot: the game's own soft thud
            E("coin", 4, 0.12f, 0.03f, 0.1f, 0.8f, 1, SndSynth.Coin, true);
            E("shop.buy", 3, 0.15f, 0.02f, 0.1f, 1f, 1, SndSynth.Till, true);
            E("sticker.found", 3, 0.16f, 0f, 0.05f, 2f, 1, SndSynth.Sticker, true);
            E("job.done", 3, 0.16f, 0f, 0f, 3f, 1, SndSynth.Done, true);
            E("door", 3, 0.14f, 0.05f, 0.1f, 1f, 1, SndSynth.Latch, true);
            E("page.turn", 4, 0.08f, 0.08f, 0.15f, 0.25f, 1, SndSynth.Page, false);
            E("cloth", 4, 0.08f, 0.08f, 0.15f, 0.6f, 1, SndSynth.Cloth, false);
            E("cafe.cup", 4, 0.1f, 0.05f, 0.15f, 1f, 1, SndSynth.Cup, true);
            E("cafe.oven", 2, 0.12f, 0f, 0f, 3f, 1, SndSynth.Ding, true);
            E("cafe.bell", 2, 0.12f, 0.02f, 0.1f, 3f, 1);
            E("dog.collar", 4, 0.07f, 0.08f, 0.15f, 3f, 1, SndSynth.Collar, false);
            E("dog.pant", 2, 0.1f, 0.03f, 0.1f, 8f, 1);
            E("dog.bark", 4, 0.14f, 0.05f, 0.15f, 8f, 1);
            E("dog.station", 2, 0.1f, 0f, 0.05f, 0.5f, 1, SndSynth.Ping, true);
            E("brass.bell", 2, 0.16f, 0.01f, 0.05f, 4f, 1, SndSynth.StationBell, true);
            E("brass.whistle", 2, 0.16f, 0.02f, 0.1f, 8f, 1);
            E("brass.puff", 4, 0.1f, 0.08f, 0.15f, 1f, 1, SndSynth.Puff, false);
            E("brass.gear", 4, 0.12f, 0.04f, 0.1f, 0.8f, 1, SndSynth.Gears, true);
            E("brass.token", 2, 0.1f, 0.03f, 0.1f, 0.15f, 2, SndSynth.Ping, true);
            E("brass.propeller", 1, 0.06f, 0f, 0f, 1f, 1);                                     // a loop, while the airship flies
            E("brass.train_far", 3, 0.1f, 0.02f, 0.2f, 90f, 1, null, false, true);
            E("season.sleigh", 3, 0.09f, 0.02f, 0.2f, 60f, 1, null, false, true);
        }

        public static IEnumerable<SndEvent> Events { get { return s_Events.Values; } }

        public static SndEvent Find(string id)
        {
            SndEvent e;
            return id != null && s_Events.TryGetValue(id, out e) ? e : null;
        }

        /// <summary>"door_2" is slot 2 of "door". False for a name with no _1 to _4 ending.</summary>
        public static bool ParseSlotName(string name, out string id, out int slot)
        {
            id = ""; slot = 0;
            if (string.IsNullOrEmpty(name)) return false;
            int at = name.LastIndexOf('_');
            if (at <= 0 || at != name.Length - 2) return false;
            slot = name[at + 1] - '0';
            if (slot < 1 || slot > MaxSlots) return false;
            id = name.Substring(0, at);
            return true;
        }

        /// <summary>A recording for a slot (by clip name). Music names ("music.hub_1") are kept too.</summary>
        public static void AddRecording(AudioClip clip)
        {
            string id; int slot;
            if (clip == null || !ParseSlotName(clip.name, out id, out slot)) return;
            SortedList<int, AudioClip> list;
            if (!s_Rec.TryGetValue(id, out list)) s_Rec[id] = list = new SortedList<int, AudioClip>();
            list[slot] = clip;
        }

        /// <summary>Empties every slot, and it stays empty: the editor does not read the slot files again (tests).</summary>
        public static void ClearRecordings() { s_Rec.Clear(); s_Scanned = true; }

        static SortedList<int, AudioClip> Rec(string id)
        {
            Scan();
            SortedList<int, AudioClip> list;
            return Recordings && s_Rec.TryGetValue(id, out list) && list.Count > 0 ? list : null;
        }

        /// <summary>One of the event's recordings, never the same twice running; null when the slot is empty.</summary>
        public static AudioClip Pick(string id)
        {
            var list = Rec(id);
            if (list == null) return null;
            int last; if (!s_LastPick.TryGetValue(id, out last)) last = -1;
            int k = s_Rng.Next(list.Count);
            if (k == last) k = (k + 1) % list.Count;
            s_LastPick[id] = k;
            return list.Values[k];
        }

        public static bool HasRecording(string id) { return Rec(id) != null; }

        /// <summary>The editor finds the slot files itself (the web build gets them from SndBank in the audio bank scene).</summary>
        static void Scan()
        {
            if (s_Scanned) return;
            s_Scanned = true;
#if UNITY_EDITOR
            const string dir = "Assets/World/Audio/Slots";
            if (!UnityEditor.AssetDatabase.IsValidFolder(dir)) return;
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
                AddRecording(UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)));
#endif
        }

        /// <summary>1 near, 0 at range and beyond.</summary>
        public static float Falloff(float distance, float range)
        {
            if (distance < 0f) return 1f;
            if (range <= 0f || distance >= range) return 0f;
            float u = 1f - distance / range;
            return u * u;
        }

        /// <summary>For a place where the game already has a sound: true only when a recording exists (it then plays, or is held back by its gap), so the old sound is skipped.</summary>
        public static bool Override(string id, float volume = 1f)
        {
            SndEvent e = Find(id);
            if (!On || e == null || !e.On || !HasRecording(id)) return false;
            Start(e, -1f, 0f, volume);
            return true;
        }

        /// <summary>A named sound. True when the map has something for it (even if the sound is off or too soon), false when the slot is empty or switched off.</summary>
        public static bool Play(string id, float distance = -1f, float range = 0f, float volume = 1f)
        {
            SndEvent e = Find(id);
            if (!On || e == null || !e.On) return false;
            if (!HasRecording(id) && !(CodeSounds && e.Code != null && e.CodeOn)) return false;
            Start(e, distance, range, volume);
            return true;
        }

        /// <summary>A footstep from a recording, at the level the walking code chose; false = use the code-made step.</summary>
        public static bool Step(string ground, float volume)
        {
            string id = OnSnow && HasRecording("step.snow") ? "step.snow" : StepId(ground);
            SndEvent e = Find(id);
            if (!On || e == null || !e.On || !HasRecording(id)) return false;
            // PREP27: the walking code's level already holds the effects slider; Start applies it again, so divide it out here
            float slider = Slider(e);
            if (slider > 0f) Start(e, -1f, 0f, Mathf.Min(1f, volume / (e.Peak * slider)));
            return true;
        }

        static readonly Dictionary<string, string> s_StepIds = new Dictionary<string, string>();
        /// <summary>"Stone" to "step.stone", made once a ground (no new string at every footstep).</summary>
        public static string StepId(string ground)
        {
            string key = ground ?? "", id;
            if (!s_StepIds.TryGetValue(key, out id)) s_StepIds[key] = id = "step." + key.ToLowerInvariant();
            return id;
        }

        /// <summary>Forgets the delayed sounds that have not played yet (a place was left).</summary>
        public static void DropQueued() { if (s_Player != null) s_Player.DropQueued(); }

        public static void Answer(bool right)
        {
            if (right) Play("answer.right");
            else if (!Play("answer.wrong") && On) Sfx.Play(SfxId.Thud);
        }

        /// <summary>Petting a dog: the collar, then panting and (half the time) one small bark, from recordings only; a bark is never made by code.</summary>
        public static void PetDog()
        {
            Play("dog.collar");
            After("dog.pant", 0.5f);
            if (s_Rng.Next(2) == 0) After("dog.bark", 0.15f);
        }

        public static void After(string id, float seconds)
        {
            SndPlayer p = Player;
            if (p != null) p.Queue(id, seconds);
        }

        public static void Loop(string id, bool play)
        {
            SndPlayer p = Player;
            SndEvent e = Find(id);
            if (p == null || e == null) return;
            AudioClip c = play && On && e.On && Sfx.Unlocked && Sfx.Enabled ? Pick(id) : null;
            p.SetLoop(c, c != null ? e.Peak * Slider(e) : 0f);
        }

        static float Slider(SndEvent e) { return e.Ambience ? Sfx.AmbienceVolume : Sfx.EffectsVolume; }

        static SndPlayer Player
        {
            get
            {
                if (s_Player != null) return s_Player;
                if (!Application.isPlaying) return null;
                var go = new GameObject("[Snd]");
                UnityEngine.Object.DontDestroyOnLoad(go);
                return s_Player = go.AddComponent<SndPlayer>();
            }
        }

        static AudioClip CodeClip(SndEvent e)
        {
            AudioClip c;
            if (s_Code.TryGetValue(e.Id, out c) && c != null) return c;
            try
            {
                float[] d = e.Code();
                c = AudioClip.Create("snd_" + e.Id, d.Length, 1, SndSynth.Rate, false);
                c.SetData(d, 0);
            }
            catch (Exception x) { Debug.LogWarning("[sound] could not make " + e.Id + ": " + x.Message); c = null; }
            s_Code[e.Id] = c;
            return c;
        }

        static void Start(SndEvent e, float distance, float range, float volume)
        {
            if (!Sfx.Unlocked || !Sfx.Enabled) return;
            float v = e.Peak * Slider(e) * Mathf.Clamp01(volume) * (1f - (float)s_Rng.NextDouble() * e.VolVar) * Falloff(distance, range);
            if (v <= 0f) return;
            SndPlayer p = Player;
            if (p == null) return;
            AudioClip c = Pick(e.Id) ?? (CodeSounds && e.Code != null && e.CodeOn ? CodeClip(e) : null);
            if (c == null) return;
            float pitch = 1f + ((float)s_Rng.NextDouble() * 2f - 1f) * e.PitchVar;
            SndGate g;
            if (!s_Gates.TryGetValue(e.Id, out g)) s_Gates[e.Id] = g = new SndGate();
            if (!p.HasFreeVoice() || !g.TryStart(Time.unscaledTime, e.MinGap, e.MaxVoices, c.length / pitch)) return;
            p.OneShot(c, v, pitch);
            if (!e.Id.StartsWith("step.", StringComparison.Ordinal) || s_StepLogged.Add(e.Id)) Debug.Log("WT_AUDIO snd " + e.Id + " clip=" + c.name);   // a step logs once
        }
    }

    /// <summary>The four voices, the one loop and the delayed sounds of <see cref="Snd"/>.</summary>
    public sealed class SndPlayer : MonoBehaviour
    {
        readonly AudioSource[] _voices = new AudioSource[Snd.VoiceCount];
        readonly float[] _busy = new float[Snd.VoiceCount];
        AudioSource _loop;
        readonly List<KeyValuePair<float, string>> _queue = new List<KeyValuePair<float, string>>();

        void Awake()
        {
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source();
            _loop = Source();
            _loop.loop = true;
        }

        AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        int Free()
        {
            for (int i = 0; i < _busy.Length; i++) if (Time.unscaledTime >= _busy[i]) return i;
            return -1;
        }

        public bool HasFreeVoice() { return Free() >= 0; }

        public void OneShot(AudioClip c, float volume, float pitch)
        {
            int i = Free();
            if (i < 0) return;
            _busy[i] = Time.unscaledTime + c.length / pitch;
            AudioSource s = _voices[i];
            s.clip = c; s.volume = volume; s.pitch = pitch;
            s.Play();
        }

        public void SetLoop(AudioClip c, float volume)
        {
            if (c == null) { _loop.Stop(); _loop.clip = null; return; }
            _loop.clip = c; _loop.volume = volume;
            _loop.Play();
        }

        public void Queue(string id, float seconds) { _queue.Add(new KeyValuePair<float, string>(Time.unscaledTime + seconds, id)); }
        public int Queued { get { return _queue.Count; } }
        public void DropQueued() { _queue.Clear(); }

        void Update()
        {
            foreach (AudioSource s in _voices) s.mute = !Sfx.Enabled;
            _loop.mute = !Sfx.Enabled;
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime < _queue[i].Key) continue;
                string id = _queue[i].Value;
                _queue.RemoveAt(i);
                Snd.Play(id);
            }
        }
    }
}
