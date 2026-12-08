using System;
using System.Collections.Generic;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.World.Stickers125;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): the dogs' memory inside the shared save: one added top-level key <c>dogs125</c> in <see cref="SaveBlob.Extra"/> beside <c>world</c> and <c>stick125</c> (the old 2D game keeps it
    /// untouched; an empty state removes the key so an old save round-trips exactly as it was). Also the all-dogs sticker, given through the sticker reward code (see <see cref="GiveSticker"/>).
    /// </summary>
    public static class Dogs125Save
    {
        public const string SaveKey = "dogs125";

        public static Dogs125State Read(SaveBlob blob)
        {
            var s = new Dogs125State();
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[SaveKey] : null;
            if (v == null || v.Kind != JsonKind.Object) return s;
            JsonValue p = v["petted"];
            if (p != null && p.Kind == JsonKind.Array) foreach (JsonValue x in p.Items) if (x != null && x.Kind == JsonKind.String && x.String.Length > 0) s.Petted.Add(x.String);
            JsonValue g = v["sticker"];
            s.StickerGiven = g != null && g.Kind == JsonKind.Number && g.Number > 0;
            return s;
        }

        public static void Write(SaveBlob blob, Dogs125State st)
        {
            if (blob == null || st == null) return;
            if (st.IsEmpty)
            {
                if (blob.Extra != null && blob.Extra.Kind == JsonKind.Object && blob.Extra[SaveKey] != null)
                {
                    JsonValue rest = JsonValue.Obj();
                    foreach (string k in blob.Extra.Keys) if (k != SaveKey) rest.Set(k, blob.Extra[k]);
                    blob.Extra = rest;
                }
                return;
            }
            if (blob.Extra == null || blob.Extra.Kind != JsonKind.Object) blob.Extra = JsonValue.Obj();
            JsonValue o = JsonValue.Obj();
            var ids = new List<string>(st.Petted); ids.Sort(StringComparer.Ordinal);
            var items = new List<JsonValue>();
            foreach (string id in ids) items.Add(JsonValue.Str(id));
            o.Set("petted", JsonValue.Arr(items));
            if (st.StickerGiven) o.Set("sticker", JsonValue.Num(1));
            blob.Extra.Set(SaveKey, o);
        }

        /// <summary>
        /// The all-dogs sticker, through the existing sticker reward code, additively and without touching anyone's file: the coins go to the same purse the hidden stickers pay (<c>blob.Fans.Coins</c>,
        /// as Stickers125Save.Take does), and the optional gift (an avatar or home id named in dogs125.json) goes through <see cref="Stickers125Save.GiveGift"/>, the sticker code's own gift giver. That "the
        /// sticker is given" is remembered in this key (see <see cref="Dogs125Rules.TakeSticker"/>: once, ever). The journal's sticker table is NOT written (Office counts its keys against the milestone total):
        /// QUESTIONS says what a journal slot for it needs. Returns the gift id given ("" = none). The caller saves.
        /// </summary>
        public static string GiveSticker(SaveBlob blob, Dogs125Data data)
        {
            if (blob == null || data == null) return "";
            blob.Fans.Coins += Math.Max(0, data.coins);
            if (!string.IsNullOrEmpty(data.gift) && Stickers125Save.GiveGift(blob, data.gift)) return data.gift;
            return "";
        }
    }
}
