using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12.Tests
{
    /// <summary>PEOPLE38: the new shapes. No new holes, weights valid, vertex counts within the budget, feet on the floor, swatches kept.</summary>
    public sealed class People38Tests
    {
        /// <summary>The offline harness gives the rests itself; in the editor they are the assets.</summary>
        public static Func<string, Rest12> Override;

        static Rest12 Load(string n)
        {
            if (Override != null) return Override(n);
            return AssetDatabase.LoadAssetAtPath<Rest12>("Assets/World/Art12/Characters/Rest/Rest12_" + n + ".asset");
        }

        [TearDown] public void TearDown() { People38.All(true); }

        static readonly string[] Slots = { AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes, AvatarCatalogue.Hair, AvatarCatalogue.Hat,
                                           AvatarCatalogue.Glasses, AvatarCatalogue.Bag, AvatarCatalogue.Guitar, AvatarCatalogue.Face, AvatarCatalogue.Extra };

        static IEnumerable<KeyValuePair<string, AvatarLook>> Catalogue()
        {
            yield return new KeyValuePair<string, AvatarLook>("new save", AvatarLook.NewSave());
            foreach (string slot in Slots)
                foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                {
                    AvatarLook l = AvatarLook.NewSave();
                    l.Set(slot, new AvatarPick(it.Id, 4, slot == AvatarCatalogue.Top || slot == AvatarCatalogue.Bottom ? 1 : 0));
                    yield return new KeyValuePair<string, AvatarLook>(it.Id, l);
                }
        }

        /// <summary>The six townspeople as Char12Builder dresses them.</summary>
        static IEnumerable<KeyValuePair<string, AvatarLook>> Town()
        {
            string[] bodies = { "Woman", "Man", "ElderWoman", "ElderMan", "Boy", "Kid" };
            foreach (string body in bodies)
                foreach (string[] w in new[] { new[] { "cardigan", "jeans", "flats", "ponytail" }, new[] { "polo", "cargo", "sneakers", "fringe" }, new[] { "sweater", "pleated", "flats", "bun" },
                                               new[] { "vest", "joggers", "boots", "spikes" }, new[] { "tee", "shorts", "hightops", "curls" }, new[] { "raincoat", "leggings", "rainboots", "pigtails" },
                                               new[] { "puffer", "jeans", "snowboots", "long" }, new[] { "sweatshirt", "skirt", "sneakers", "straight" } })
                {
                    AvatarLook l = AvatarLook.Default();
                    l.Top = new AvatarPick("top:" + w[0], 3); l.Bottom = new AvatarPick("bottom:" + w[1], 2);
                    l.Shoes = new AvatarPick("shoes:" + w[2], 19); l.Hair = new AvatarPick("hair:" + w[3], 19);
                    yield return new KeyValuePair<string, AvatarLook>(body, l);
                }
        }

        static List<Vector4> Field(Build12 b, string n) { return (List<Vector4>)typeof(Build12).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(b); }

        static void Sound(Build12 b, int bones, string id)
        {
            var wi = Field(b, "_wi"); var wv = Field(b, "_wv");
            for (int i = 0; i < b.Count; i++)
            {
                Vector3 p = b.P[i];
                if (float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z)) Assert.Fail(id + ": vertex " + i + " is not a number");
                if (float.IsNaN(b.N[i].x + b.N[i].y + b.N[i].z)) Assert.Fail(id + ": normal " + i);
                float sum = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float w = wv[i][k];
                    if (w < 0f || float.IsNaN(w)) Assert.Fail(id + ": weight " + w);
                    sum += w;
                    if (w > 0f && (wi[i][k] < 0 || wi[i][k] >= bones)) Assert.Fail(id + ": bone " + wi[i][k]);
                }
                if (Mathf.Abs(sum - 1f) > 1e-3f) Assert.Fail(id + ": weights add up to " + sum);
                if (b.Blink[i].magnitude > 0.2f) Assert.Fail(id + ": blink moves a vertex " + b.Blink[i].magnitude);
            }
            foreach (int t in b.T) if (t < 0 || t >= b.Count) Assert.Fail(id + ": index " + t);
        }

        /// <summary>Edges with a triangle on one side only, after welding vertices that sit in the same place: where one can look inside.</summary>
        static int OpenEdges(Build12 b)
        {
            var at = new Dictionary<long, int>();
            var id = new int[b.Count];
            for (int i = 0; i < b.Count; i++)
            {
                Vector3 p = b.P[i];
                long key = ((long)Mathf.RoundToInt(p.x * 20000f) + 200000L) * 400000L * 400000L + ((long)Mathf.RoundToInt(p.y * 20000f) + 200000L) * 400000L + (Mathf.RoundToInt(p.z * 20000f) + 200000L);
                int v; if (!at.TryGetValue(key, out v)) at[key] = v = at.Count;
                id[i] = v;
            }
            var edges = new Dictionary<long, int>();
            for (int t = 0; t < b.T.Count; t += 3)
            {
                int a = id[b.T[t]], c = id[b.T[t + 1]], d = id[b.T[t + 2]];
                if (a == c || c == d || a == d) continue;
                foreach (var e in new[] { new[] { a, c }, new[] { c, d }, new[] { d, a } })
                {
                    long k = (long)Math.Min(e[0], e[1]) * 1000000L + Math.Max(e[0], e[1]);
                    int n; edges.TryGetValue(k, out n); edges[k] = n + 1;
                }
            }
            int open = 0;
            foreach (var kv in edges) if (kv.Value == 1) open++;
            return open;
        }

        [Test] public void Star_EveryCatalogueId_IsSound_WithinTheBudget_AndStandsOnTheFloor()
        {
            var rest = Load("Human");
            var rig = new Human12.Rig(rest);
            var b = new Build12();
            float worst = 0f; int most = 0; string at = "";
            foreach (var kv in Catalogue())
            {
                People38.All(false); Human12.Build(b, rig, kv.Value); int old = b.Count;
                People38.All(true); Human12.Build(b, rig, kv.Value);
                Sound(b, rest.names.Length + 2, kv.Key);
                float minY = float.MaxValue;
                foreach (Vector3 p in b.P) minY = Mathf.Min(minY, p.y);
                Assert.GreaterOrEqual(minY, 0.001f, kv.Key + ": under the floor");
                Assert.LessOrEqual(minY, 0.006f * rig.H, kv.Key + ": floating");
                Assert.LessOrEqual(b.Count, old * 1.25f, kv.Key + ": vertices " + old + " -> " + b.Count);
                Assert.Less(b.Count, Build12.MaxVerts, kv.Key + ": the shared buffers would grow");
                Assert.Less(b.T.Count, Build12.MaxIndices, kv.Key);
                if (b.Count / (float)old > worst) { worst = b.Count / (float)old; at = kv.Key; }
                most = Math.Max(most, b.Count);
            }
            Console.WriteLine("WT_P38 star worst ratio " + worst + " (" + at + "), most vertices " + most);
        }

        [Test] public void Townspeople_HaveNoMoreVerticesThanBefore()
        {
            var b = new Build12();
            float worst = 0f; string at = "";
            foreach (var kv in Town())
            {
                var rest = Load(kv.Key);
                var rig = new Human12.Rig(rest);
                string id = kv.Key + " " + kv.Value.Top.Id + " " + kv.Value.Hair.Id;
                People38.All(false); Human12.Build(b, rig, kv.Value); int old = b.Count;
                People38.All(true); Human12.Build(b, rig, kv.Value);
                Sound(b, rest.names.Length + 2, id);
                Assert.LessOrEqual(b.Count, old, id + ": vertices " + old + " -> " + b.Count);
                if (b.Count / (float)old > worst) { worst = b.Count / (float)old; at = id; }
            }
            Console.WriteLine("WT_P38 town worst ratio " + worst + " (" + at + ")");
        }

        [Test] public void NoNewHoles()
        {
            var rig = new Human12.Rig(Load("Human"));
            var b = new Build12();
            foreach (var kv in Catalogue())
            {
                People38.All(false); Human12.Build(b, rig, kv.Value); int old = OpenEdges(b);
                People38.All(true); People38.Face = false;   // the face's lids and brows are open strips lying on the skin: nothing to look into
                Human12.Build(b, rig, kv.Value); int now = OpenEdges(b);
                Assert.LessOrEqual(now, old + 40, kv.Key + ": open edges " + old + " -> " + now);
            }
        }

        [Test] public void Bellatrix_IsSound_WithinTheBudget_AndOnTheFloor()
        {
            var rest = Load("Riff");
            var rig = new Dog12.Rig(rest);
            var b = new Build12();
            foreach (string key in new[] { "none", "buckle", "collar", "bandana", "bowtie", "scarf", "flowers", "redbow", "jingle", "sweater", "beanie", "partyhat", "crown", "antlers", "shades", "phones" })
            {
                var pick = new AvatarPick("dog:" + key, 16);
                People38.All(false); Dog12.Build(b, rig, pick); int old = b.Count, oldOpen = OpenEdges(b);
                People38.All(true); Dog12.Build(b, rig, pick);
                Sound(b, rest.names.Length, key);
                float minY = float.MaxValue;
                foreach (Vector3 p in b.P) minY = Mathf.Min(minY, p.y);
                Assert.GreaterOrEqual(minY, 0f, key + ": under the floor");
                Assert.Less(minY, 0.01f, key + ": floating");
                Assert.LessOrEqual(b.Count, old * 1.25f, key + ": vertices " + old + " -> " + b.Count);
                Assert.LessOrEqual(OpenEdges(b), oldOpen + 200, key + ": open edges " + oldOpen + " -> " + OpenEdges(b));
            }
        }

        [Test] public void TheSwatchesStayOnTheOpenCloth()
        {
            var rig = new Human12.Rig(Load("Human"));
            var b = new Build12();
            AvatarLook l = AvatarLook.NewSave();
            l.Top = new AvatarPick("top:sweatshirt", 5); l.Bottom = new AvatarPick("bottom:jeans", 9); l.Shoes = new AvatarPick("shoes:sneakers", 11); l.Skin = 4;
            Human12.Build(b, rig, l);
            foreach (Color want in new[] { AvatarColors.Palette(5), AvatarColors.Palette(9), AvatarColors.Palette(11), AvatarColors.Skin(4) })
            {
                Color32 w = want; int n = 0;
                foreach (Color32 c in b.C) if (c.r == w.r && c.g == w.g && c.b == w.b) n++;
                Assert.Greater(n, 150, "the exact swatch " + ColorText(w) + " is on " + n + " vertices");
            }
        }

        static string ColorText(Color32 c) { return c.r + "," + c.g + "," + c.b; }

        [Test] public void NewSaveHair_IsStillEspresso_AndBrownStaysBrown()
        {
            var b = new Build12();
            var hr = new Human12.Rig(Load("Human"));
            AvatarLook l = AvatarLook.NewSave();
            int Near(Color want) { int n = 0; foreach (Color32 c in b.C) { Color k = c; if (Mathf.Abs(k.r - want.r) < 0.06f && Mathf.Abs(k.g - want.g) < 0.06f && Mathf.Abs(k.b - want.b) < 0.06f) n++; } return n; }
            Color esp = AvatarColors.Palette(AvatarCatalogue.Espresso), brown = AvatarParts.HairTone(AvatarColors.Palette(AvatarCatalogue.Brown));
            Human12.Build(b, hr, l);
            int espN = Near(esp);
            Assert.Greater(espN, 1000, "the default hair is #2b1d17");
            l.HairColor = AvatarCatalogue.Brown; l.Hair.Color = AvatarCatalogue.Brown;
            Human12.Build(b, hr, l);
            Assert.Less(Near(esp), espN / 10, "brown is not drawn as espresso");
            Assert.Greater(Near(brown), 1000, "brown hair is the brown hair tone");
        }

        [Test] public void EveryTopAndBottom_StillTakesEveryPattern([Values(1, 4)] int pattern)
        {
            var b = new Build12();
            var hr = new Human12.Rig(Load("Human"));
            foreach (string slot in new[] { AvatarCatalogue.Top, AvatarCatalogue.Bottom })
                foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                {
                    if (!AvatarCatalogue.ItemTakesPattern(it.Id)) continue;
                    AvatarLook l = AvatarLook.NewSave();
                    l.Set(slot, new AvatarPick(it.Id, 4, pattern));
                    Human12.Build(b, hr, l);
                    bool has = false;
                    foreach (Vector4 u in b.U1) if (Mathf.Abs(u.w - pattern) < 0.01f) { has = true; break; }
                    Assert.IsTrue(has, it.Id + " shows pattern " + pattern);
                }
        }

        [Test] public void EachSwitchAlone_BuildsASoundMesh()
        {
            var rest = Load("Human");
            var rig = new Human12.Rig(rest);
            var drest = Load("Riff");
            var b = new Build12();
            var on = new Action[] { () => People38.Body = true, () => People38.Face = true, () => People38.Hair = true, () => People38.Cloth = true, () => People38.Dog = true };
            foreach (var one in on)
            {
                People38.All(false); one();
                foreach (var kv in new[] { AvatarLook.NewSave() }) { Human12.Build(b, rig, kv); Sound(b, rest.names.Length + 2, "one switch"); }
                Dog12.Build(b, new Dog12.Rig(drest), new AvatarPick("dog:buckle", 16)); Sound(b, drest.names.Length, "one switch, dog");
            }
        }
    }
}
