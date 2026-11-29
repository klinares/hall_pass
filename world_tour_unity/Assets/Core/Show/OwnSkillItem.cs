namespace WorldTour.Core.Shows
{
    /// <summary>
    /// Phase 11B: a show item that keeps its own level record instead of the show's (a science or social studies question mixed into a math or
    /// spelling show, or played at the lab and the library: each unit of each subject has its own level). The engine calls <see cref="Prepare"/>
    /// when the song starts (the item picks its question at her level then, as a fresh math problem takes her level when it is played), and records
    /// the answer on <see cref="Record"/> with <see cref="Policy"/>, never on the show's skill. Fans, coins, streak, hints and re-inserts are the show's, as for any song.
    /// </summary>
    public interface IOwnSkillItem
    {
        /// <summary>Called by the engine each time the song starts (a bonus replay calls it again; the item keeps what it picked).</summary>
        void Prepare();
        /// <summary>The record this item's answer moves (null = the show's own record).</summary>
        SkillRecord Record { get; }
        LevelPolicy Policy { get; }
        /// <summary>The level the item is played at (for the show's CurrentLevel).</summary>
        int Level { get; }
    }
}
