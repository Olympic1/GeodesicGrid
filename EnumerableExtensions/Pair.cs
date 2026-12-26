namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Two values that belong together, for example the two ends of an edge.
    /// </summary>
    public struct Pair<T>
    {
        /// <summary>The first value.</summary>
        public T First { get; private set; }

        /// <summary>The second value.</summary>
        public T Second { get; private set; }

        /// <summary>
        /// Creates a pair.
        /// </summary>
        public Pair(T first, T second)
            : this()
        {
            First = first;
            Second = second;
        }
    }
}
