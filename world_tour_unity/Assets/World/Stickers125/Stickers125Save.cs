using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Core.Maths.Gen;

namespace WorldTour.World.Stickers125
{
    /// <summary>
    /// Stage 12.5 (STICKERS): reads and writes <see cref="Stk125State"/> inside the shared save (one added top-level key, <c>stick125</c>, in <see cref="SaveBlob.Extra"/> beside <c>world</c>; the old 2D game keeps
    /// it untouched) and hands out the rewards: a few coins for each sticker and, for a full area, one gift (a home piece from the furniture catalogue or a wardrobe item), each once.
    /// </summary>
    public static class Stickers125Save
    {
        public static Stk125State Read(SaveBlob blob)
        {
            JsonValue v = blob != null && blob.Extra != null && blob.Extra.Kind == JsonKind.Object ? blob.Extra[Stk125State.SaveKey] : null;
            return Stk125State.Read(v);
        }

        /// <summary>Writes the state; an empty state removes the key (so an old save round-trips exactly as it was).</summary>
        public static void Write(SaveBlob blob, Stk125State state)
        {
            if (blob == null || state == null) return;
            if (state.IsEmpty)
            {
                if (blob.Extra != null && blob.Extra.Kind == JsonKind.Object && blob.Extra[Stk125State.SaveKey] != null)
                {
                    JsonValue rest = JsonValue.Obj();   // JsonValue has no Remove: the other keys are copied over in order
                    foreach (string k in blob.Extra.Keys) if (k != Stk125State.SaveKey) rest.Set(k, blob.Extra[k]);
                    blob.Extra = rest;
                }
                return;
            }
            if (blob.Extra == null || blob.Extra.Kind != JsonKind.Object) blob.Extra = JsonValue.Obj();
            blob.Extra.Set(Stk125State.SaveKey, state.ToJson());
        }

        /// <summary>Takes a sticker: marks it, adds the coins and (once, on a full area) the gift. The caller saves. Returns what happened.</summary>
        public static S125Found Take(SaveBlob blob, Stk125State state, Stickers125Data data, string area, int n, out string giftGiven)
        {
            giftGiven = "";
            S125Found r = state.Find(data, area, n);
            if (!r.New || blob == null) return r;
            blob.Fans.Coins += r.Coins;
            if (r.GiftNow)
            {
                S125Area a = data.Area(area);
                if (a != null && GiveGift(blob, a.Gift)) giftGiven = a.Gift;
                else r.GiftNow = false;   // an unknown id gives nothing (and the flag stays, so the page never pays twice)
            }
            Write(blob, state);
            return r;
        }

        /// <summary>A home piece ("furn:...") goes in the put-away box; a wardrobe id joins her owned items. Unknown ids give nothing.</summary>
        public static bool GiveGift(SaveBlob blob, string id)
        {
            if (blob == null || string.IsNullOrEmpty(id)) return false;
            if (id.StartsWith("furn:", System.StringComparison.Ordinal)) return HomeRules.Grant(blob, id);
            if (AvatarCatalogue.ById(id) == null) return false;
            if (!blob.Avatar.Owned.Contains(id)) blob.Avatar.Owned.Add(id);
            return true;
        }

        /// <summary>True when the gift id exists in the catalogues (a test checks every area's).</summary>
        public static bool GiftExists(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return id.StartsWith("furn:", System.StringComparison.Ordinal) ? HomeCatalogue.ById(id) != null : AvatarCatalogue.ById(id) != null;
        }

        /// <summary>Test hook "reset": takes every sticker and every gift away again (coins stay: the hook is for tests).</summary>
        public static void Reset(SaveBlob blob, Stk125State state)
        {
            state.Reset();
            Write(blob, state);
        }
    }
}
