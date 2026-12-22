using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using WorldTour.Game.Modes;
using WorldTour.Game.Ui;

namespace WorldTour.Game.EditTests
{
    /// <summary>Stage 21 box 4: the page inputs of the typed boxes on a touch tablet, against a fake page.</summary>
    public sealed class DomLineTests
    {
        private sealed class Box { public string Text = ""; public int Version, Enter; public bool Visible = true, Focused; public int Selected; }

        private sealed class FakePage : IDomLines
        {
            public readonly Dictionary<int, Box> Boxes = new Dictionary<int, Box>();
            public bool Up = true;
            public bool Available { get { return Up; } }
            public void Show(int id, string text, string placeholder, string ink, bool centred, int weight, float spacingEm, int maxChars) { Boxes[id] = new Box { Text = text }; }
            public void Place(int id, float x, float y, float w, float h, float padX, float fontPx) { }
            public void Visible(int id, bool on) { Boxes[id].Visible = on; }
            public int Version(int id) { return Boxes[id].Version; }
            public string Text(int id) { return Boxes[id].Text; }
            public void Set(int id, string text) { Boxes[id].Text = text; }
            public bool TakeEnter(int id) { bool e = Boxes[id].Enter > 0; Boxes[id].Enter = 0; return e; }
            public bool Focused(int id) { return Boxes[id].Focused; }
            public void Select(int id) { Boxes[id].Selected++; }
            public void Blur(int id) { Boxes[id].Focused = false; }
            public void Remove(int id) { Boxes.Remove(id); }
        }

        private FakePage _page;
        private IDomLines _was;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _was = DomLine.Bridge;
            DomLine.Bridge = _page = new FakePage();
            TouchWords.Touch = true;
            _root = new GameObject("root", typeof(RectTransform), typeof(Canvas));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            DomLine.Bridge = _was;
            TouchWords.Touch = false;
        }

        private TypedField Field() { return TypedField.Make((RectTransform)_root.transform, "type it here", 560f); }
        private static DomLine Dom(TypedField f) { return f.Input.GetComponent<DomLine>(); }
        private static void Update(TypedField f) { typeof(TypedField).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f, null); }

        private Box Only() { Assert.AreEqual(1, _page.Boxes.Count); foreach (Box b in _page.Boxes.Values) return b; return null; }

        private void Type(Box b, string text) { b.Text = text; b.Version++; }

        [Test]
        public void WithoutTheTouchFlagNoPageInputIsMade()
        {
            TouchWords.Touch = false;
            Assert.IsNull(Dom(Field()));
        }

        [Test]
        public void WithoutAPageNoPageInputIsMade()
        {
            _page.Up = false;
            Assert.IsNull(Dom(Field()));
        }

        [Test]
        public void WhatSheTypesReachesTheFieldThroughItsOwnFilter()
        {
            TypedField f = Field();
            DomLine d = Dom(f);
            d.Tick();
            Box b = Only();
            Type(b, "Rhy\tThm");
            d.Tick();
            Assert.AreEqual("rhythm", f.Text);
            Assert.AreEqual("rhythm", b.Text, "the page shows what the game holds");
        }

        [Test]
        public void EnterSubmitsOnce()
        {
            TypedField f = Field();
            string got = null; int n = 0;
            f.Submitted += s => { got = s; n++; };
            DomLine d = Dom(f);
            d.Tick();
            Box b = Only();
            Type(b, "drum");
            b.Enter = 1;
            d.Tick();
            Update(f);
            Update(f);
            Assert.AreEqual("drum", got);
            Assert.AreEqual(1, n);
        }

        [Test]
        public void TextSetByTheGameShowsInThePage()
        {
            TypedField f = Field();
            DomLine d = Dom(f);
            d.Tick();
            f.Text = "tempo";
            d.Tick();
            Assert.AreEqual("tempo", Only().Text);
        }

        [Test]
        public void LockingTakesTheInputAwayAndKeepsHerAnswer()
        {
            TypedField f = Field();
            DomLine d = Dom(f);
            d.Tick();
            Type(Only(), "chord");
            f.Lock();
            Assert.AreEqual(0, _page.Boxes.Count, "no input, so no keyboard");
            Assert.AreEqual("chord", f.Text);
            Assert.AreEqual(1f, f.Input.textViewport.GetComponent<CanvasGroup>().alpha, "the game's own text shows again");
            d.Tick();
            Assert.AreEqual(0, _page.Boxes.Count);
        }

        [Test]
        public void AFadedCardHidesTheInput()
        {
            TypedField f = Field();
            DomLine d = Dom(f);
            d.Tick();
            var g = _root.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            d.Tick();
            Assert.IsFalse(Only().Visible);
            g.alpha = 1f;
            d.Tick();
            Assert.IsTrue(Only().Visible);
        }

        [Test]
        public void SelectAllGoesToThePageInput()
        {
            TypedField f = Field();
            DomLine d = Dom(f);
            d.Tick();
            f.SelectAll();
            Assert.AreEqual(1, Only().Selected);
        }

        [Test]
        public void CleanCapsAtTheFieldsLimit()
        {
            Assert.AreEqual("abc", DomLine.Clean("abcdef", null, 3));
            Assert.AreEqual("ab", DomLine.Clean("a\r\n\tb", null, 0));
            Assert.AreEqual("", DomLine.Clean(null, null, 3));
        }
    }
}
