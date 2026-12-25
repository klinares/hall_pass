namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKES31: the four later bakes, each with its own switch (off: not offered, not ordered, not listed as locked; a saved one still shows in the case and window).
    /// </summary>
    public static class BakeLater
    {
        public static bool Eclair = true, Macaron = true, Madeleine = true, DogBiscuit = true;
        /// <summary>The one customer who may order a dog biscuit (her line: her dog is waiting outside).</summary>
        public const string DogOwnerId = "c10";

        public static bool On(string id)
        {
            switch (id)
            {
                case "eclair": return Eclair;
                case "macaron": return Macaron;
                case "madeleine": return Madeleine;
                case "dog_biscuit": return DogBiscuit;
                default: return false;
            }
        }

        /// <summary>How much of a window place a piece fills: the little ones are not blown up to a loaf's width.</summary>
        public static float WindowShare(string id) { return id == "macaron" ? 0.72f : id == "madeleine" || id == "dog_biscuit" ? 0.82f : 1f; }

        /// <summary>Dog biscuits are for dogs only: their order comes from the customer with a dog, never from one who asks for a treat for a person.</summary>
        public static BakeCustomer Customer(BakeData d, BakeRecipe r, BakeCustomer picked)
        {
            if (r == null || r.Id != "dog_biscuit" || d == null) return picked;
            foreach (BakeCustomer c in d.Customers) if (c.Id == DogOwnerId) return c;
            return null;   // no such customer in the file: an order slip with no words of a person
        }
    }
}
