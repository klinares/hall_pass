namespace WorldTour.World.Gameplay
{
    /// <summary>ART-H: where the right button lands. The old seeds were small and nearly the same each visit (job number plus the round count since the page loaded), and System.Random
    /// with close seeds gives close first numbers: in the first cafe shift and the first Brasswick round of every visit the last three jobs always had the answer on the first button.
    /// This mixes the question's id with the round and job. Switch: Mixed = false gives back the old seeds. The order of a card's buttons only; no answer or choice changes.</summary>
    public static class AnswerOrder
    {
        public static bool Mixed = true;

        public static int Seed(string id, int salt, int plain)
        {
            if (!Mixed) return plain;
            unchecked
            {
                uint h = 2166136261u;
                if (id != null) foreach (char c in id) h = (h ^ c) * 16777619u;
                h = (h ^ (uint)salt) * 16777619u;
                h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
                return (int)(h & 0x7fffffffu);
            }
        }
    }
}
