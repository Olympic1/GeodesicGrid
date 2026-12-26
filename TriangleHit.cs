using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid
{
    /// <summary>
    /// The result of a raycast: which triangle was hit, and where.
    /// </summary>
    public struct TriangleHit
    {
        /// <summary>
        /// The triangle that was hit.
        /// </summary>
        public Triangle Triangle { get; private set; }

        /// <summary>
        /// How far along the ray the hit is, in the grid's own coordinates. Negative if it is behind the start of the ray.
        /// </summary>
        public float Distance { get; private set; }

        /// <summary>
        /// Where in the triangle the hit is, as three weights that add up to 1.
        /// </summary>
        /// <remarks>
        /// x, y and z belong to the first, second and third cell of <see cref="GeodesicGrid.Triangle.GetVertices"/>.
        /// (1, 0, 0) is exactly at the first corner, (1/3, 1/3, 1/3) is in the middle.
        /// Use them to blend the values of the three cells smoothly.
        /// </remarks>
        public Vector3 BarycentricCoordinate { get; private set; }

        /// <summary>
        /// Creates a raycast result.
        /// </summary>
        public TriangleHit(Triangle triangle, float distance, Vector3 barycentricCoordinate)
            : this()
        {
            Triangle = triangle;
            Distance = distance;
            BarycentricCoordinate = barycentricCoordinate;
        }
    }
}
