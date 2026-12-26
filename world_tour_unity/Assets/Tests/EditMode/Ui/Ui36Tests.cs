using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WorldTour.Game.Ui;

namespace WorldTour.Game.EditTests
{
    /// <summary>UI36: the parts that build UI. Off without the new interface; on, one card style, one button style, small counters.</summary>
    public class Ui36Tests
    {
        Ui12Set _set;
        GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _set = AssetDatabase.LoadAssetAtPath<Ui12Set>("Assets/Art/Ui12/Ui12Set.asset");
            _root = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
        }

        [TearDown]
        public void TearDown()
        {
            Ui36.CardsOn = Ui36.ButtonsOn = Ui36.QuestionOn = Ui36.WardrobeOn = Ui36.CountersOn = Ui36.HintOn = true;
            Ui12.Use(null);
            Object.DestroyImmediate(_root);
        }

        RectTransform Box(string n, float w, float h, Transform parent = null)
        {
            var go = new GameObject(n, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent != null ? parent : _root.transform, false);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        [Test]
        public void WithoutTheNewInterface_NothingIsOn()
        {
            Assert.IsFalse(Ui36.Cards || Ui36.Buttons || Ui36.Question || Ui36.Wardrobe || Ui36.Counters || Ui36.HintBar);
            RectTransform c = Box("c", 300, 120);
            Ui12.Card(c, Ui12.EdgeCoral);
            Assert.IsNull(c.GetComponent<SoftShadow36>());
            Assert.AreEqual(Ui12.EdgeCoral, c.GetComponent<Image>().color);
        }

        [Test]
        public void Card_HasOneHairlineAndOneSoftShadow()
        {
            Ui12.Use(_set);
            RectTransform c = Box("c", 300, 120), tail = Box("Tail", 20, 20);
            RectTransform face = Ui12.Card(c, Ui12.EdgeCoral);
            Assert.AreEqual(Ui36.Hairline, c.GetComponent<Image>().color);
            Assert.AreEqual(1, c.GetComponents<SoftShadow36>().Length);
            Assert.AreEqual(Ui36.Edge, face.offsetMin.x, 0.001f);
            Ui12.Card(tail, Ui12.EdgeBlue);
            Assert.IsNull(tail.GetComponent<SoftShadow36>(), "a tail casts none");
            Ui36.CardsOn = false;
            RectTransform d = Box("d", 300, 120);
            Ui12.Card(d, Ui12.EdgeCoral);
            Assert.AreEqual(Ui12.EdgeCoral, d.GetComponent<Image>().color);
        }

        [Test]
        public void SoftShadow_AddsTwoCopies_AndNoneUnderLite()
        {
            Ui12.Use(_set);
            RectTransform c = Box("c", 300, 120);
            c.gameObject.AddComponent<Image>();
            Ui36.Lift(c.GetComponent<Image>());
            SoftShadow36 s = c.GetComponent<SoftShadow36>();
            var vh = new VertexHelper();
            foreach (var p in new[] { new Vector3(-150, -60), new Vector3(-150, 60), new Vector3(150, 60) }) vh.AddVert(p, Color.white, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            s.ModifyMesh(vh);
            Assert.AreEqual(9, vh.currentVertCount);
            Ui36.NoShadow = true;
            s.ModifyMesh(vh);
            Assert.AreEqual(9, vh.currentVertCount);
            Ui36.NoShadow = false;
            vh.Dispose();
        }

        [Test]
        public void Button_OneRing_NoPad_AndTheHitAreaUnchanged()
        {
            Ui12.Use(_set);
            RectTransform root = Box("b", 240, 56);
            Image Part(string n) { var r = Box(n, 14, 14, root); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; return r.gameObject.AddComponent<Image>(); }
            Image shadow = Part("Shadow"), ring = Part("Ring"), pad = Part("Pad"), face = Part("Face"), focus = Part("FocusRing");
            Ui36.Dress(shadow.rectTransform, shadow, ring, pad, face, focus);
            Assert.IsFalse(pad.enabled);
            Assert.AreEqual(new Vector2(240, 56), root.sizeDelta);
            Assert.AreEqual(2f * Ui36.Edge, ring.rectTransform.sizeDelta.x, 0.001f);
            Assert.AreEqual(0f, face.rectTransform.sizeDelta.x, 0.001f);
            Assert.Greater(focus.rectTransform.sizeDelta.x, ring.rectTransform.sizeDelta.x + 6f, "the focus ring shows round the button");
            Assert.AreSame(Ui36.Soft, shadow.sprite);
        }

        TextMeshProUGUI Words(RectTransform parent, float size)
        {
            var t = Box("Text", 10, 10, parent).gameObject.AddComponent<TextMeshProUGUI>();
            Theme.ApplyFont(t, FontRole.BodyBold);
            t.fontSize = size; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        [Test]
        public void Counter_OpensOnAChange_ClosesLater_AndKeepsEveryWord()
        {
            Ui12.Use(_set);
            RectTransform host = Box("pill", 360, 40);
            host.gameObject.AddComponent<Image>();
            CounterFold36 f = CounterFold36.For(host, Words(host, 19f), CounterFold36.Bolt);
            Assert.AreSame(f, CounterFold36.For(host, null, null), "made once");
            const string full = "static cleared here: 9,999   (10 hiding today)";
            f.Set(full, "9,999", 10f);
            Assert.AreEqual(full, f.Shown);
            float open = f.Width;
            Assert.LessOrEqual(open, 440f, "the longest words: a little wider than the old 360 pill, hanging to its left, still clear of the middle");
            f.Step(10f + CounterFold36.Seconds + 0.1f);
            Assert.AreEqual("9,999", f.Shown);
            Assert.Less(f.Width, open);
            f.Set(full, "9,999", 30f);
            Assert.AreEqual("9,999", f.Shown, "no change, stays small");
            f.Set("static cleared here: 10,000   (9 hiding today)", "10,000", 31f);
            Assert.IsTrue(f.Open);
            Assert.IsFalse(host.GetComponent<Image>().enabled);
        }

        [Test]
        public void StickerCounter_FitsItsOldPill()
        {
            Ui12.Use(_set);
            RectTransform host = Box("CountPill", 176, 36);
            CounterFold36 f = CounterFold36.For(host, Words(host, 22f), null);
            f.Set("stickers 10/10", "10/10", 0f);
            Assert.LessOrEqual(f.Width, host.sizeDelta.x);
        }

        [Test]
        public void HintBar_IsLower_AndItsLineStillFits()
        {
            Ui12.Use(_set);
            RectTransform bar = Box("Hint", 760, 48);
            bar.anchoredPosition = new Vector2(0, 84);
            Ui36.Hint(bar, false);
            Assert.AreEqual(Ui36.HintBottom, bar.anchoredPosition.y);
            Assert.AreEqual(Ui36.HintHeight, bar.sizeDelta.y);
            var t = Words(bar, 22f);
            Assert.LessOrEqual(t.GetPreferredValues("Walk with the arrow keys or click the ground", 2000f, 0f).x + 72f, 760f);
        }

        [Test]
        public void Swatch_PickedIsInk_AndAFingerGetsMoreRoom()
        {
            Ui12.Use(_set);
            var img = Box("Color_0", 40, 40).gameObject.AddComponent<Image>();
            Ui36.Swatch(img, true);
            Assert.AreEqual(Theme.Color(ColorRole.Ink), img.color);
            Ui36.Swatch(img, false);
            Assert.AreEqual(Ui36.Hairline, img.color);
            Assert.AreEqual(-Ui36.SwatchReach, img.raycastPadding.x);
        }
    }
}
