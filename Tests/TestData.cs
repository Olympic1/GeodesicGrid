using System;
using System.Collections.Generic;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// Input that several tests need.
    /// </summary>
    internal static class TestData
    {
        /// <summary>
        /// Enumerates directions spread at random over the sphere, all with length 1.
        /// </summary>
        /// <param name="count">How many directions.</param>
        /// <param name="seed">The start of the random sequence. The same seed always gives the same directions,
        /// so a test that fails, fails again the next time.</param>
        public static IEnumerable<Vector3> Directions(int count, int seed)
        {
            Random random = new(seed);

            for (int i = 0; i < count; i++)
            {
                // Every height has the same chance: that spreads the points evenly over the sphere.
                double y = random.NextDouble() * 2 - 1;
                double angle = random.NextDouble() * 2 * Math.PI;
                double radius = Math.Sqrt(1 - y * y);

                yield return new Vector3((float)(radius * Math.Cos(angle)), (float)y, (float)(radius * Math.Sin(angle)));
            }
        }

        /// <summary>
        /// A bumpy surface: every cell has a different height, up to 5% above or below the radius.
        /// </summary>
        /// <param name="radius">The average distance from the center to the surface.</param>
        /// <param name="level">The level of the grid.</param>
        public static CellMap<float> BumpyHeights(float radius, int level)
        {
            return new CellMap<float>(level, cell => radius * (1 + 0.05f * (float)Math.Sin(cell.Index * 12.9898)));
        }
    }
}