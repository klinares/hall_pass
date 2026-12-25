using System.Collections.Generic;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: what stands in the glass case, oldest first. An entry's index is its place, so there is never a gap: when the case is full the oldest leaves and the rest move up,
    /// and the pieces an order takes are the newest, at the end.
    /// </summary>
    public sealed class BakeCase<T>
    {
        public readonly List<T> Items = new List<T>();

        /// <summary>Adds one; returns true and the one that had to make room when all <paramref name="places"/> were taken.</summary>
        public bool Add(T item, int places, out T left)
        {
            left = default(T);
            Items.Add(item);
            if (Items.Count <= places || Items.Count == 0) return false;
            left = Items[0]; Items.RemoveAt(0);
            return true;
        }

        /// <summary>Takes the newest <paramref name="n"/> (an order handed over).</summary>
        public List<T> Take(int n)
        {
            n = n < 0 ? 0 : n > Items.Count ? Items.Count : n;
            var taken = Items.GetRange(Items.Count - n, n);
            Items.RemoveRange(Items.Count - n, n);
            return taken;
        }
    }
}
