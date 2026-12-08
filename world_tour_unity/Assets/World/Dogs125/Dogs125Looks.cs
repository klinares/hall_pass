using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): one dog look, as numbers. Every length is a fraction of the withers height <see cref="H"/> (metres), so a look reads at any size. Dogs125Mesh turns a look into a
    /// skinned mesh with Bellatrix's own pipeline (Build12 + Kit12 rings, one draw call, the Char12 material); only proportions, ears, tail, coat and colours change. None is a bicolor
    /// shepherd: Bellatrix stays the only one.
    /// </summary>
    public sealed class DogLook
    {
        public string Id = "";
        /// <summary>Height at the withers in metres.</summary>
        public float H = 0.5f;
        // fractions of H
        public float Len = 1.0f, BodyW = 0.16f, BodyD = 0.26f, LegR = 0.045f, NeckL = 0.18f, HeadR = 0.16f, MuzL = 0.17f, MuzR = 0.075f, EarL = 0.2f, EarW = 0.1f, TailL = 0.6f, LegStance = 0.7f;
        public enum EarKind { Prick, Flop, Rose, Fluffy, BigPrick, Button }
        public enum TailKind { Plume, Curl, Saber, Pom, Stub, Whip, Upright, Bushy }
        public EarKind Ear = EarKind.Flop;
        public TailKind Tail = TailKind.Plume;
        public Color C1 = Color.gray, C2 = Color.white, C3 = Color.black, EarC = Color.gray, Eye = new Color(0.2f, 0.1f, 0.05f);
        public enum Coat { Plain, Golden, Spots, Husky, Patches, Corgi, Terrier, Pup }
        public Coat Pattern = Coat.Plain;
        /// <summary>Ripple of the coat's outline (a smooth coat 0.004, wavy 0.03, curly 0.09).</summary>
        public float Fluff = 0.012f;
        /// <summary>Wavelength of the ripple round the body (more = finer).</summary>
        public float FluffFreq = 11f;
        public bool Tongue = true, Poms, Beard, Brows, Ruff, PupHead;
    }

    /// <summary>The ten looks: eight adults (golden retriever, small terrier, dachshund, corgi, poodle, husky, dalmatian-spotted, scruffy mixed breed) and two puppies.</summary>
    public static class Dogs125Looks
    {
        static Color Rgb(float r, float g, float b) { return new Color(r, g, b); }
        static List<DogLook> s_All;
        public static readonly string[] Ids = { "golden", "terrier", "dachshund", "corgi", "poodle", "husky", "dalmatian", "mutt", "puppy_a", "puppy_b" };

        public static IList<DogLook> All
        {
            get
            {
                if (s_All != null) return s_All;
                s_All = new List<DogLook>
                {
                    new DogLook { Id = "golden", H = 0.58f, Len = 1.02f, BodyW = 0.16f, BodyD = 0.27f, LegR = 0.05f, NeckL = 0.2f, HeadR = 0.165f, MuzL = 0.17f, MuzR = 0.075f, EarL = 0.2f, EarW = 0.1f, TailL = 0.62f,
                        Ear = DogLook.EarKind.Flop, Tail = DogLook.TailKind.Plume, C1 = Rgb(0.84f, 0.58f, 0.24f), C2 = Rgb(0.95f, 0.78f, 0.48f), EarC = Rgb(0.72f, 0.46f, 0.18f), Pattern = DogLook.Coat.Golden, Fluff = 0.03f, FluffFreq = 9f, Ruff = true },
                    new DogLook { Id = "terrier", H = 0.36f, Len = 0.95f, BodyW = 0.15f, BodyD = 0.27f, LegR = 0.05f, NeckL = 0.17f, HeadR = 0.18f, MuzL = 0.19f, MuzR = 0.075f, EarL = 0.16f, EarW = 0.11f, TailL = 0.3f,
                        Ear = DogLook.EarKind.Rose, Tail = DogLook.TailKind.Upright, C1 = Rgb(0.96f, 0.94f, 0.88f), C2 = Rgb(1f, 0.99f, 0.95f), C3 = Rgb(0.55f, 0.32f, 0.16f), EarC = Rgb(0.55f, 0.32f, 0.16f), Pattern = DogLook.Coat.Terrier, Fluff = 0.04f, FluffFreq = 14f, Beard = true, Brows = true },
                    new DogLook { Id = "dachshund", H = 0.27f, Len = 2.0f, BodyW = 0.15f, BodyD = 0.29f, LegR = 0.055f, NeckL = 0.22f, HeadR = 0.17f, MuzL = 0.25f, MuzR = 0.07f, EarL = 0.3f, EarW = 0.12f, TailL = 0.55f, LegStance = 0.8f,
                        Ear = DogLook.EarKind.Flop, Tail = DogLook.TailKind.Whip, C1 = Rgb(0.62f, 0.32f, 0.15f), C2 = Rgb(0.78f, 0.5f, 0.28f), EarC = Rgb(0.4f, 0.18f, 0.09f), Pattern = DogLook.Coat.Plain, Fluff = 0.004f, FluffFreq = 11f },
                    new DogLook { Id = "corgi", H = 0.31f, Len = 1.4f, BodyW = 0.17f, BodyD = 0.33f, LegR = 0.06f, NeckL = 0.16f, HeadR = 0.2f, MuzL = 0.2f, MuzR = 0.08f, EarL = 0.28f, EarW = 0.15f, TailL = 0.1f, LegStance = 0.75f,
                        Ear = DogLook.EarKind.BigPrick, Tail = DogLook.TailKind.Stub, C1 = Rgb(0.88f, 0.52f, 0.2f), C2 = Rgb(0.99f, 0.97f, 0.93f), EarC = Rgb(0.84f, 0.48f, 0.18f), Pattern = DogLook.Coat.Corgi, Fluff = 0.016f, FluffFreq = 12f, Ruff = true },
                    new DogLook { Id = "poodle", H = 0.42f, Len = 0.9f, BodyW = 0.14f, BodyD = 0.24f, LegR = 0.035f, NeckL = 0.3f, HeadR = 0.15f, MuzL = 0.22f, MuzR = 0.06f, EarL = 0.3f, EarW = 0.13f, TailL = 0.3f, LegStance = 0.62f,
                        Ear = DogLook.EarKind.Fluffy, Tail = DogLook.TailKind.Pom, C1 = Rgb(0.95f, 0.78f, 0.58f), C2 = Rgb(0.98f, 0.86f, 0.7f), EarC = Rgb(0.95f, 0.78f, 0.58f), Pattern = DogLook.Coat.Plain, Fluff = 0.09f, FluffFreq = 7f, Poms = true },
                    new DogLook { Id = "husky", H = 0.56f, Len = 1.0f, BodyW = 0.17f, BodyD = 0.27f, LegR = 0.05f, NeckL = 0.18f, HeadR = 0.165f, MuzL = 0.15f, MuzR = 0.072f, EarL = 0.2f, EarW = 0.1f, TailL = 0.6f,
                        Ear = DogLook.EarKind.Prick, Tail = DogLook.TailKind.Curl, C1 = Rgb(0.5f, 0.52f, 0.57f), C2 = Rgb(0.97f, 0.97f, 0.98f), C3 = Rgb(0.28f, 0.29f, 0.33f), EarC = Rgb(0.4f, 0.41f, 0.46f), Eye = Rgb(0.45f, 0.72f, 0.95f), Pattern = DogLook.Coat.Husky, Fluff = 0.035f, FluffFreq = 10f, Ruff = true },
                    new DogLook { Id = "dalmatian", H = 0.6f, Len = 1.03f, BodyW = 0.15f, BodyD = 0.27f, LegR = 0.045f, NeckL = 0.22f, HeadR = 0.15f, MuzL = 0.19f, MuzR = 0.07f, EarL = 0.2f, EarW = 0.085f, TailL = 0.7f,
                        Ear = DogLook.EarKind.Flop, Tail = DogLook.TailKind.Saber, C1 = Rgb(0.97f, 0.96f, 0.93f), C2 = Rgb(0.99f, 0.98f, 0.96f), C3 = Rgb(0.16f, 0.13f, 0.12f), EarC = Rgb(0.2f, 0.17f, 0.15f), Pattern = DogLook.Coat.Spots, Fluff = 0.004f, FluffFreq = 11f },
                    new DogLook { Id = "mutt", H = 0.46f, Len = 1.08f, BodyW = 0.16f, BodyD = 0.27f, LegR = 0.05f, NeckL = 0.18f, HeadR = 0.17f, MuzL = 0.17f, MuzR = 0.075f, EarL = 0.2f, EarW = 0.1f, TailL = 0.5f,
                        Ear = DogLook.EarKind.Rose, Tail = DogLook.TailKind.Bushy, C1 = Rgb(0.74f, 0.56f, 0.38f), C2 = Rgb(0.96f, 0.93f, 0.86f), C3 = Rgb(0.42f, 0.29f, 0.2f), EarC = Rgb(0.42f, 0.29f, 0.2f), Pattern = DogLook.Coat.Patches, Fluff = 0.07f, FluffFreq = 8f, Beard = true, Brows = true },
                    new DogLook { Id = "puppy_a", H = 0.3f, Len = 0.95f, BodyW = 0.19f, BodyD = 0.32f, LegR = 0.07f, NeckL = 0.1f, HeadR = 0.24f, MuzL = 0.12f, MuzR = 0.09f, EarL = 0.2f, EarW = 0.13f, TailL = 0.35f, LegStance = 0.72f,
                        Ear = DogLook.EarKind.Button, Tail = DogLook.TailKind.Plume, C1 = Rgb(0.93f, 0.76f, 0.46f), C2 = Rgb(0.99f, 0.9f, 0.7f), EarC = Rgb(0.82f, 0.6f, 0.3f), Pattern = DogLook.Coat.Golden, Fluff = 0.03f, FluffFreq = 9f, PupHead = true },
                    new DogLook { Id = "puppy_b", H = 0.28f, Len = 0.95f, BodyW = 0.19f, BodyD = 0.32f, LegR = 0.07f, NeckL = 0.1f, HeadR = 0.24f, MuzL = 0.12f, MuzR = 0.09f, EarL = 0.17f, EarW = 0.12f, TailL = 0.35f, LegStance = 0.72f,
                        Ear = DogLook.EarKind.Rose, Tail = DogLook.TailKind.Bushy, C1 = Rgb(0.8f, 0.64f, 0.5f), C2 = Rgb(0.98f, 0.95f, 0.9f), C3 = Rgb(0.4f, 0.3f, 0.25f), EarC = Rgb(0.45f, 0.33f, 0.27f), Pattern = DogLook.Coat.Pup, Fluff = 0.035f, FluffFreq = 9f, PupHead = true },
                };
                return s_All;
            }
        }

        public static DogLook Get(string id) { foreach (DogLook l in All) if (l.Id == id) return l; return null; }
    }
}
