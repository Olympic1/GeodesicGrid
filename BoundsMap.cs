using System;
using System.Linq;
using Vector3 = UnityEngine.Vector3;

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
        /// <summary>
        /// The lowest surface per triangle: first the level, then the number of the triangle.
        /// </summary>
        private readonly float[][] _minVals;

        /// <summary>
        /// The highest surface per triangle: first the level, then the number of the triangle.
        /// </summary>
        private readonly float[][] _maxVals;

        /// <summary>
        /// Calculates the lowest and highest surface of all triangles, from level 0 up to the given level.
        /// </summary>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.</param>
        /// <param name="level">The finest level to calculate: the level at which you do raycasts.</param>
        public BoundsMap(Func<Cell, float> heightAt, int level)
        {
            _minVals = new float[level + 1][];
            _maxVals = new float[level + 1][];

            for (int i = 0; i <= level; i++)
            {
                uint count = Triangle.CountAtLevel(i);
                _minVals[i] = new float[count];
                _maxVals[i] = new float[count];
            }

            float[] mins = _minVals[level];
            float[] maxs = _maxVals[level];

            // The finest level: calculate it from the heights of the cells.
            foreach (Triangle triangle in Triangle.AtLevel(level))
            {
                // A flat triangle is never further from the center than its highest corner.
                maxs[triangle.Index] = triangle.GetVertices(level).Max(heightAt);

                // But it can be closer than its lowest corner: a flat triangle cuts through the round sphere, like a straight
                // line between two points on a circle. No point of the triangle is closer than the endless flat plane it
                // lies in, so use the distance to that plane. The factor makes up for rounding errors.
                Vector3[] corners = triangle.GetVertices(level)
                    .Select(c => c.Position * heightAt(c))
                    .ToArray();

                Vector3 normal = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized;
                mins[triangle.Index] = Math.Abs(Vector3.Dot(normal, corners[0])) * 0.9999f;
            }

            // The coarser levels, from fine to coarse: the lowest and highest of the four children.
            for (int i = level - 1; i >= 0; i--)
            {
                float[] childMins = mins;
                float[] childMaxs = maxs;
                mins = _minVals[i];
                maxs = _maxVals[i];

                foreach (Triangle triangle in Triangle.AtLevel(i))
                {
                    float min = float.PositiveInfinity;
                    float max = 0f;

                    foreach (Triangle child in triangle.GetChildren(i + 1))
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
        /// A lower limit for the surface in a triangle at the given level, as a distance from the center of the grid.
        /// The surface is never lower than this, but its real lowest point can be a bit higher.
        /// </summary>
        public float GetMin(Triangle triangle, int level)
        {
            return _minVals[level][triangle.Index];
        }

        /// <summary>
        /// The highest surface in a triangle at the given level, as a distance from the center of the grid.
        /// </summary>
        public float GetMax(Triangle triangle, int level)
        {
            return _maxVals[level][triangle.Index];
        }
    }
}