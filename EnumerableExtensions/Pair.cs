namespace GeodesicGrid.EnumerableExtensions
{
    /// <summary>
    /// Two values that belong together, for example the two ends of an edge.
    /// </summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    public readonly struct Pair<T>(T first, T second)
    {
        /// <summary>The first value.</summary>
        public T First { get; } = first;

        /// <summary>The second value.</summary>
        public T Second { get; } = second;
    }
}
