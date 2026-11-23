using System.Collections.Generic;

namespace Autobattler
{
    /// <summary>
    /// The sizes the options screen offers: the screen's modes with every refresh rate of a size folded into one entry,
    /// smallest first. The current size is always in the list, so it can always be shown as selected.
    /// </summary>
    public sealed class ResolutionList
    {
        private readonly List<ScreenSize> sizes = new List<ScreenSize>();

        /// <param name="available">The sizes the screen reports (repeats and invalid sizes are dropped).</param>
        /// <param name="current">The size in use; it is added when the screen does not report it (a window dragged to an odd size).</param>
        public ResolutionList(IEnumerable<ScreenSize> available, ScreenSize current)
        {
            foreach (ScreenSize size in available)
            {
                AddOnce(size);
            }

            AddOnce(current);
            sizes.Sort(Compare);
        }

        public int Count => sizes.Count;

        public ScreenSize this[int index] => sizes[index];

        /// <summary>The position of this size in the list, or -1 when it is not there.</summary>
        public int IndexOf(ScreenSize size)
        {
            return sizes.IndexOf(size);
        }

        private void AddOnce(ScreenSize size)
        {
            if (size.IsValid && !sizes.Contains(size))
            {
                sizes.Add(size);
            }
        }

        private static int Compare(ScreenSize a, ScreenSize b)
        {
            int byWidth = a.Width.CompareTo(b.Width);
            return byWidth != 0 ? byWidth : a.Height.CompareTo(b.Height);
        }
    }
}
