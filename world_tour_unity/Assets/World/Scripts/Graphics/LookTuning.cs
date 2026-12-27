using System;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// LIGHT36: every value of the look pass that can be tuned by eye, in one place. No Unity types, so the rules are tested without a player.
    /// All of it is for the Standard ("pretty") level only: Fast and Lite keep post-processing off and no rim, as before this package.
    /// Before LIGHT36 the web build drew NO post-processing at all (Renderer3D had no post-process data), so none of the places' own volume
    /// profiles were ever seen; the values here replace them (the rig's volume sits above them and overrides every effect).
    /// </summary>
    public static class LookTuning
    {
        // ---------- off switches (false = exactly as before). ?wt_test&wt_<name>=0 turns one off on a built page ----------
        public static bool All = true;          // wt_look: everything below (post, MSAA 4, rim, SSAO values, depth)
        public static bool Post = true;         // wt_post: camera post-processing in Standard. false = the old picture (no tone curve at all)
        public static bool Grade = true;        // wt_grade: the per-place colour grade and tone curve (needs Post)
        public static bool Bloom = true;        // wt_bloom: soft glow round lamps and windows (needs Post)
        public static bool Vignette = true;     // wt_vig: slightly darker corners (needs Post)
        public static bool Msaa4 = true;        // wt_msaa: MSAA 4 instead of 2 (wt_msaa=0 or 2 gives 2)
        public static bool Hero = true;         // wt_hero: rim and fill on her, Bellatrix and the people near her
        public static bool Ssao = true;         // wt_ssao: the stronger ambient occlusion values below (false = the asset's 0.35 / 0.15)
        public static bool Depth = true;        // wt_depth: the scene softens and dims behind a card (needs Post)

        public static int Msaa { get { return All && Msaa4 ? 4 : 2; } }

        // ---------- the town's day light (Standard) ----------
        public static float SunBoost = 1.25f;        // the sun by day and at sunset. 1 to 1.4
        // BUILD37: the day sun was (1, 0.70, 0.42): paving, wood and whites all came out the same orange. A warm white sun against the cool sky fill, on every level
        public static float SunR = 1f, SunG = 0.89f, SunB = 0.76f;
        public static float DaySunScale = 0.78f;     // the whiter colour carries more light: the same brightness from a weaker sun

        // ---------- ambient occlusion (judge: cafe and home, chair legs and her shoes on the floor; faces up close for grain) ----------
        public static float AoIntensity = 0.6f;      // darkness in creases. 0.4 to 0.9; grain on faces means too high
        public static float AoRadius = 0.24f;        // metres it reaches. 0.15 to 0.35; larger looks like a grey halo
        public static float AoDirect = 0.25f;        // how much it also shows in direct light (contact under feet). 0.1 to 0.4
        public static float AoFalloff = 40f;         // metres after which it fades out. 25 to 60
        public const float AoIntensityOld = 0.35f, AoRadiusOld = 0.15f, AoDirectOld = 0.1f, AoFalloffOld = 40f;

        // ---------- rim and fill (judge: hub at night, the music shop: she and Bellatrix must read at a glance) ----------
        public static float HeroInner = 2.5f;        // metres from her with the full rim and fill
        public static float HeroOuter = 7f;          // metres at which people fall to the share below
        public static float HeroOthers = 0.2f;       // share for people further away. 0 to 0.5
        public static float RimScale = 0.75f;        // all rims together. 0.5 to 1.6. BUILD37: was 1, people looked cut out with a glowing line
        public static float FillScale = 1f;          // all fills together. 0 to 1.6; above that her clothes drift from their swatches
        public static float DogScale = 0.18f;        // Bellatrix's extra edge light. 0 to 2. BUILD37: was 1, she read blue-grey; she is a black dog

        // ---------- depth behind a card (judge: a talk card, the bus card, the ticket) ----------
        public static float DepthFade = 0.18f;       // seconds; with reduced motion it is instant
        public static float SpeechDim = 0.12f;       // stops darker behind a card over a head. 0 to 0.25
        public static float CardDim = 0.35f;         // stops darker behind a centred card. 0.2 to 0.55
        public static float CardGrey = 14f;          // saturation taken away behind a centred card. 0 to 30
        public static float BlurRadius = 1f;         // Gaussian radius, 0.5 to 1.5

        // ---------- bloom ----------
        public static float BloomScatter = 0.6f;     // how wide the glow spreads. 0.4 to 0.75
        public static int BloomSteps = 4;            // blur steps (cost). 3 to 5

        public static void ResetSwitches() { All = Post = Grade = Bloom = Vignette = Msaa4 = Hero = Ssao = Depth = true; }

        /// <summary>"grade" off: Set("grade", false). False for an unknown name.</summary>
        public static bool Set(string name, bool on)
        {
            switch (name)
            {
                case "look": All = on; return true;
                case "post": Post = on; return true;
                case "grade": Grade = on; return true;
                case "bloom": Bloom = on; return true;
                case "vig": Vignette = on; return true;
                case "msaa": Msaa4 = on; return true;
                case "hero": Hero = on; return true;
                case "ssao": Ssao = on; return true;
                case "depth": Depth = on; return true;
                default: return false;
            }
        }

        /// <summary>Test only (wt_test): one value of a place, or one of the shared ones, changed on a running page so one build serves many comparisons.</summary>
        public static bool Tune(Place p, string name, float v)
        {
            switch (name)
            {
                case "Exposure": p.Exposure = v; return true;
                case "Contrast": p.Contrast = v; return true;
                case "Saturation": p.Saturation = v; return true;
                case "Temperature": p.Temperature = v; return true;
                case "ShR": p.ShR = v; return true;
                case "ShG": p.ShG = v; return true;
                case "ShB": p.ShB = v; return true;
                case "ShLift": p.ShLift = v; return true;
                case "MidR": p.MidR = v; return true;
                case "MidG": p.MidG = v; return true;
                case "MidB": p.MidB = v; return true;
                case "HiR": p.HiR = v; return true;
                case "HiG": p.HiG = v; return true;
                case "HiB": p.HiB = v; return true;
                case "Vig": p.Vignette = v; return true;
                case "BloomI": p.Bloom = v; return true;
                case "BloomT": p.BloomThreshold = v; return true;
                case "RimR": p.RimR = v; return true;
                case "RimG": p.RimG = v; return true;
                case "RimB": p.RimB = v; return true;
                case "Fill": p.Fill = v; return true;
                case "Dog": p.Dog = v; return true;
                case "SunBoost": SunBoost = v; return true;
                case "SunR": SunR = v; return true;
                case "SunG": SunG = v; return true;
                case "SunB": SunB = v; return true;
                case "DaySunScale": DaySunScale = v; return true;
                case "AoIntensity": AoIntensity = v; return true;
                case "AoRadius": AoRadius = v; return true;
                case "AoDirect": AoDirect = v; return true;
                case "RimScale": RimScale = v; return true;
                case "FillScale": FillScale = v; return true;
                case "DogScale": DogScale = v; return true;
                case "HeroOthers": HeroOthers = v; return true;
                case "CardDim": CardDim = v; return true;
                case "CardGrey": CardGrey = v; return true;
                case "SpeechDim": SpeechDim = v; return true;
                case "BlurRadius": BlurRadius = v; return true;
                default: return false;
            }
        }

        /// <summary>Reads the test switches from a page address; only with wt_test. Returns how many were set.</summary>
        public static int ReadUrl(string url)
        {
            if (string.IsNullOrEmpty(url) || url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) < 0) return 0;
            int q = url.IndexOf('?'), n = 0;
            if (q < 0) return 0;
            foreach (string part in url.Substring(q + 1).Split('&', '#'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0 || !part.StartsWith("wt_", StringComparison.OrdinalIgnoreCase)) continue;
                string v = part.Substring(eq + 1);
                if (Set(part.Substring(3, eq - 3).ToLowerInvariant(), !(v == "0" || (v == "2" && part.StartsWith("wt_msaa", StringComparison.OrdinalIgnoreCase))))) n++;
            }
            return n;
        }

        // ---------- the places ----------

        /// <summary>
        /// One place's colour idea. Exposure in stops (the tone curve takes about 0.3 to stay as bright as before). Contrast and saturation in URP's -100..100.
        /// Temperature: + warmer. Sh/Mid/Hi: colour of the shadows, middle and highlights (1,1,1 = none); ShLift raises the shadows (never below 0: blacks keep shape).
        /// Rim: colour added at her edges. Fill: share of her own colour added on the unlit side. Dog: how much brighter Bellatrix's edge is (0 = as before).
        /// </summary>
        public sealed class Place
        {
            public string Name;
            public float Exposure, Contrast, Saturation, Temperature, Tint;
            public float ShR = 1f, ShG = 1f, ShB = 1f, ShLift = 0.0015f;
            public float MidR = 1f, MidG = 1f, MidB = 1f;
            public float HiR = 1f, HiG = 1f, HiB = 1f;
            // ShLift never under 0.0015: it gives back what the contrast takes from the darkest tones (her dog is black)
            public float Vignette = 0.16f, Bloom = 0.25f, BloomThreshold = 1.15f;
            public float RimR = 0.24f, RimG = 0.22f, RimB = 0.19f, Fill = 0.08f, Dog = 0.5f;
        }

        // judge each on the BUILD34 picture of the same name; ranges: Exposure +-0.25, Contrast 0..12, Saturation 0..16, rim colour x 0.6..1.5
        public static readonly Place Default = new Place { Name = "default", Exposure = 0.35f, Contrast = 14.0f, Saturation = 18.0f, ShR = 0.93f, ShG = 1.0f, ShB = 1.12f, HiR = 1.05f, HiG = 1.0f, HiB = 0.93f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>hub_0: clear warm daylight, faintly blue shade.</summary>
        public static readonly Place HubDay = new Place { Name = "hub_day", Exposure = 0.35f, Contrast = 18.0f, Saturation = 12.0f, Temperature = -3f, ShR = 0.93f, ShB = 1.16f, ShLift = 0.002f, HiR = 1.02f, HiB = 0.99f, ShG = 1.0f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>sunset: gold light, violet shade.</summary>
        public static readonly Place HubSunset = new Place { Name = "hub_sunset", Exposure = 0.35f, Contrast = 16.0f, Saturation = 19.0f, Temperature = 8f, ShR = 0.93f, ShG = 1.0f, ShB = 1.16f, ShLift = 0.002f, HiR = 1.07f, HiG = 1.0f, HiB = 0.9f, Vignette = 0.24f, Bloom = 0.45f, RimR = 0.34f, RimG = 0.24f, RimB = 0.16f, Fill = 0.12f, Dog = 0.7f, BloomThreshold = 1.05f };
        /// <summary>hub_0 by night: blue night, warm lamps and windows; she is the brightest-edged thing in the street.</summary>
        public static readonly Place HubNight = new Place { Name = "hub_night", Exposure = 0.75f, Contrast = 14.0f, Saturation = 20.0f, Temperature = -4f, ShR = 0.95f, ShG = 1.0f, ShB = 1.1f, ShLift = 0.004f, HiR = 1.08f, HiB = 0.92f, Vignette = 0.24f, Bloom = 0.6f, BloomThreshold = 0.95f, RimR = 0.22f, RimG = 0.30f, RimB = 0.46f, Fill = 0.30f, Dog = 0.2f, HiG = 1.0f };
        /// <summary>tour_coffee: fresh warm morning; skin and pale wood roll off instead of burning.</summary>
        public static readonly Place Coffee = new Place { Name = "coffee", Exposure = 0.12f, Contrast = 18.0f, Saturation = 16.0f, Temperature = 2f, ShR = 0.93f, ShB = 1.12f, HiB = 0.96f, HiG = 1.0f, RimR = 0.26f, RimG = 0.22f, RimB = 0.16f, ShG = 1.0f, HiR = 1.02f, Vignette = 0.24f, Bloom = 0.25f, BloomThreshold = 1.15f, ShLift = 0.0022f };
        /// <summary>tour_festival: the brightest, most colourful place; highlights held back.</summary>
        public static readonly Place Festival = new Place { Name = "festival", Exposure = 0.3f, Contrast = 11.0f, Saturation = 14.0f, Temperature = 3f, ShR = 0.93f, ShB = 1.12f, ShLift = 0.002f, HiR = 1.02f, HiB = 0.96f, ShG = 1.0f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.25f, BloomThreshold = 1.15f };
        /// <summary>cafe_0: cream lamp light against teal shade (the green panelling).</summary>
        public static readonly Place Cafe = new Place { Name = "cafe", Exposure = 0.8f, Contrast = 12.0f, Saturation = 18.0f, ShR = 0.93f, ShG = 1.02f, ShB = 1.1f, ShLift = 0.007f, MidR = 1.02f, MidG = 1.01f, HiR = 1.05f, HiB = 0.93f, RimR = 0.40f, RimG = 0.30f, RimB = 0.20f, Fill = 0.18f, Dog = 1.0f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>shop_music_0: dark brick room: lifted, violet-blue shade against warm lamps.</summary>
        public static readonly Place Music = new Place { Name = "music", Exposure = 1.0f, Saturation = 16.0f, ShG = 1.02f, ShB = 1.16f, ShLift = 0.008f, MidR = 1.02f, MidG = 1.02f, MidB = 1.05f, HiR = 1.05f, HiB = 0.93f, RimR = 0.30f, RimG = 0.34f, RimB = 0.55f, Fill = 0.20f, Dog = 1.2f, ShR = 0.96f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f, Contrast = 8.0f };
        /// <summary>shop_pets_0: fresh mint shade.</summary>
        public static readonly Place Pets = new Place { Name = "pets", Exposure = 0.75f, Contrast = 12.0f, Saturation = 18.0f, Temperature = -2f, ShG = 1.0f, ShB = 1.12f, ShLift = 0.007f, Fill = 0.16f, RimR = 0.30f, RimG = 0.32f, RimB = 0.30f, Dog = 1.0f, ShR = 0.93f, HiR = 1.05f, HiG = 1.0f, HiB = 0.93f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>shop_furniture_0: homely warm.</summary>
        public static readonly Place Furniture = new Place { Name = "furniture", Exposure = 0.88f, Contrast = 10.0f, Saturation = 12.0f, Temperature = 3f, ShR = 0.93f, ShB = 1.12f, ShLift = 0.008f, HiR = 1.05f, HiB = 0.93f, Fill = 0.16f, RimR = 0.34f, RimG = 0.27f, RimB = 0.20f, Dog = 0.9f, ShG = 1.0f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>shop_boutique_0: neutral on purpose, so clothes look like their swatches.</summary>
        public static readonly Place Boutique = new Place { Name = "boutique", Exposure = 0.65f, Contrast = 10.0f, Saturation = 8.0f, ShLift = 0.007f, Vignette = 0.18f, Bloom = 0.2f, Fill = 0.12f, RimR = 0.24f, RimG = 0.24f, RimB = 0.26f, Dog = 0.8f };
        /// <summary>dog_0: clear cool daylight against the warm wood.</summary>
        public static readonly Place DogClub = new Place { Name = "dogclub", Exposure = 0.82f, Contrast = 12.0f, Saturation = 12.0f, Temperature = -4f, ShG = 1.0f, ShB = 1.12f, ShLift = 0.008f, HiB = 0.97f, Fill = 0.16f, RimR = 0.30f, RimG = 0.30f, RimB = 0.34f, Dog = 1.0f, ShR = 0.93f, HiR = 1.05f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>home_0: cosy, soft.</summary>
        public static readonly Place Home = new Place { Name = "home", Exposure = 0.5f, Contrast = 14.0f, Saturation = 20.0f, Temperature = 3f, ShR = 0.93f, ShB = 1.12f, ShLift = 0.005f, Fill = 0.16f, RimR = 0.34f, RimG = 0.27f, RimB = 0.20f, Dog = 0.9f, ShG = 1.0f, HiR = 1.05f, HiG = 1.0f, HiB = 0.93f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        public static readonly Place Bakery = new Place { Name = "bakery", Exposure = 0.45f, Contrast = 14.0f, Saturation = 18.0f, Temperature = 3f, ShB = 1.08f, ShLift = 0.004f, HiR = 1.05f, HiB = 0.93f, Fill = 0.14f, ShR = 0.93f, ShG = 1.0f, HiG = 1.0f, Vignette = 0.24f, Bloom = 0.45f, BloomThreshold = 1.05f };
        /// <summary>brass_0: warm brass and lamps against teal shade.</summary>
        public static readonly Place Brass = new Place { Name = "brass", Exposure = 0.75f, Contrast = 14.0f, Saturation = 18.0f, Temperature = 2f, ShR = 0.92f, ShG = 1.04f, ShB = 1.14f, ShLift = 0.006f, HiR = 1.05f, HiB = 0.93f, Bloom = 0.45f, RimR = 0.28f, RimG = 0.34f, RimB = 0.40f, Fill = 0.16f, Dog = 1.0f, HiG = 1.0f, Vignette = 0.24f, BloomThreshold = 1.05f };
        /// <summary>the show places (club, theater, arena, rec, records): deep violet shade, coloured rim.</summary>
        public static readonly Place Show = new Place { Name = "show", Exposure = 0.35f, Contrast = 14.0f, Saturation = 16.0f, Temperature = -2f, ShB = 1.14f, ShLift = 0.004f, Bloom = 0.45f, BloomThreshold = 1.05f, RimR = 0.40f, RimG = 0.32f, RimB = 0.60f, Fill = 0.18f, Dog = 1.2f, ShR = 0.93f, ShG = 1.0f, HiR = 1.02f, HiG = 1.0f, HiB = 0.96f, Vignette = 0.24f };

        /// <summary>
        /// The place a scene name asks for and how strongly it wins when several scenes are loaded (rooms over places over the town); null for a scene that says nothing
        /// (the audio bank, the Christmas overlay). <paramref name="dayPart"/> (0 morning, 1 afternoon, 2 sunset, 3 night) only matters for the town.
        /// </summary>
        public static Place ForScene(string scene, int dayPart, out int rank)
        {
            rank = 0;
            if (string.IsNullOrEmpty(scene)) return null;
            if (scene == "Rest20") { rank = 3; return Cafe; }
            if (scene == "Dog16") { rank = 3; return DogClub; }
            if (scene == "Bake22") { rank = 3; return Bakery; }
            if (scene == "Steam15") { rank = 3; return Brass; }
            if (scene == "Hub12" || scene == "Hub") { rank = 1; return dayPart == 3 ? HubNight : (dayPart == 2 ? HubSunset : HubDay); }
            rank = 2;
            if (scene.StartsWith("Interior", StringComparison.Ordinal))
            {
                if (scene.EndsWith("Music", StringComparison.Ordinal)) return Music;
                if (scene.EndsWith("Pets", StringComparison.Ordinal)) return Pets;
                if (scene.EndsWith("Furniture", StringComparison.Ordinal)) return Furniture;
                return Boutique;
            }
            if (scene == "Home12" || scene == "Home") return Home;
            if (scene.StartsWith("Place_", StringComparison.Ordinal) || scene.StartsWith("Street125_", StringComparison.Ordinal))
            {
                string s = scene.ToLowerInvariant();
                if (s.Contains("coffee")) return Coffee;
                if (s.Contains("festival")) return Festival;
                if (s.Contains("rooftop")) return Show;   // BUILD36: the town's sunset grade made the rooftop all orange
                return Show;
            }
            rank = 0;
            return null;
        }

        /// <summary>The town's part of the day as Hub12Clock switches it: the next one from half way through the blend.</summary>
        public static int DayPart(float parts, float hold)
        {
            int p = (int)Math.Floor(parts);
            if (parts - p > hold + (1f - hold) * 0.5f) p++;
            return ((p % 4) + 4) % 4;
        }
    }
}
