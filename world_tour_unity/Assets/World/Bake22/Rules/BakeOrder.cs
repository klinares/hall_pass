using System.Collections.Generic;

namespace WorldTour.World.Bake22
{
    /// <summary>POL33: the free-bake card lists the pastries by the stars they need, not by their place in bakery.json. Off: <see cref="On"/> = false. Nothing is saved by place.</summary>
    public static class BakeOrder
    {
        public static bool On = true;

        public static List<BakeRecipe> ByStars(IEnumerable<BakeRecipe> recipes)
        {
            var list = new List<BakeRecipe>(recipes);
            if (!On) return list;
            // an insertion sort: recipes that need the same stars keep the file's order
            for (int i = 1; i < list.Count; i++)
            {
                BakeRecipe r = list[i];
                int need = BakeRules.StarsNeeded(r.Id), j = i - 1;
                while (j >= 0 && BakeRules.StarsNeeded(list[j].Id) > need) { list[j + 1] = list[j]; j--; }
                list[j + 1] = r;
            }
            return list;
        }
    }
}
