using System.Collections.Generic;

namespace WorldTour.World.Stickers125
{
    /// <summary>The nine themes (hub plus eight venues), their ten designs each, the areas (with their scene, name and gift) and the display names. The one table the Python art script, the data maker and the tests share.</summary>
    public static class Stickers125Designs
    {
        public sealed class Area
        {
            public string Id, Scene, Name, Theme, Gift, GiftName;
            public bool Street;
        }

        /// <summary>Theme -> the ten design names, in order (stk125_&lt;theme&gt;_&lt;name&gt;). Must match DESIGNS in Tools~/stickers125.py.</summary>
        public static readonly string[][] Themes =
        {
            new[] { "town", "house", "tree", "lamp", "bench", "bike", "mailbox", "bus", "kite", "fountain", "bone" },
            new[] { "coffee", "cup", "heartmug", "croissant", "bean", "teapot", "cupcake", "cookie", "donut", "milk", "kettle" },
            new[] { "records", "vinyl", "sleeve", "turntable", "cassette", "headphones", "notes", "radio", "mic", "horn", "goldrecord" },
            new[] { "rec", "soccer", "basketball", "baseball", "racket", "trophy", "whistle", "sneaker", "medal", "football", "skate" },
            new[] { "rooftop", "sun", "cloud", "rainbow", "moon", "starsky", "hotair", "plane", "bird", "rocket", "comet" },
            new[] { "club", "nstar", "nheart", "bolt", "nnote", "disco", "narrow", "smiley", "crown", "palm", "ring" },
            new[] { "theater", "comedy", "tragedy", "curtain", "spot", "ticket", "tophat", "stagestar", "clapper", "wand", "rose" },
            new[] { "arena", "beam", "flood", "flare", "screen", "foam", "megaphone", "banner", "flash", "confetti", "score" },
            new[] { "festival", "bunting", "flag", "ferris", "balloons", "popcorn", "lantern", "tent", "pinwheel", "stub", "candy" },
        };

        /// <summary>Display names for the book (same order as <see cref="Themes"/>).</summary>
        public static readonly string[][] Names =
        {
            new[] { "little house", "apple tree", "street lamp", "park bench", "bicycle", "mailbox", "town bus", "kite", "fountain", "dog bone" },
            new[] { "coffee cup", "heart mug", "croissant", "coffee bean", "teapot", "cupcake", "cookie", "donut", "milk jug", "red kettle" },
            new[] { "vinyl record", "record sleeve", "turntable", "cassette", "headphones", "music notes", "little radio", "microphone", "horn player", "gold record" },
            new[] { "soccer ball", "basketball", "baseball", "tennis racket", "gold trophy", "whistle", "sneaker", "medal", "football", "skateboard" },
            new[] { "happy sun", "fluffy cloud", "rainbow", "crescent moon", "smiling star", "hot air balloon", "paper plane", "blue bird", "rocket", "comet" },
            new[] { "neon star", "neon heart", "lightning bolt", "neon note", "disco ball", "neon arrow", "smiley", "crown", "palm tree", "neon ring" },
            new[] { "comedy mask", "drama mask", "red curtain", "spotlight", "ticket", "top hat", "stage star", "clapperboard", "magic wand", "rose" },
            new[] { "light beam", "flood light", "starburst", "big screen", "foam finger", "megaphone", "team banner", "camera flash", "confetti pop", "scoreboard" },
            new[] { "bunting", "flag", "ferris wheel", "balloons", "popcorn", "paper lantern", "big top tent", "pinwheel", "ticket stub", "cotton candy" },
        };

        /// <summary>The ten design ids of a theme, in order ("_b" = the streets' second colourway).</summary>
        public static List<string> Ids(string theme, bool variantB)
        {
            var l = new List<string>();
            foreach (string[] t in Themes)
                if (t[0] == theme) for (int i = 1; i < t.Length; i++) l.Add("stk125_" + theme + "_" + t[i] + (variantB ? "_b" : ""));
            return l;
        }

        public static string NameOf(string theme, int index)
        {
            for (int k = 0; k < Themes.Length; k++) if (Themes[k][0] == theme) return Names[k][index];
            return "sticker";
        }

        /// <summary>The areas in book order: the hub, the eight venues, then (when the street scenes exist) the eight streets.</summary>
        public static readonly Area[] Areas =
        {
            new Area { Id = "hub", Scene = "Hub12", Name = "the town", Theme = "town", Gift = "furn:rug_star", GiftName = "star rug" },
            new Area { Id = "coffee", Scene = "Place_Coffee12", Name = "the coffee shop", Theme = "coffee", Gift = "furn:menu", GiftName = "chalk board" },
            new Area { Id = "records", Scene = "Place_Records12", Name = "the record store", Theme = "records", Gift = "furn:speaker", GiftName = "speaker" },
            new Area { Id = "rec", Scene = "Place_Rec12", Name = "the rec center", Theme = "rec", Gift = "furn:trophy", GiftName = "trophy" },
            new Area { Id = "rooftop", Scene = "Place_Rooftop12", Name = "the rooftop", Theme = "rooftop", Gift = "furn:lamp_star", GiftName = "star lamp" },
            new Area { Id = "club", Scene = "Place_Club12", Name = "the club", Theme = "club", Gift = "furn:neon_star", GiftName = "neon star" },
            new Area { Id = "theater", Scene = "Place_Theater12", Name = "the theater", Theme = "theater", Gift = "furn:mirror_ball", GiftName = "mirror ball" },
            new Area { Id = "festival", Scene = "Place_Festival12", Name = "the festival", Theme = "festival", Gift = "furn:light_tree", GiftName = "light tree" },
            new Area { Id = "arena", Scene = "Place_Arena12", Name = "the arena", Theme = "arena", Gift = "furn:spot_light", GiftName = "spot light" },
            new Area { Id = "st_coffee", Scene = "Street125_coffee", Name = "the coffee street", Theme = "coffee", Gift = "furn:jar_big", GiftName = "big jar", Street = true },
            new Area { Id = "st_records", Scene = "Street125_records", Name = "the record street", Theme = "records", Gift = "furn:keys", GiftName = "keyboard", Street = true },
            new Area { Id = "st_rec", Scene = "Street125_rec", Name = "the rec street", Theme = "rec", Gift = "furn:globe", GiftName = "globe", Street = true },
            new Area { Id = "st_rooftop", Scene = "Street125_rooftop", Name = "the rooftop street", Theme = "rooftop", Gift = "furn:lamp_globe", GiftName = "globe lamp", Street = true },
            new Area { Id = "st_club", Scene = "Street125_club", Name = "the club street", Theme = "club", Gift = "furn:light_bar", GiftName = "light bar", Street = true },
            new Area { Id = "st_theater", Scene = "Street125_theater", Name = "the theater street", Theme = "theater", Gift = "furn:drums", GiftName = "drum set", Street = true },
            new Area { Id = "st_festival", Scene = "Street125_festival", Name = "the festival street", Theme = "festival", Gift = "furn:rug_runner", GiftName = "runner rug", Street = true },
            new Area { Id = "st_arena", Scene = "Street125_arena", Name = "the arena street", Theme = "arena", Gift = "furn:shelf_jars", GiftName = "jar shelf", Street = true },
        };
    }
}
