using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using WorldTour.Core.Data;
using WorldTour.Core.Maths.Gen;
using WorldTour.Core.Progress;
using WorldTour.Core.Writing;

namespace WorldTour.Core.Tests
{
    /// <summary>Phase 11C: writing.json, the notebook's rules (words, coins once per prompt per day, no repeats, caps) and the notebook in the save.</summary>
    public class WritingTests
    {
        const string Day = "2026-11-28", Day2 = "2026-11-29";
        const long Now = 1764370000000;

        static WritingLoad Shipped() { return WritingFile.Load(DataTestPaths.Read(Path.Combine(DataTestPaths.StreamingAssets, WritingFile.FileName))); }

        static WritingPrompt ShortPrompt() { return Prompt("wr.short.001", "short", 40, 60, 4); }
        static WritingPrompt LongPrompt() { return Prompt("wr.opinion.001", "opinion", 120, 200, 5, WritingFile.Long); }

        static WritingPrompt Prompt(string id, string kind, int min, int max, int checks, string size = WritingFile.Short)
        {
            var p = new WritingPrompt { Id = id, Kind = kind, Title = "t " + id, Prompt = "p", Size = size, Min = min, Max = max };
            p.Plan.AddRange(new[] { "a?", "b?", "c?" });
            for (int i = 0; i < checks; i++) p.Check.Add("check " + i);
            return p;
        }

        /// <summary>A natural-looking text of n words that shares nothing with another seed.</summary>
        static string Words(int n, int seed)
        {
            var bank = new[] { "riff", "ran", "across", "the", "stage", "with", "my", "lucky", "pick", "and", "everyone", "laughed", "while", "drums",
                "kept", "playing", "softly", "under", "bright", "lights", "we", "sang", "about", "rain", "trains", "summer", "friends", "maps", "rivers", "stars" };
            var r = new Random(seed);
            var w = new List<string>();
            for (int i = 0; i < n; i++) w.Add(bank[r.Next(bank.Length)] + (r.Next(4) == 0 ? seed.ToString() + i : ""));
            return "We " + string.Join(" ", w) + ".";
        }

        static NotebookPiece Ready(NotebookData nb, WritingPrompt p, string text)
        {
            NotebookPiece piece = WritingRules.Start(nb, p, Day, Now);
            piece.Text = text;
            piece.Checks = (1 << p.Check.Count) - 1;
            return piece;
        }

        // ---------- the shipped file and the loader ----------

        [Test]
        public void ShippedFile_LoadsAllPromptsWithNoError()
        {
            WritingLoad l = Shipped();
            Assert.IsFalse(l.Refused);
            Assert.IsFalse(l.Findings.Any(f => f.IsError), string.Join("\n", l.Findings.Where(f => f.IsError)));
            Assert.GreaterOrEqual(l.Prompts.Count, 30);
            CollectionAssert.IsEmpty(l.SkippedIds);
            foreach (string k in WritingFile.Kinds) Assert.IsTrue(l.Prompts.Any(p => p.Kind == k), k);
            Assert.AreEqual(l.Prompts.Count, l.Prompts.Select(p => p.Id).Distinct().Count(), "unique ids");
            foreach (WritingPrompt p in l.Prompts)
            {
                Assert.AreEqual(3, p.Plan.Count, p.Id);
                Assert.That(p.Check.Count, Is.InRange(4, 5), p.Id);
                if (p.IsLong) Assert.That(p.Min >= 120 && p.Max <= 200 && p.Min < p.Max, p.Id);
                else if (p.Size == WritingFile.Verse) Assert.That(p.Kind == "short" && p.Min >= 20 && p.Max <= 40 && p.Min < p.Max, p.Id);
                else Assert.That(p.Min >= 40 && p.Max <= 60 && p.Min < p.Max, p.Id);
                if (p.Kind == "informative") StringAssert.IsMatch("^(science|social_studies):", p.Unit, p.Id);
                // advisor 2026-11-29: the notebook's prompt text is in sentence case (a capital first letter), not the game's lowercase style
                foreach (string s in new[] { p.Title, p.Prompt }.Concat(p.Plan).Concat(p.Check))
                    Assert.IsTrue(char.IsUpper(s[0]), p.Id + ": sentence case: \"" + s + "\"");
                StringAssert.DoesNotMatch("\\bbellatrix\\b", p.Prompt + " " + p.Title + " " + string.Join(" ", p.Plan), p.Id + ": Bellatrix is a name");
                StringAssert.DoesNotMatch("(?i)\\briff\\b", p.Prompt + " " + p.Title + " " + string.Join(" ", p.Plan) + " " + string.Join(" ", p.Check), p.Id + ": the dog is Bellatrix now");
            }
        }

        [Test]
        public void ShippedFile_SongVersesAreFourToSixLinesOf20To40Words()
        {
            WritingLoad l = Shipped();
            foreach (string id in new[] { "wr.short.004", "wr.short.005", "wr.short.006" })
            {
                WritingPrompt p = l.ById(id);
                Assert.IsNotNull(p, id);
                Assert.AreEqual(WritingFile.Verse, p.Size, id);
                Assert.AreEqual(20, p.Min, id); Assert.AreEqual(40, p.Max, id);
                StringAssert.Contains("four to six lines", p.Prompt, id);
                Assert.AreEqual(WritingRules.ShortCoins, WritingRules.CoinsFor(p), id);
            }
            Assert.IsTrue(l.Prompts.Where(p => p.Kind == "short" && p.Size == WritingFile.Short).All(p => p.Min == 40 && p.Max == 60), "the other short ones stay 40 to 60");
        }

        [Test]
        public void ShippedFile_DeployedAndProjectCopiesMatch()
        {
            string deployed = Path.GetFullPath(Path.Combine(DataTestPaths.Assets, "..", "..", "world", "StreamingAssets", WritingFile.FileName));
            if (!File.Exists(deployed)) Assert.Ignore("no deployed copy beside the project");
            Assert.AreEqual(File.ReadAllText(deployed), DataTestPaths.Read(Path.Combine(DataTestPaths.StreamingAssets, WritingFile.FileName)));
        }

        [Test]
        public void Loader_MissingOrBrokenFileOffersNothingAndNeverThrows()
        {
            Assert.IsTrue(WritingFile.Load(null).Refused);
            Assert.IsTrue(WritingFile.Load("{ nope").Refused);
            Assert.IsTrue(WritingFile.Load("[]").Refused);
            Assert.AreEqual(0, WritingFile.Load("{\"prompts\":[]}").Prompts.Count);
        }

        [Test]
        public void WritingParityTests_CSharpSkipsTheSamePromptsAsTheNodeValidator()
        {
            string dir = Path.Combine(DataTestPaths.EditMode, "WritingSamples");
            JsonValue expected = StrictJson.Parse(DataTestPaths.Read(Path.Combine(dir, "writing_expected.json")))["samples"];
            var files = Directory.GetFiles(dir, "wr_*.json").Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToList();
            CollectionAssert.AreEqual(files, expected.Keys.ToList(), "every sample has node results; rerun validate_writing.mjs --parity-writing");
            foreach (string name in files)
            {
                WritingLoad l = WritingFile.Load(File.ReadAllText(Path.Combine(dir, name)));
                JsonValue e = expected[name];
                Assert.AreEqual(e["refused"].BoolValue, l.Refused, name + " refused");
                CollectionAssert.AreEqual(e["skipped"].Items.Select(v => v.String).ToList(), l.SkippedIds, name + " skipped");
                Assert.AreEqual(e["kept"].Int, l.Prompts.Count, name + " kept");
            }
        }

        // ---------- words ----------

        [Test]
        public void WordCount_CountsWordsAsAReaderDoes()
        {
            Assert.AreEqual(0, WritingRules.WordCount(null));
            Assert.AreEqual(0, WritingRules.WordCount("   \n\t "));
            Assert.AreEqual(4, WritingRules.WordCount("I don't like rain."));
            Assert.AreEqual(3, WritingRules.WordCount("a well-known  song"));
            Assert.AreEqual(2, WritingRules.WordCount("first - second"), "a lone dash is not a word");
            Assert.AreEqual(5, WritingRules.WordCount("Line one\nline two\r\nend"));
            Assert.AreEqual(2, WritingRules.WordCount("1803 purchase"));
        }

        [Test]
        public void Normalize_IgnoresCasePunctuationAndSpacing()
        {
            Assert.AreEqual(WritingRules.Normalize("Riff ran away!"), WritingRules.Normalize("riff   RAN\naway"));
            Assert.AreEqual("dont stop", WritingRules.Normalize("Don't stop."));
        }

        [Test]
        public void CountLine_SaysHowFarToTheTarget()
        {
            Assert.AreEqual("34 of 40 words", WritingRules.CountLine(34, ShortPrompt()));
            Assert.AreEqual("44 words. target reached!", WritingRules.CountLine(44, ShortPrompt()));
            Assert.AreEqual("70 words. great, that is plenty!", WritingRules.CountLine(70, ShortPrompt()), "past the max is fine: the max is a guide");
        }

        [Test]
        public void PastTheMax_StillEarnsAndIsNeverCut()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            NotebookPiece piece = Ready(nb, p, Words(95, 50));   // far past the max of 60
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, piece, p, Day, Now));
            Assert.AreEqual(96, WritingRules.WordCount(piece.Text), "nothing was cut");
            string typed = "Line\tone\r\nline two " + new string('x', 3000);
            Assert.AreEqual(typed.Length - 1, WritingRules.Tidy(typed).Length, "tidy turns the tab into a space and CRLF into one break, and never cuts");
        }

        [Test]
        public void StoreCheck_WarnsNearTheCapAndRefusesWithoutCutting()
        {
            var nb = new NotebookData();
            NotebookPiece piece = WritingRules.Start(nb, ShortPrompt(), Day, Now);
            int stored = NotebookJson.StoredChars(nb);
            Assert.AreEqual(StoreCheck.Ok, WritingRules.CanStore(nb, piece, "Short and sweet.", stored));
            string near = new string('a', (int)(WritingRules.MaxPieceChars * WritingRules.NearShare) + 1);
            Assert.AreEqual(StoreCheck.Near, WritingRules.CanStore(nb, piece, near, stored));
            StringAssert.StartsWith("almost at the page limit", WritingRules.StoreLine(StoreCheck.Near, near.Length));
            string over = new string('a', WritingRules.MaxPieceChars + 25);
            Assert.AreEqual(StoreCheck.PieceTooLong, WritingRules.CanStore(nb, piece, over, stored));
            Assert.AreEqual("this page is full. finish it and start a new page.", WritingRules.StoreLine(StoreCheck.PieceTooLong, over.Length));
            string atCap = new string('a', WritingRules.MaxPieceChars);
            Assert.AreEqual(StoreCheck.PageFull, WritingRules.CanStore(nb, piece, atCap, stored), "at the hard cap the text is saved and the box takes no more");
            Assert.AreEqual(WritingRules.PageFullLine, WritingRules.StoreLine(StoreCheck.PageFull, atCap.Length));
            Assert.AreEqual("", piece.Text, "a refused text is not stored and nothing is cut");
            foreach (StoreCheck c in new[] { StoreCheck.Near, StoreCheck.PieceTooLong, StoreCheck.NotebookFull, StoreCheck.PageFull })
                Assert.LessOrEqual(WritingRules.StoreLine(c, 2500).Split(' ').Length, 12, c + ": 12 words or fewer");
        }

        /// <summary>11D (advisor P1 17:50): her writing is never lost. A piece far past the old 2,400-character cap is saved, and after a reload every word is there.</summary>
        [Test]
        public void PastTheOldCap_EverythingIsSavedAndEveryWordComesBack()
        {
            Assert.GreaterOrEqual(WritingRules.MaxPieceChars, 9000, "the hard cap holds at least 1,500 words of about six characters");
            var sb = new System.Text.StringBuilder("Dear Sam,\n");
            int n = 0;
            while (sb.Length < WritingRules.OldPieceChars + 3600) { sb.Append("Word").Append(n).Append(n % 17 == 0 ? ".\n" : n % 5 == 0 ? ", " : " "); n++; }
            sb.Append("The \"end\" é!");
            string text = sb.ToString();
            Assert.Greater(text.Length, WritingRules.OldPieceChars + 3000);

            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            NotebookPiece piece = WritingRules.Start(nb, LongPrompt(), Day, Now);
            int stored = NotebookJson.StoredChars(nb);
            StoreCheck c = WritingRules.CanStore(nb, piece, text, stored);
            Assert.IsTrue(c == StoreCheck.Ok || c == StoreCheck.Near, "past the old cap it is still saved (" + c + ")");
            piece.Text = text;
            NotebookJson.ToSave(blob, nb);
            string saved = SaveJson.ToText(blob);

            LoadResult r = SaveJson.Load(saved, Day);   // the reload
            Assert.IsFalse(r.Unreadable);
            NotebookPiece back = NotebookJson.FromSave(r.Blob).ById(piece.Id);
            Assert.AreEqual(text, back.Text, "every character is there after the reload");
            Assert.AreEqual(WritingRules.WordCount(text), WritingRules.WordCount(back.Text), "every word is there");
            StringAssert.EndsWith("The \"end\" é!", back.Text);

            // 1,500 words of typical length fit, and are saved whole
            var words = new System.Text.StringBuilder();
            for (int i = 0; i < 1500; i++) words.Append(i % 2 == 0 ? "music " : "songs ");
            Assert.AreNotEqual(StoreCheck.PieceTooLong, WritingRules.CanStore(nb, piece, words.ToString(), NotebookJson.StoredChars(nb)), "1,500 words fit on one page");
        }

        /// <summary>11D: the warning comes before a new page is refused, and a notebook of full pages stays inside the browser's storage (three copies) and the export limit.</summary>
        [Test]
        public void Caps_StayInsideBrowserStorageAndWarnBeforeFull()
        {
            Assert.Less((double)WritingRules.MaxTotalChars * 2 * 3, 5.0 * 1024 * 1024 * 0.6, "three copies of the notebook in UTF-16 take well under 5 MB");
            Assert.Less((WritingRules.MaxTotalChars - WritingRules.Reserve) * WritingRules.WarnShare, WritingRules.MaxTotalChars - WritingRules.Reserve, "warn before full");
            var nb = new NotebookData();
            WritingPrompt p = LongPrompt();
            string page = new string('y', WritingRules.MaxPieceChars);
            bool warned = false;
            while (true)
            {
                CapState cs = WritingRules.Cap(nb);
                if (cs == CapState.Warn) warned = true;
                NotebookPiece piece = WritingRules.Start(nb, p, Day, Now);
                if (piece == null) break;
                Assert.AreNotEqual(StoreCheck.NotebookFull, WritingRules.CanStore(nb, piece, page, NotebookJson.StoredChars(nb)), "a page that could start can be filled to the hard cap");
                piece.Text = page;
            }
            Assert.IsTrue(warned, "the notebook warned before it was full");
            Assert.LessOrEqual(NotebookJson.StoredChars(nb), WritingRules.MaxTotalChars);
        }

        /// <summary>11D: a save from 11C (pieces up to the old cap) loads exactly as it was and saves back unchanged.</summary>
        [Test]
        public void OldCapSave_LoadsUnchanged()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            NotebookPiece a = WritingRules.Start(nb, ShortPrompt(), Day, Now);
            a.Text = new string('z', WritingRules.OldPieceChars - 1) + "!";
            NotebookJson.ToSave(blob, nb);
            string text = SaveJson.ToText(blob);
            LoadResult r = SaveJson.Load(text, Day);
            Assert.AreEqual(a.Text, NotebookJson.FromSave(r.Blob).ById(a.Id).Text);
            NotebookJson.ToSave(r.Blob, NotebookJson.FromSave(r.Blob));
            Assert.AreEqual(text, SaveJson.ToText(r.Blob), "loading and saving again changes nothing");
        }

        [Test]
        public void VerseTarget_ValidOnlyForShortPromptsAt20To40()
        {
            const string plan = "\"plan\": [\"A?\", \"B?\", \"C?\"], \"check\": [\"A\", \"B\", \"C\", \"D\"]";
            Func<string, string, int, int, WritingLoad> one = (kind, size, min, max) => WritingFile.Load("{\"prompts\":[{\"id\":\"wr." + kind + ".001\",\"kind\":\"" + kind + "\",\"title\":\"T\",\"prompt\":\"P.\",\"target\":{\"size\":\"" + size + "\",\"min\":" + min + ",\"max\":" + max + "}," + plan + "}]}");
            Assert.AreEqual(1, one("short", "verse", 20, 40).Prompts.Count);
            Assert.AreEqual(1, one("short", "short", 40, 60).Prompts.Count);
            Assert.AreEqual(0, one("short", "verse", 20, 50).Prompts.Count, "a verse is at most 40 words");
            Assert.AreEqual(0, one("short", "short", 20, 40).Prompts.Count, "other short pieces stay 40 to 60");
            Assert.AreEqual(0, one("opinion", "verse", 20, 40).Prompts.Count, "only a short prompt is a verse");
        }

        // ---------- coins ----------

        [Test]
        public void Coins_OnlyForTargetAndEveryBoxTicked()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            NotebookPiece piece = WritingRules.Start(nb, p, Day, Now);
            piece.Text = Words(30, 1);
            piece.Checks = 15;
            Assert.AreEqual(FinishOutcome.ShortOfTarget, WritingRules.Judge(nb, piece, p, Day));
            piece.Text = Words(45, 1);
            piece.Checks = 7;
            Assert.AreEqual(FinishOutcome.ChecksMissing, WritingRules.Judge(nb, piece, p, Day));
            piece.Checks = 15;
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, piece, p, Day, Now));
            Assert.AreEqual(WritingRules.ShortCoins, blob.Fans.Coins);
            Assert.AreEqual(WritingRules.ShortCoins, piece.Coins);
            Assert.IsTrue(piece.Done);
            Assert.AreEqual(Day, nb.Paid[p.Id]);
            Assert.IsFalse(WritingRules.CanReopen(piece), "a paid piece is kept as it is");

            NotebookPiece longer = Ready(nb, LongPrompt(), Words(130, 2));
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, longer, LongPrompt(), Day, Now));
            Assert.AreEqual(WritingRules.ShortCoins + WritingRules.LongCoins, blob.Fans.Coins);
        }

        [Test]
        public void Coins_ShortPieceFinishedEarlyCanReopenAndEarnLater()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            NotebookPiece piece = Ready(nb, p, Words(20, 3));
            Assert.AreEqual(FinishOutcome.ShortOfTarget, WritingRules.Finish(blob, nb, piece, p, Day, Now));
            Assert.AreEqual(0, blob.Fans.Coins);
            Assert.IsTrue(WritingRules.CanReopen(piece));
            piece.Done = false;
            piece.Text = Words(50, 3);
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, piece, p, Day, Now));
            Assert.AreEqual(WritingRules.ShortCoins, blob.Fans.Coins);
        }

        [Test]
        public void NoFarm_APromptPaysOncePerDayEvenAfterTearingOut()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, Ready(nb, p, Words(45, 10)), p, Day, Now));
            Assert.AreEqual(FinishOutcome.AlreadyPaidToday, WritingRules.Finish(blob, nb, Ready(nb, p, Words(45, 11)), p, Day, Now));
            Assert.AreEqual(WritingRules.ShortCoins, blob.Fans.Coins);
            NotebookPiece third = Ready(nb, p, Words(45, 12));
            Assert.IsTrue(WritingRules.TearOut(nb, nb.Pieces[0].Id));
            Assert.AreEqual(FinishOutcome.AlreadyPaidToday, WritingRules.Finish(blob, nb, third, p, Day, Now), "tearing a page out does not reset the day");
            Assert.AreEqual(WritingRules.ShortCoins, blob.Fans.Coins);
            NotebookPiece next = WritingRules.Start(nb, p, Day2, Now);
            next.Text = Words(45, 13); next.Checks = 15;
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, next, p, Day2, Now), "a new day pays again");
            Assert.AreEqual(2 * WritingRules.ShortCoins, blob.Fans.Coins);
            Assert.AreEqual(FinishOutcome.AlreadyPaidToday, WritingRules.Finish(blob, nb, next, p, Day2, Now), "finishing the same piece again pays nothing");
            Assert.AreEqual(2 * WritingRules.ShortCoins, blob.Fans.Coins);
        }

        [Test]
        public void NoRepeat_PastedOrLightlyChangedOldTextEarnsNothing()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            string old = Words(50, 20);
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, Ready(nb, ShortPrompt(), old), ShortPrompt(), Day, Now));
            WritingPrompt other = Prompt("wr.short.002", "short", 40, 60, 4);
            Assert.AreEqual(FinishOutcome.Repeat, WritingRules.Judge(nb, Ready(nb, other, old.ToUpperInvariant().Replace(" ", "   ")), other, Day), "same words, other case and spacing");
            Assert.AreEqual(FinishOutcome.Repeat, WritingRules.Judge(nb, Ready(nb, other, old + " and that is all I have to say."), other, Day), "old text plus a little");
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Judge(nb, Ready(nb, other, Words(50, 21)), other, Day), "new writing pays");
            Assert.IsTrue(WritingRules.IsRepeat("Riff ran off!", new[] { "riff ran off" }));
            Assert.IsFalse(WritingRules.IsRepeat("", new[] { "" }));
        }

        [Test]
        public void NoFiller_RepeatingWordsToReachTheTargetEarnsNothing()
        {
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            string filler = string.Concat(Enumerable.Repeat("I love my dog. ", 12));
            Assert.AreEqual(FinishOutcome.Repetitive, WritingRules.Judge(nb, Ready(nb, p, filler), p, Day));
            Assert.IsTrue(WritingRules.Repetitive("the the the the the the the the the the the the", 40));
            Assert.IsFalse(WritingRules.Repetitive(Words(45, 30), 40));
        }

        // ---------- caps ----------

        [Test]
        public void Cap_WarnsBeforeFullAndRefusesANewPageWhenFull()
        {
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            Assert.AreEqual(CapState.Ok, WritingRules.Cap(nb));
            for (int i = 0; i < WritingRules.MaxPieces * WritingRules.WarnShare; i++) WritingRules.Start(nb, p, Day, Now).Text = "short note " + i;
            Assert.AreEqual(CapState.Warn, WritingRules.Cap(nb));
            while (WritingRules.Cap(nb) != CapState.Full) Assert.IsNotNull(WritingRules.Start(nb, p, Day, Now));
            Assert.AreEqual(WritingRules.MaxPieces, nb.Pieces.Count);
            Assert.IsNull(WritingRules.Start(nb, p, Day, Now), "no page past the cap");
            Assert.IsTrue(WritingRules.TearOut(nb, nb.Pieces[0].Id));
            Assert.IsNotNull(WritingRules.Start(nb, p, Day, Now), "tearing a page out makes room");
        }

        [Test]
        public void Cap_TotalCharactersStayInsideTheLimit()
        {
            var nb = new NotebookData();
            WritingPrompt p = ShortPrompt();
            string full = new string('x', WritingRules.MaxPieceChars - 10) + " é\n";   // escapes count: é and the line break are 6 characters each in the save
            int started = 0;
            while (true)
            {
                NotebookPiece piece = WritingRules.Start(nb, p, Day, Now);
                if (piece == null) break;
                int stored = NotebookJson.StoredChars(nb);
                piece.Text = WritingRules.Clean(full, WritingRules.TextRoom(nb, piece, stored));
                started++;
                Assert.LessOrEqual(NotebookJson.StoredChars(nb), WritingRules.MaxTotalChars, "after page " + started);
            }
            Assert.Less(started, WritingRules.MaxPieces, "the character cap ends it before the page cap");
            var blob = SaveBlob.Defaults(Day);
            NotebookJson.ToSave(blob, nb);
            Assert.Less(SaveJson.ToText(blob).Length, SaveTransfer.MaxChars, "the save still exports");
        }

        [Test]
        public void Clean_CutsToTheCapAndDropsTabs()
        {
            Assert.AreEqual("a b", WritingRules.Clean("a\tb", 10));
            Assert.AreEqual("abc", WritingRules.Clean("abcdef", 3));
            Assert.AreEqual("a\nb", WritingRules.Clean("a\r\nb", 10));
            Assert.AreEqual("a", WritingRules.Clean("a🎸", 2), "never half an emoji");
        }

        // ---------- the save ----------

        [Test]
        public void Save_RoundTripKeepsEveryField()
        {
            var blob = SaveBlob.Defaults(Day);
            var nb = new NotebookData();
            NotebookPiece a = Ready(nb, ShortPrompt(), "Dear Sam,\nThe \"coffee\" shop was tiny. é " + Words(45, 40));
            a.Plan[0] = "sam"; a.Plan[2] = "the lights";
            Assert.AreEqual(FinishOutcome.Paid, WritingRules.Finish(blob, nb, a, ShortPrompt(), Day, Now));
            WritingRules.Star(a, "  loved the ending!  ", Day2);
            NotebookPiece b = WritingRules.Start(nb, LongPrompt(), Day, Now + 5);
            b.Text = "Work in progress";
            NotebookJson.ToSave(blob, nb);
            string text = SaveJson.ToText(blob);

            LoadResult r = SaveJson.Load(text, Day);
            Assert.IsFalse(r.Unreadable);
            NotebookData back = NotebookJson.FromSave(r.Blob);
            Assert.AreEqual(2, back.Pieces.Count);
            Assert.AreEqual(nb.Next, back.Next);
            Assert.AreEqual(Day, back.Paid["wr.short.001"]);
            NotebookPiece a2 = back.ById(a.Id);
            Assert.AreEqual(a.Text, a2.Text, "capitals, quotes, line breaks and accents kept");
            CollectionAssert.AreEqual(a.Plan, a2.Plan);
            Assert.AreEqual(a.Task, a2.Task); Assert.AreEqual(a.Title, a2.Title); Assert.AreEqual(a.Kind, a2.Kind); Assert.AreEqual(a.Day, a2.Day);
            Assert.IsTrue(a2.Done); Assert.AreEqual(15, a2.Checks); Assert.AreEqual(a.Words, a2.Words); Assert.AreEqual(a.Coins, a2.Coins);
            Assert.IsTrue(a2.Read); Assert.AreEqual("loved the ending!", a2.Note); Assert.AreEqual(Day2, a2.ReadDay);
            NotebookPiece b2 = back.ById(b.Id);
            Assert.IsFalse(b2.Done); Assert.IsFalse(b2.Read); Assert.AreEqual("Work in progress", b2.Text); Assert.AreEqual(Now + 5, b2.Updated);
            Assert.AreEqual(text, SaveJson.ToText(r.Blob), "loading and saving again changes nothing");
        }

        [Test]
        public void Save_OldSaveHasAnEmptyNotebookAndItsTextIsUnchanged()
        {
            var old = SaveBlob.Defaults(Day);
            old.Fans.Coins = 30;
            string text = SaveJson.ToText(old);
            LoadResult r = SaveJson.Load(text, Day);
            NotebookData nb = NotebookJson.FromSave(r.Blob);
            Assert.AreEqual(0, nb.Pieces.Count);
            Assert.AreEqual(1, nb.Next);
            NotebookJson.ToSave(r.Blob, nb);
            Assert.AreEqual(text, SaveJson.ToText(r.Blob), "an empty notebook writes nothing");
            Assert.AreEqual(SaveBlob.Version, r.Blob.V, "the save version is unchanged");
        }

        [Test]
        public void Save_OtherUnknownKeysSurviveAndAnEmptiedNotebookIsRemoved()
        {
            LoadResult r = SaveJson.Load("{\"v\":3,\"created\":\"" + Day + "\",\"future\":{\"x\":1}}", Day);
            var nb = new NotebookData();
            WritingRules.Start(nb, ShortPrompt(), Day, Now).Text = "hi";
            NotebookJson.ToSave(r.Blob, nb);
            StringAssert.Contains("\"notebook\"", SaveJson.ToText(r.Blob));
            StringAssert.Contains("\"future\"", SaveJson.ToText(r.Blob));
            nb = new NotebookData();
            NotebookJson.ToSave(r.Blob, nb);
            StringAssert.DoesNotContain("\"notebook\"", SaveJson.ToText(r.Blob));
            StringAssert.Contains("\"future\"", SaveJson.ToText(r.Blob));
        }

        [Test]
        public void Save_DamagedNotebookLoadsWhatItCan()
        {
            JsonValue v = StrictJson.Parse("{\"n\":\"x\",\"paid\":[1],\"p\":[1,{\"id\":0,\"task\":\"a\"},{\"id\":2},{\"id\":3,\"task\":\"wr.short.001\",\"chk\":999,\"text\":\"" + new string('a', WritingRules.MaxPieceChars + 600) + "\"},{\"id\":3,\"task\":\"dup\"}],\"later\":true}");
            NotebookData nb = NotebookJson.Read(v);
            Assert.AreEqual(1, nb.Pieces.Count);
            Assert.AreEqual(4, nb.Next);
            Assert.AreEqual(WritingRules.MaxPieceChars, nb.Pieces[0].Text.Length);
            Assert.AreEqual(999 & 31, nb.Pieces[0].Checks);
            Assert.IsNotNull(nb.Extra, "an unknown key inside is kept");
            Assert.AreEqual(0, NotebookJson.Read(null).Pieces.Count);
            Assert.AreEqual(0, NotebookJson.Read(JsonValue.Str("x")).Pieces.Count);
        }

        // ---------- the print page ----------

        [Test]
        public void PrintPage_EscapesHerTextAndHasNothingFromTheNetwork()
        {
            var nb = new NotebookData();
            NotebookPiece a = Ready(nb, ShortPrompt(), "I wrote <script>alert('x')</script> & \"more\"\nNew line.");
            a.Plan[0] = "<b>plan</b>";
            WritingRules.Star(a, "great <job>", Day2);
            string html = NotebookPage.Html(nb.Pieces, "songwriter's notebook");
            StringAssert.DoesNotContain("<script", html);
            StringAssert.Contains("&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt; &amp; &quot;more&quot;", html);
            StringAssert.Contains("&lt;b&gt;plan&lt;/b&gt;", html);
            StringAssert.Contains("great &lt;job&gt;", html);
            StringAssert.Contains("read by a grown-up on nov 29, 2026", html);
            StringAssert.Contains("default-src 'none'", html);
            StringAssert.DoesNotContain("://", html, "no address of any kind");
            StringAssert.DoesNotContain("src=", html);
        }

        [Test]
        public void PrintPage_MetaLineAndDates()
        {
            Assert.AreEqual("nov 28, 2026", NotebookPage.DateLabel("2026-11-28"));
            Assert.AreEqual("jan 5, 2027", NotebookPage.DateLabel("2027-01-05"));
            Assert.AreEqual("junk", NotebookPage.DateLabel("junk"));
            var p = new NotebookPiece { Kind = "opinion", Day = Day, Done = true, Words = 132, Coins = 25 };
            Assert.AreEqual("opinion - nov 28, 2026 - 132 words - 25 coins", NotebookPage.MetaLine(p));
            p = new NotebookPiece { Kind = "short", Day = Day, Text = "one two three" };
            Assert.AreEqual("short - nov 28, 2026 - 3 words - still writing", NotebookPage.MetaLine(p));
        }

        [Test]
        public void ParentStar_SavedWithAShortNoteAndCanBeTakenOff()
        {
            var p = new NotebookPiece();
            WritingRules.Star(p, new string('n', 300) + "\nmore", Day);
            Assert.IsTrue(p.Read);
            Assert.AreEqual(WritingRules.MaxNoteChars, p.Note.Length);
            Assert.AreEqual(Day, p.ReadDay);
            WritingRules.Unstar(p);
            Assert.IsFalse(p.Read);
            Assert.AreEqual("", p.Note);
        }
    }
}
