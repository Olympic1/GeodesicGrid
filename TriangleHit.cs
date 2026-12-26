using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid
{
    /// <summary>
    /// The result of a raycast: which triangle was hit, and where.
    /// </summary>
    /// <param name="triangle">The triangle that was hit.</param>
    /// <param name="distance">How far along the ray the hit is.</param>
    /// <param name="barycentricCoordinate">Where in the triangle the hit is, as three weights that add up to 1.</param>
    public readonly struct TriangleHit(Triangle triangle, float distance, Vector3 barycentricCoordinate)
    {
        /// <summary>
        /// The triangle that was hit.
        /// </summary>
        public Triangle Triangle { get; } = triangle;

        /// <summary>
        /// How far along the ray the hit is, in the grid's own coordinates. Negative if it is behind the start of the ray.
        /// </summary>
        public float Distance { get; } = distance;

        /// <summary>
        /// Where in the triangle the hit is, as three weights that add up to 1.
        /// </summary>
        /// <remarks>
        /// x, y and z belong to the first, second and third cell of <see cref="GeodesicGrid.Triangle.GetVertices"/>.
        /// (1, 0, 0) is exactly at the first corner, (1/3, 1/3, 1/3) is in the middle.
        /// Use them to blend the values of the three cells smoothly.
        /// </remarks>
        public Vector3 BarycentricCoordinate { get; } = barycentricCoordinate;
    }
}