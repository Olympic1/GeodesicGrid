using GeodesicGrid.EnumerableExtensions;
using System;
using System.Linq;
using Mathf = UnityEngine.Mathf;

namespace GeodesicGrid
{
    /// <summary>
    /// Remembers the lowest and highest surface in every triangle, at every level. This makes raycasts fast.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A large triangle covers many small ones. If a ray passes above the highest point of the large one, none of the small
    /// ones can be hit, and <see cref="Triangle.Raycast(UnityEngine.Ray, int, BoundsMap, Func{Cell, float}, UnityEngine.Transform)"/>
    /// skips them all at once.
    /// </para>
    /// <para>
    /// All heights are distances from the center of the grid. They are stored: make a new BoundsMap if the surface changes.
    /// </para>
    /// </remarks>
    public class BoundsMap
    {
        // [level][number of the triangle]
        private readonly float[][] minVals;
        private readonly float[][] maxVals;

        /// <summary>
        /// Calculates the lowest and highest surface of all triangles, from level 0 up to the given level.
        /// </summary>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.</param>
        /// <param name="level">The finest level to calculate: the level at which you do raycasts.</param>
        public BoundsMap(Func<Cell, float> heightAt, int level)
        {
            minVals = new float[level + 1][];
            maxVals = new float[level + 1][];

            for (var i = 0; i <= level; i++)
            {
                var count = Triangle.CountAtLevel(i);
                minVals[i] = new float[count];
                maxVals[i] = new float[count];
            }

            var mins = minVals[level];
            var maxs = maxVals[level];

            // The finest level: calculate it from the heights of the cells.
            foreach (var triangle in Triangle.AtLevel(level))
            {
                // A flat triangle is never further from the center than its highest corner.
                maxs[triangle.Index] = triangle.GetVertices(level).Max(heightAt);

                // But it can be closer than its lowest corner: a flat triangle cuts through the round sphere, like a straight
                // line between two points on a circle. So also look at the middle of each edge: (first + second) / 2.
                // It is an estimate: the middle of the triangle itself can be a tiny bit closer still.
                var min = Mathf.Sqrt(triangle.GetVertices(level)
                    .EdgesCircular()
                    .Min(e => (e.First.Position * heightAt(e.First) + e.Second.Position * heightAt(e.Second)).sqrMagnitude)) / 2;

                mins[triangle.Index] = Math.Min(min, triangle.GetVertices(level).Min(heightAt));
            }

            // The coarser levels, from fine to coarse: the lowest and highest of the four children.
            for (int i = level - 1; i >= 0; i--)
            {
                var childMins = mins;
                var childMaxs = maxs;
                mins = minVals[i];
                maxs = maxVals[i];

                foreach (var triangle in Triangle.AtLevel(i))
                {
                    var min = float.PositiveInfinity;
                    var max = 0f;

                    foreach (var child in triangle.GetChildren(i + 1))
                    {
                        min = Math.Min(min, childMins[child.Index]);
                        max = Math.Max(max, childMaxs[child.Index]);
                    }

                    mins[triangle.Index] = min;
                    maxs[triangle.Index] = max;
                }
            }
        }

        /// <summary>
        /// The lowest surface in a triangle at the given level, as a distance from the center of the grid (an estimate).
        /// </summary>
        public float GetMin(Triangle triangle, int level)
        {
            return minVals[level][triangle.Index];
        }

        /// <summary>
        /// The highest surface in a triangle at the given level, as a distance from the center of the grid.
        /// </summary>
        public float GetMax(Triangle triangle, int level)
        {
            return maxVals[level][triangle.Index];
        }
    }
}
