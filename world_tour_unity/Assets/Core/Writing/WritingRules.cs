using System;
using System.Collections.Generic;
using System.Text;
using WorldTour.Core.Progress;

namespace WorldTour.Core.Writing
{
    /// <summary>Why finishing a piece paid coins or not.</summary>
    public enum FinishOutcome
    {
        /// <summary>Target reached, every box ticked, new writing, first time today for this prompt: coins.</summary>
        Paid,
        /// <summary>Fewer words than the target's min.</summary>
        ShortOfTarget,
        /// <summary>Not every self-check box is ticked.</summary>
        ChecksMissing,
        /// <summary>The same words again and again to fill space.</summary>
        Repetitive,
        /// <summary>The same as (or mostly copied from) a piece she wrote before.</summary>
        Repeat,
        /// <summary>This prompt already paid today.</summary>
        AlreadyPaidToday,
    }

    /// <summary>Where the notebook stands against its size caps.</summary>
    public enum CapState { Ok, Warn, Full }

    /// <summary>
    /// Whether the text in her box can be saved as it is. 11D (advisor P1 17:50, "her writing must never be lost"): everything she has typed is
    /// always saved; at the hard cap the box takes no more characters (PageFull), and an edit that cannot be saved (PieceTooLong, NotebookFull)
    /// is not taken: the box goes back to the last saved text, so the box and the save never differ.
    /// </summary>
    public enum StoreCheck
    {
        Ok,
        /// <summary>Saved, but the piece is close to its character cap.</summary>
        Near,
        /// <summary>Not taken: longer than <see cref="WritingRules.MaxPieceChars"/>.</summary>
        PieceTooLong,
        /// <summary>Not taken: the whole notebook would pass <see cref="WritingRules.MaxTotalChars"/>.</summary>
        NotebookFull,
        /// <summary>Saved, and the piece is at its hard cap: the box takes no more characters.</summary>
        PageFull,
    }

    /// <summary>
    /// Phase 11C: the notebook's rules, plain C#. Writing is never graded: words are counted, coins are paid for reaching the target length with every
    /// self-check box ticked, a fixed amount per prompt per day (short 10, long 25), and never for a repeat of what she wrote before or for filler.
    /// Caps keep the whole save well inside the browser's 5 MB local storage (the save may be kept up to three times: the save, its backup and a
    /// rescue copy; 3 x 400,000 characters of UTF-16 is 2.4 MB at worst) and inside the export file limit (SaveTransfer.MaxChars, 1,000,000).
    /// </summary>
    public static class WritingRules
    {
        public const int ShortCoins = 10, LongCoins = 25;
        /// <summary>Most pages the notebook keeps.</summary>
        public const int MaxPieces = 150;
        /// <summary>
        /// Most characters in one piece, the hard cap: the box takes no more (a 200-word piece is about 1,100; 10,000 is about 1,700 words).
        /// 11D (advisor P1 17:50): was 2,400, past which her text was not saved; now everything up to here is saved.
        /// </summary>
        public const int MaxPieceChars = 10000;
        /// <summary>The 11C cap (2,400): pieces in older saves are at most this long.</summary>
        public const int OldPieceChars = 2400;
        /// <summary>What a typical full page takes in the save, for "pages left" (a piece of the old cap plus its fields).</summary>
        public const int TypicalPageChars = 2800;
        /// <summary>Most characters in one planning note and in a parent's note.</summary>
        public const int MaxPlanChars = 120, MaxNoteChars = 140;
        /// <summary>Most characters the whole notebook may take in the stored save (11D: was 250,000; raised with the piece cap).</summary>
        public const int MaxTotalChars = 400000;
        /// <summary>The warning starts at this share of either cap.</summary>
        public const double WarnShare = 0.9;
        /// <summary>Room kept free for the piece she is writing: a whole piece even if every character is stored as a six-character escape.</summary>
        public const int Reserve = 6 * MaxPieceChars + 600;
        /// <summary>A piece repeats an older one when this share of its five-word runs are in it.</summary>
        public const double RepeatShare = 0.6;
        public const int RunLength = 5;
        /// <summary>Filler: fewer different words than this share of the target's min, or fewer than half of its four-word runs different.</summary>
        public const double DistinctShare = 0.4;

        // ---------- words ----------

        /// <summary>Words as a reader counts them: runs of non-space characters that hold at least one letter or digit ("don't" and "well-known" are one word, "-" is none).</summary>
        public static int WordCount(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int n = 0; bool inWord = false, hasAlnum = false;
            foreach (char c in text)
            {
                if (char.IsWhiteSpace(c))
                {
                    if (inWord && hasAlnum) n++;
                    inWord = false; hasAlnum = false;
                    continue;
                }
                inWord = true;
                if (char.IsLetterOrDigit(c)) hasAlnum = true;
            }
            if (inWord && hasAlnum) n++;
            return n;
        }

        /// <summary>The words of a text for comparing: lowercase letters and digits only ("Don't!" is "dont").</summary>
        public static List<string> Tokens(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            var sb = new StringBuilder();
            foreach (char c0 in text)
            {
                if (char.IsWhiteSpace(c0)) { if (sb.Length > 0) { list.Add(sb.ToString()); sb.Length = 0; } continue; }
                char c = char.ToLowerInvariant(c0);
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            if (sb.Length > 0) list.Add(sb.ToString());
            return list;
        }

        /// <summary>The text with case, punctuation and spacing taken out, for an exact comparison.</summary>
        public static string Normalize(string text) { return string.Join(" ", Tokens(text)); }

        static HashSet<string> Runs(List<string> w, int k)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i + k <= w.Count; i++) set.Add(string.Join(" ", w.GetRange(i, k)));
            return set;
        }

        /// <summary>The share (0 to 1) of the text's five-word runs that also appear in <paramref name="earlier"/>.</summary>
        public static double Overlap(string text, string earlier)
        {
            List<string> a = Tokens(text), b = Tokens(earlier);
            if (a.Count < RunLength || b.Count < RunLength) return 0;
            HashSet<string> mine = Runs(a, RunLength), theirs = Runs(b, RunLength);
            if (mine.Count == 0) return 0;
            int n = 0;
            foreach (string r in mine) if (theirs.Contains(r)) n++;
            return (double)n / mine.Count;
        }

        /// <summary>True when the text is the same as one of <paramref name="earlier"/> once case, punctuation and spacing are taken out, or mostly copied from one.</summary>
        public static bool IsRepeat(string text, IEnumerable<string> earlier)
        {
            string norm = Normalize(text);
            if (norm.Length == 0) return false;
            foreach (string e in earlier)
            {
                if (string.IsNullOrEmpty(e)) continue;
                if (Normalize(e) == norm) return true;
                if (Overlap(text, e) >= RepeatShare) return true;
            }
            return false;
        }

        /// <summary>True for filler: too few different words for the target, or the same four-word run again and again.</summary>
        public static bool Repetitive(string text, int targetMin)
        {
            List<string> w = Tokens(text);
            if (w.Count == 0) return false;
            if (new HashSet<string>(w, StringComparer.Ordinal).Count < Math.Ceiling(targetMin * DistinctShare)) return true;
            if (w.Count >= 12)
            {
                int runs = w.Count - 3;
                if (Runs(w, 4).Count < runs * 0.5) return true;
            }
            return false;
        }

        // ---------- coins ----------

        public static int CoinsFor(WritingPrompt p) { return p != null && p.IsLong ? LongCoins : ShortCoins; }

        /// <summary>Every box of a list of <paramref name="count"/> items is ticked.</summary>
        public static bool AllTicked(int checks, int count) { int all = (1 << Math.Max(0, Math.Min(5, count))) - 1; return count > 0 && (checks & all) == all; }

        /// <summary>True when this prompt already paid on <paramref name="today"/>.</summary>
        public static bool PaidToday(NotebookData nb, string task, string today)
        {
            string day;
            return nb != null && task != null && nb.Paid.TryGetValue(task, out day) && day == today;
        }

        /// <summary>What finishing would give now, without changing anything.</summary>
        public static FinishOutcome Judge(NotebookData nb, NotebookPiece piece, WritingPrompt prompt, string today)
        {
            int min = prompt != null ? prompt.Min : WritingFile.ShortMin;
            int count = prompt != null ? prompt.Check.Count : 0;
            if (WordCount(piece.Text) < min) return FinishOutcome.ShortOfTarget;
            if (!AllTicked(piece.Checks, count)) return FinishOutcome.ChecksMissing;
            if (Repetitive(piece.Text, min)) return FinishOutcome.Repetitive;
            var earlier = new List<string>();
            foreach (NotebookPiece o in nb.Pieces) if (o != piece && o.Id != piece.Id) earlier.Add(o.Text);
            if (IsRepeat(piece.Text, earlier)) return FinishOutcome.Repeat;
            if (PaidToday(nb, piece.Task, today)) return FinishOutcome.AlreadyPaidToday;
            return FinishOutcome.Paid;
        }

        /// <summary>
        /// She presses finish: the piece is done (word count kept) and, when <see cref="Judge"/> says Paid, the coins go to the save, the piece and the
        /// prompt's paid day are recorded. Returns the outcome; coins paid are in piece.Coins. A piece that already earned coins never pays again.
        /// </summary>
        public static FinishOutcome Finish(SaveBlob blob, NotebookData nb, NotebookPiece piece, WritingPrompt prompt, string today, long nowMs)
        {
            FinishOutcome r = piece.Coins > 0 ? FinishOutcome.AlreadyPaidToday : Judge(nb, piece, prompt, today);
            piece.Done = true;
            piece.Words = WordCount(piece.Text);
            piece.Updated = nowMs;
            if (r == FinishOutcome.Paid)
            {
                int n = CoinsFor(prompt);
                piece.Coins = n;
                nb.Paid[piece.Task] = today;
                if (blob != null) blob.Fans.Coins += n;
            }
            return r;
        }

        /// <summary>A finished piece that earned nothing can be opened again to keep working (a paid one stays as it is).</summary>
        public static bool CanReopen(NotebookPiece p) { return p != null && p.Done && p.Coins == 0; }

        // ---------- pages ----------

        /// <summary>Where the notebook stands against the caps: Full means no new page can start (no room for one more whole piece).</summary>
        public static CapState Cap(NotebookData nb) { return Cap(nb, NotebookJson.StoredChars(nb)); }

        public static CapState Cap(NotebookData nb, int storedChars)
        {
            if (nb.Pieces.Count >= MaxPieces || storedChars > MaxTotalChars - Reserve) return CapState.Full;
            // the warning comes at 90 percent of the room new pages can use (the total less the reserve kept for the page she is writing)
            if (nb.Pieces.Count >= MaxPieces * WarnShare || storedChars >= (MaxTotalChars - Reserve) * WarnShare) return CapState.Warn;
            return CapState.Ok;
        }

        /// <summary>Pages left before the notebook is full (the smaller of the page cap and the room for whole pieces).</summary>
        public static int PagesLeft(NotebookData nb, int storedChars)
        {
            int byCount = MaxPieces - nb.Pieces.Count;
            int byChars = storedChars > MaxTotalChars - Reserve ? 0 : 1 + (MaxTotalChars - Reserve - storedChars) / TypicalPageChars;
            return Math.Max(0, Math.Min(byCount, byChars));
        }

        /// <summary>Starts a new page for a prompt, or returns null when the notebook is full.</summary>
        public static NotebookPiece Start(NotebookData nb, WritingPrompt prompt, string today, long nowMs)
        {
            if (prompt == null || Cap(nb) == CapState.Full) return null;
            var p = new NotebookPiece { Id = nb.Next++, Task = prompt.Id, Title = prompt.Title ?? "", Kind = prompt.Kind ?? "", Day = today, Updated = nowMs };
            nb.Pieces.Add(p);
            return p;
        }

        /// <summary>The newest unfinished page for this prompt, or null.</summary>
        public static NotebookPiece OpenPiece(NotebookData nb, string task)
        {
            for (int i = nb.Pieces.Count - 1; i >= 0; i--) if (nb.Pieces[i].Task == task && !nb.Pieces[i].Done) return nb.Pieces[i];
            return null;
        }

        /// <summary>The most characters this piece may hold now: the piece cap, or less when the notebook is nearly out of room.</summary>
        public static int TextRoom(NotebookData nb, NotebookPiece piece, int storedChars)
        {
            int others = storedChars - NotebookJson.StoredChars(piece);
            int room = MaxTotalChars - others - 600;
            return Math.Max(piece.Text.Length, Math.Min(MaxPieceChars, room));
        }

        /// <summary>True when the notebook with this piece holding <paramref name="text"/> still fits the total cap (an edit that does not fit is refused).</summary>
        public static bool Fits(NotebookData nb, NotebookPiece piece, string text, int storedChars)
        {
            string was = piece.Text;
            int before = NotebookJson.StoredChars(piece);
            piece.Text = text ?? "";
            int after = NotebookJson.StoredChars(piece);
            piece.Text = was;
            return after <= before || storedChars - before + after <= MaxTotalChars;
        }

        /// <summary>Text as stored: cut to the cap (never mid surrogate pair), tabs turned into spaces.</summary>
        public static string Clean(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string t = text.Replace('\t', ' ').Replace("\r\n", "\n").Replace('\r', '\n');
            if (t.Length > max) { int n = max; if (n > 0 && char.IsHighSurrogate(t[n - 1])) n--; t = t.Substring(0, n); }
            return t;
        }

        /// <summary>Her writing as stored: tabs become spaces and Windows line breaks become plain ones. Never cut (the caps are checked by <see cref="CanStore"/>).</summary>
        public static string Tidy(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace('\t', ' ').Replace("\r\n", "\n").Replace('\r', '\n');
        }

        /// <summary>The share of the piece cap at which the warning starts.</summary>
        public const double NearShare = 0.9;

        /// <summary>Whether <paramref name="text"/> can be saved as this piece's text now (<paramref name="storedChars"/> is the notebook's stored size with the piece as it is saved).</summary>
        public static StoreCheck CanStore(NotebookData nb, NotebookPiece piece, string text, int storedChars)
        {
            string t = text ?? "";
            if (t.Length > MaxPieceChars) return StoreCheck.PieceTooLong;
            if (!Fits(nb, piece, t, storedChars)) return StoreCheck.NotebookFull;
            if (t.Length >= MaxPieceChars) return StoreCheck.PageFull;
            return t.Length >= MaxPieceChars * NearShare ? StoreCheck.Near : StoreCheck.Ok;
        }

        /// <summary>11D: the line at the hard cap (advisor P1 17:50).</summary>
        public const string PageFullLine = "this page is full. finish it and start a new page.";

        /// <summary>The line under the box for a store check (lowercase, 12 words or fewer), or "" when there is nothing to say.</summary>
        public static string StoreLine(StoreCheck c, int length)
        {
            switch (c)
            {
                case StoreCheck.Near: return "almost at the page limit: " + Math.Max(0, MaxPieceChars - length) + " characters left.";
                case StoreCheck.PieceTooLong:
                case StoreCheck.PageFull: return PageFullLine;
                case StoreCheck.NotebookFull: return "your notebook is full. print it, then tear out pages.";
                default: return "";
            }
        }

        /// <summary>A parent marks a piece read, with an optional short note (cut to <see cref="MaxNoteChars"/>).</summary>
        public static void Star(NotebookPiece p, string note, string today)
        {
            if (p == null) return;
            p.Read = true;
            p.Note = Clean((note ?? "").Trim(), MaxNoteChars).Replace('\n', ' ');
            p.ReadDay = today ?? "";
        }

        /// <summary>Takes the star off again.</summary>
        public static void Unstar(NotebookPiece p) { if (p != null) { p.Read = false; p.Note = ""; p.ReadDay = ""; } }

        /// <summary>Tears a page out (she confirmed). The prompt's paid day stays, so tearing out never makes a prompt pay twice in a day.</summary>
        public static bool TearOut(NotebookData nb, int id)
        {
            NotebookPiece p = nb.ById(id);
            return p != null && nb.Pieces.Remove(p);
        }

        /// <summary>One line on the goal: "34 of 40 words" until the min, then "44 words. target reached!".</summary>
        public static string CountLine(int words, WritingPrompt p)
        {
            int min = p != null ? p.Min : WritingFile.ShortMin, max = p != null ? p.Max : WritingFile.ShortMax;
            if (words < min) return words + " of " + min + " words";
            if (words <= max) return words + " words. target reached!";
            return words + " words. great, that is plenty!";   // the max is a guide, never a wall: she may keep writing
        }

        /// <summary>The line she sees after finish (12 words or fewer, lowercase).</summary>
        public static string FinishLine(FinishOutcome r, int coins, WritingPrompt p)
        {
            switch (r)
            {
                case FinishOutcome.Paid: return "finished! you earned " + coins + " coins.";
                case FinishOutcome.ShortOfTarget: return "saved! coins come at " + (p != null ? p.Min : WritingFile.ShortMin) + " words.";
                case FinishOutcome.ChecksMissing: return "saved! tick every self-check box to earn coins.";
                case FinishOutcome.Repetitive: return "saved! try more different words next time.";
                case FinishOutcome.Repeat: return "saved! this one matches older writing, so no coins.";
                default: return "saved! this prompt already paid today.";
            }
        }
    }
}
