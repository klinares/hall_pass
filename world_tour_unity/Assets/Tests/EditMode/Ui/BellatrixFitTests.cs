using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.Game.Show;
using WorldTour.Game.Ui;

namespace WorldTour.Game.EditTests
{
    /// <summary>
    /// Phase 12 rename (advisor 2026-11-29 20:10): "Bellatrix" is longer than "Riff", and the lines must still fit their boxes without a smaller font.
    /// Widths are measured with the real sticker button's label (its font, set by the theme as at run time) at the size each screen uses.
    /// A box that already shrinks long labels to fit (the home box) must not have to shrink the new name more than it shrank what was there.
    /// </summary>
    public class BellatrixFitTests
    {
        GameObject _go;
        TMP_Text _label;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Ui/Prefabs/StickerButton.prefab");
            Assert.IsNotNull(prefab, "the sticker button prefab");
            _go = Object.Instantiate(prefab);
            _label = _go.GetComponentInChildren<TMP_Text>(true);
            Theme.ApplyFont(_label, FontRole.Display);
            _label.enableAutoSizing = false;
        }

        [TearDown]
        public void TearDown() { if (_go != null) Object.DestroyImmediate(_go); }

        float W(string s, float size, FontRole role = FontRole.Display)
        {
            Theme.ApplyFont(_label, role);
            _label.fontSize = size;
            return _label.GetPreferredValues(s).x;
        }

        static float PanelInner { get { return ShowLayout.PanelWidth / ShowLayout.PanelScale - 2f * 20f; } }

        [Test]
        public void TheEditorTab_IsNoWiderThanItsWidestNeighbour()
        {
            float size = Tokens.FontButtonSm * 0.9f, tw = (PanelInner - 8f * 6f) / 7f;
            float b = W("bellatrix", size), widest = W("hair color", size);
            TestContext.WriteLine("editor tab: bellatrix " + b.ToString("F1") + " px, hair color " + widest.ToString("F1") + " px, tab " + tw.ToString("F1") + " px");
            Assert.LessOrEqual(b, widest, "no wider than \"hair color\" in the same row");
            Assert.Less(b, tw - 8f, "inside the tab");
        }

        [Test]
        public void TheBackstageTab_FitsItsSticker()
        {
            float size = Tokens.FontButtonSm, tw = (PanelInner - 8f * 4f) / 5f;
            float b = W("bellatrix", size);
            TestContext.WriteLine("backstage tab: bellatrix " + b.ToString("F1") + " px, tab " + tw.ToString("F1") + " px");
            Assert.Less(b, tw - 16f);
        }

        [Test]
        public void TheHomeBox_GroupAndPieces_NeedNoSmallerFontThanBefore()
        {
            const float size = 28f;   // the sticker label's own size (HomeGame auto-sizes down from it, 16 at least)
            // the group button (108 wide); "1" is the count of her pieces in the box
            float group = W("bellatrix 1", size), oldGroup = W("riff's bed 1", size);
            TestContext.WriteLine("home group: bellatrix 1 " + group.ToString("F1") + " px, riff's bed 1 " + oldGroup.ToString("F1") + " px (label 60 px)");
            Assert.LessOrEqual(group, oldGroup, "the group name needs no smaller font than \"riff's bed\" did");
            // the piece buttons (170 wide): no wider than the widest piece name that was already there
            string widestOld = HomeCatalogue.All.Select(p => p.Name).Where(n => !n.Contains("bellatrix") && n != "dog bowls").OrderByDescending(n => W(n, size)).First();
            float limit = W(widestOld + " x2", size);
            foreach (string n in new[] { "bellatrix's bed", "dog bowls" })
            {
                float w = W(n + " x2", size);
                TestContext.WriteLine("home piece: " + n + " x2 " + w.ToString("F1") + " px, widest before (" + widestOld + " x2) " + limit.ToString("F1") + " px (label 122 px)");
                Assert.LessOrEqual(w, limit, n);
            }
            Assert.IsTrue(HomeCatalogue.All.Any(p => p.Name == "bellatrix's bed") && HomeCatalogue.All.Any(p => p.Name == "dog bowls"), "\"bellatrix's bowls\" was wider than any piece name there (188.8 px against 174.5), so it is \"dog bowls\"");
        }

        [Test]
        public void TheFanMailHandle_FitsItsLine()
        {
            float w = W("@bellatrix_fan_club", 14.4f, FontRole.BodyBold);
            TestContext.WriteLine("fan mail handle " + w.ToString("F1") + " px of 400");
            Assert.Less(w, 400f);
        }
    }
}
