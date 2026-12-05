using System;
using System.Collections.Generic;
using System.Globalization;
using WorldTour.Core.Progress;
using WorldTour.Core.Shows;

namespace WorldTour.Core.Subjects
{
    /// <summary>
    /// Phase 11B: deals one subject's questions for a round or a show. Only units switched on in subjects_config.json that have items play.
    /// Each draw takes the unit drawn least so far this round (ties at random), then a question of that unit at her level for it; when the
    /// level has none left it takes the nearest level (lower first). A question is not repeated in the same round until the unit runs out.
    /// </summary>
    public sealed class SubjectDeck
    {
        public readonly SubjectBank Bank;
        public readonly SubjectsConfig Config;
        public readonly LevelPolicy Policy;
        /// <summary>12X.3: the season is on, so <see cref="DrawSeasonal"/> may deal a seasonal question. Set by the creator (Core cannot see the season); off, no seasonal question is ever dealt.</summary>
        public bool SeasonOn;
        readonly SaveBlob _save;
        readonly Func<double> _random;
        readonly List<SubjectUnit> _units = new List<SubjectUnit>();
        readonly Dictionary<string, int> _drawn = new Dictionary<string, int>();
        readonly HashSet<string> _used = new HashSet<string>();

        /// <summary>Tests and shots only: the kinds to ask in turn (null = any kind).</summary>
        public List<SubjectKind> KindPlan;
        int _draws;

        public SubjectDeck(SubjectBank bank, SubjectsConfig config, SaveBlob save, Func<double> random)
        {
            Bank = bank;
            Config = config ?? SubjectsConfig.Defaults();
            _save = save;
            _random = random ?? new Random().NextDouble;
            Policy = SubjectRules.Policy(Config, bank != null ? bank.Subject : SubjectFiles.Science);
            if (bank == null) return;
            foreach (SubjectUnit u in bank.Units)
            {
                if (!Config.UnitOn(bank.Subject, u.Id)) continue;
                if (bank.Items.Exists(q => q.Unit == u.Id && !q.IsSeasonal)) _units.Add(u);
            }
        }

        public string Subject { get { return Bank != null ? Bank.Subject : null; } }
        /// <summary>At least one unit is on and has a question.</summary>
        public bool Available { get { return _units.Count > 0; } }
        public IReadOnlyList<SubjectUnit> Units { get { return _units; } }

        /// <summary>The level a unit plays at now.</summary>
        public int LevelOf(string unit) { return _save != null ? SubjectRules.LevelOf(_save, Subject, unit, Policy) : Policy.Start; }

        /// <summary>The save's record for a unit (made at the start level when new). Null without a save.</summary>
        public SkillRecord RecordFor(string unit)
        {
            return _save != null ? ProgressRules.SkillForShow(_save, SubjectRules.SkillKey(Subject, unit), Policy) : null;
        }

        /// <summary>12X.3: the season is on and some seasonal question of an open unit is at her level or one away, so a slot asking for one gets one.</summary>
        public bool SeasonalAvailable
        {
            get
            {
                if (!SeasonOn || !Available) return false;
                foreach (SubjectQuestion q in Bank.Items)
                    if (q.IsSeasonal && _units.Exists(u => u.Id == q.Unit) && Math.Abs(q.Level - LevelOf(q.Unit)) <= 1) return true;
                return false;
            }
        }

        /// <summary>The next question, or null when nothing is available.</summary>
        public SubjectQuestion Draw()
        {
            if (!Available) return null;
            // a kind plan (tests and shots only) asks for the kinds in turn, from units that have that kind
            SubjectKind? want = KindPlan != null && KindPlan.Count > 0 ? KindPlan[_draws % KindPlan.Count] : (SubjectKind?)null;
            _draws++;
            List<SubjectUnit> units = want == null ? _units : _units.FindAll(u => Bank.Items.Exists(q => q.Unit == u.Id && !q.IsSeasonal && q.Kind == want.Value));
            if (units.Count == 0) { units = _units; want = null; }
            int least = int.MaxValue;
            foreach (SubjectUnit u in units) least = Math.Min(least, Drawn(u.Id));
            var pool = units.FindAll(u => Drawn(u.Id) == least);
            SubjectUnit unit = pool[Pick(pool.Count)];
            _drawn[unit.Id] = Drawn(unit.Id) + 1;

            List<SubjectQuestion> all = Bank.Items.FindAll(q => q.Unit == unit.Id && !q.IsSeasonal && (want == null || q.Kind == want.Value));
            List<SubjectQuestion> fresh = all.FindAll(q => !_used.Contains(q.Id));
            if (fresh.Count == 0) { foreach (SubjectQuestion q in all) _used.Remove(q.Id); fresh = all; }
            int level = LevelOf(unit.Id);
            // the nearest level that has a question: the level itself, then one lower, one higher, two lower ...
            for (int d = 0; d <= SubjectsConfig.HighestLevel; d++)
            {
                foreach (int lv in new[] { level - d, level + d })
                {
                    if (d == 0 && lv != level) continue;
                    List<SubjectQuestion> at = fresh.FindAll(q => q.Level == lv);
                    if (at.Count == 0) continue;
                    SubjectQuestion pick = at[Pick(at.Count)];
                    _used.Add(pick.Id);
                    return pick;
                }
            }
            SubjectQuestion any = fresh[Pick(fresh.Count)];
            _used.Add(any.Id);
            return any;
        }

        /// <summary>
        /// 12X.3: a seasonal question at her level for its unit or one level away (the nearest, at random among ties), not repeated until the seasonal ones run out.
        /// Null with the season off, or when no seasonal question of an open unit is within one level: the caller then deals a normal question.
        /// </summary>
        public SubjectQuestion DrawSeasonal()
        {
            if (!SeasonOn || !Available) return null;
            List<SubjectQuestion> all = Bank.Items.FindAll(q => q.IsSeasonal && _units.Exists(u => u.Id == q.Unit) && Math.Abs(q.Level - LevelOf(q.Unit)) <= 1);
            if (all.Count == 0) return null;
            List<SubjectQuestion> fresh = all.FindAll(q => !_used.Contains(q.Id));
            if (fresh.Count == 0) { foreach (SubjectQuestion q in all) _used.Remove(q.Id); fresh = all; }
            // 12X.3 (lead): under a kind plan (tests and shots) prefer a seasonal question of the kind this slot asks for; any seasonal one if none fits
            SubjectKind? want = KindPlan != null && KindPlan.Count > 0 ? KindPlan[_draws % KindPlan.Count] : (SubjectKind?)null;
            if (want != null) { List<SubjectQuestion> ofKind = fresh.FindAll(q => q.Kind == want.Value); if (ofKind.Count > 0) fresh = ofKind; }
            int best = int.MaxValue;
            foreach (SubjectQuestion q in fresh) best = Math.Min(best, Math.Abs(q.Level - LevelOf(q.Unit)));
            List<SubjectQuestion> pool = fresh.FindAll(q => Math.Abs(q.Level - LevelOf(q.Unit)) == best);
            SubjectQuestion pick = pool[Pick(pool.Count)];
            _used.Add(pick.Id);
            _drawn[pick.Unit] = Drawn(pick.Unit) + 1;
            _draws++;
            return pick;
        }

        int Drawn(string unit) { int n; return _drawn.TryGetValue(unit, out n) ? n : 0; }

        int Pick(int n)
        {
            int i = (int)Math.Floor(_random() * n);
            return Math.Max(0, Math.Min(n - 1, i));
        }

        /// <summary>A fresh song slot for this deck: it draws its question when the show starts it.</summary>
        public SubjectItem NewItem(long seed) { return new SubjectItem(this, seed); }

        /// <summary>12X.3: a slot that deals a seasonal question when it starts (when the season is on and one fits), else a normal one.</summary>
        public SubjectItem NewItem(long seed, bool seasonal) { return new SubjectItem(this, seed) { Seasonal = seasonal }; }
    }

    /// <summary>
    /// Phase 11B: one science or social studies song. Fresh, it has no question; when the show starts it (<see cref="Prepare"/>) it draws one at
    /// her level for its unit from the deck. A bonus replay or the encore reuses the same object, so the same question.
    /// </summary>
    public sealed class SubjectItem : ShowItem, IOwnSkillItem
    {
        public readonly string Subject;
        public readonly long Seed;
        readonly SubjectDeck _deck;
        /// <summary>12X.3: this slot asks for a seasonal question (<see cref="SubjectDeck.DrawSeasonal"/>) when it starts.</summary>
        public bool Seasonal;

        public SubjectQuestion Question { get; private set; }
        public SkillRecord Record { get; private set; }
        public LevelPolicy Policy { get; private set; }

        public SubjectItem(SubjectDeck deck, long seed)
        {
            _deck = deck;
            Subject = deck != null ? deck.Subject : null;
            Seed = seed;
            Policy = deck != null ? deck.Policy : null;
        }

        /// <summary>A song with a fixed question (tests, or a review). <paramref name="record"/> null = the answer moves no level.</summary>
        public SubjectItem(SubjectQuestion question, SkillRecord record, LevelPolicy policy)
        {
            Question = question;
            Subject = question != null ? question.Subject : null;
            Record = record;
            Policy = policy;
        }

        public void Prepare()
        {
            if (Question == null && _deck != null) Question = (Seasonal ? _deck.DrawSeasonal() : null) ?? _deck.Draw();
            if (Record == null && Question != null && _deck != null) Record = _deck.RecordFor(Question.Unit);
        }

        public int Level { get { return Question != null ? Question.Level : 0; } }

        public override string Kid { get { return Question != null ? Question.Id : "subj:" + Subject + ":" + Seed.ToString(CultureInfo.InvariantCulture); } }

        /// <summary>The setlist line on the ticket: "science: gravity".</summary>
        public override string Label
        {
            get
            {
                string unit = Question != null ? Question.Unit : "";
                SubjectUnit u = _deck != null && _deck.Bank != null && Question != null ? _deck.Bank.Unit(Question.Unit) : null;
                return SubjectRules.SubjectName(Subject) + (Question != null ? ": " + (u != null ? u.Name : unit) : "");
            }
        }

        public override string ToString() { return Kid; }
    }

    /// <summary>
    /// Phase 11B: how many of a show's songs are science and social studies (subjects_config.json SHOW_MIX). Each subject's share is its weight over
    /// the four weights; its count is n times the share, the fraction rounded up by chance (10 of 100 in a 10-song show is exactly 1; in a 4-song gig a
    /// 40 percent chance of 1). The first song always stays the show's own, and at least one song does. A subject that is off or has no questions plays none.
    /// </summary>
    public static class SubjectMix
    {
        /// <summary>One entry per song: null = the show's own song, or the subject of a subject song.</summary>
        public static string[] Plan(int n, SubjectsConfig c, ICollection<string> available, Func<double> random)
        {
            var plan = new string[Math.Max(0, n)];
            if (n < 2 || available == null || available.Count == 0) return plan;
            c = c ?? SubjectsConfig.Defaults();
            int total = 0;
            foreach (string k in SubjectsConfig.MixKeys) total += c.Mix(k);
            if (total <= 0) return plan;
            var open = new List<int>();
            for (int i = 1; i < n; i++) open.Add(i);
            foreach (string s in SubjectFiles.Subjects)
            {
                if (!available.Contains(s) || c.Mix(s) <= 0) continue;
                double want = (double)n * c.Mix(s) / total;
                int count = (int)Math.Floor(want);
                if (random() < want - count) count++;
                for (int j = 0; j < count && open.Count > 0; j++)
                {
                    int at = (int)Math.Floor(random() * open.Count);
                    at = Math.Max(0, Math.Min(open.Count - 1, at));
                    plan[open[at]] = s;
                    open.RemoveAt(at);
                }
            }
            return plan;
        }
    }
}
