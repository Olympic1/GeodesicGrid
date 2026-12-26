using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid.EnumerableExtensions;
using Ray = UnityEngine.Ray;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// The raycast as it was before December 2026 (commit 37f49f5), when it still used lists and LINQ.
    /// </summary>
    /// <remarks>
    /// Only here for <see cref="PerformanceTests"/> to compare with. Do not improve it: then there is nothing to compare.
    /// </remarks>
    internal static class OldRaycast
    {
        /// <summary>
        /// The old version of <see cref="Triangle.Raycast(Ray, int, BoundsMap, Func{Cell, float}, UnityEngine.Transform)"/>.
        /// </summary>
        public static TriangleHit? Raycast(Ray ray, int level, BoundsMap bounds, Func<Cell, float> heightAt)
        {
            // How close the ray (made endless in both directions) gets to the center of the grid.
            float closest = (ray.origin - Vector3.Dot(ray.origin, ray.direction) * ray.direction).magnitude;
            List<Triangle> candidates = [.. Triangle.AtLevel(0)];

            for (int i = 0; i < level; i++)
            {
                List<Triangle> triangles = candidates;
                candidates = [];

                foreach (Triangle triangle in triangles)
                {
                    // Quick check: even the highest point of this triangle is lower than the ray ever gets.
                    float max = bounds.GetMax(triangle, i);

                    if (max < closest)
                    {
                        continue;
                    }

                    if (IntersectsCell(ray, triangle, i, bounds.GetMin(triangle, i), max))
                    {
                        candidates.AddRange(triangle.GetChildren(i + 1));
                    }
                }
            }

            // Only a few triangles are left. Test them exactly and keep the nearest hit.
            return candidates
                .Select(t => RaycastTriangle(t, ray, level, heightAt))
                .Where(h => h.HasValue)
                .MinByOrDefault(t => t.Value.Distance);
        }

        /// <summary>
        /// The old version of <see cref="Triangle.Raycast(Ray, int, Func{Cell, float})"/>.
        /// </summary>
        private static TriangleHit? RaycastTriangle(Triangle triangle, Ray ray, int level, Func<Cell, float> heightAt)
        {
            // The three corners, on the real surface.
            Vector3 v0, v1, v2;

            using (IEnumerator<Cell> vertices = triangle.GetVertices(level).GetEnumerator())
            {
                vertices.MoveNext();
                v0 = vertices.Current.Position * heightAt(vertices.Current);

                vertices.MoveNext();
                v1 = vertices.Current.Position * heightAt(vertices.Current);

                vertices.MoveNext();
                v2 = vertices.Current.Position * heightAt(vertices.Current);
            }

            // Two edges of the triangle, both starting at the first corner.
            Vector3 e1 = v1 - v0;
            Vector3 e2 = v2 - v0;

            Vector3 p = Vector3.Cross(ray.direction, e2);
            float a = Vector3.Dot(e1, p);

            // Zero: the ray runs parallel to the triangle. Negative: it comes from the inside.
            if (a <= 0)
            {
                return null;
            }

            // u and v tell where the ray goes through the plane of the triangle, measured along the edges e1 and e2:
            // 0 is at the first corner, 1 at the end of the edge. Outside that range, the ray misses.
            float f = 1 / a;
            Vector3 s = ray.origin - v0;
            float u = f * Vector3.Dot(s, p);

            if (u is < 0 or > 1)
            {
                return null;
            }

            Vector3 q = Vector3.Cross(s, e1);
            float v = f * Vector3.Dot(ray.direction, q);

            // Past the third edge, opposite the first corner.
            float w = u + v;

            if (v < 0 || w > 1)
            {
                return null;
            }

            // t is the distance along the ray. Negative: the triangle is behind the start of the ray.
            float t = f * Vector3.Dot(e2, q);

            if (t < 0)
            {
                return null;
            }

            // The three weights of the corners always add up to 1.
            return new TriangleHit(triangle, t, new Vector3(1 - w, u, v));
        }

        /// <summary>
        /// Whether a ray goes through the space in which the surface of a triangle has to be.
        /// </summary>
        /// <param name="ray">The ray, in the grid's own coordinates.</param>
        /// <param name="triangle">The triangle.</param>
        /// <param name="level">The level of the triangle.</param>
        /// <param name="min">The lowest surface in the triangle, as a distance from the center of the grid.</param>
        /// <param name="max">The highest surface in the triangle, as a distance from the center of the grid.</param>
        /// <remarks>
        /// Imagine a slice cut out of a thick orange peel: three flat sides that point to the center of the grid,
        /// with a curved top at max and a curved bottom at min. "Cell" in the name means this slice, not a <see cref="Cell"/>.
        /// </remarks>
        private static bool IntersectsCell(Ray ray, Triangle triangle, int level, float min, float max)
        {
            SphereIntersection(ray, max, out var first);

            float radius = ray.origin.magnitude;

            // The ray starts above the slice: does it come in through the top?
            if (radius >= max)
            {
                if (first.HasValue && TriangleContains(triangle, level, first.Value))
                {
                    return true;
                }
            }
            else
            {
                // The ray starts at the height of the slice, or below it: does it start inside?
                if ((radius >= min) && TriangleContains(triangle, level, ray.origin))
                {
                    return true;
                }
            }

            // Otherwise it has to come in through one of the three sides.
            return triangle.GetVertices(level)
                .Select(c => c.Position)
                .EdgesCircular()
                .Any(p => IntersectsFace(ray, p.Second, p.First, min, max));
        }

        /// <summary>
        /// Whether a direction, seen from the center of the grid, goes through a triangle. The height does not matter.
        /// </summary>
        private static bool TriangleContains(Triangle triangle, int level, Vector3 line)
        {
            // Shoot from a distance of 1 straight to the center, at a copy of the triangle at a distance of 0.5.
            return RaycastTriangle(triangle, new Ray(line.normalized, -line), level, c => 0.5f).HasValue;
        }

        /// <summary>
        /// Whether a ray comes in through one flat side of the slice described at <see cref="IntersectsCell"/>.
        /// </summary>
        /// <param name="ray">The ray, in the grid's own coordinates.</param>
        /// <param name="a">The direction of the first corner of this side.</param>
        /// <param name="b">The direction of the second corner of this side.</param>
        /// <param name="min">The distance from the center to the bottom of the side.</param>
        /// <param name="max">The distance from the center to the top of the side.</param>
        private static bool IntersectsFace(Ray ray, Vector3 a, Vector3 b, float min, float max)
        {
            // The side lies in a plane through the center of the grid. The normal is at a right angle to that plane.
            Vector3 normal = Vector3.Cross(a, b);

            float denominator = Vector3.Dot(ray.direction, normal);

            // The ray is parallel to the side, or goes out through it instead of in.
            if (denominator >= 0)
            {
                return false;
            }

            // Where the ray goes through the plane.
            float distance = -Vector3.Dot(ray.origin, normal) / denominator;
            Vector3 point = ray.origin + distance * ray.direction;

            // Above the top or below the bottom.
            float length = point.magnitude;

            if (length > max)
            {
                return false;
            }

            if (length < min)
            {
                return false;
            }

            // Past the first corner, or past the second.
            if (Vector3.Dot(Vector3.Cross(a, normal), point) > 0)
            {
                return false;
            }

            if (Vector3.Dot(Vector3.Cross(b, normal), point) < 0)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Finds the first intersection by a ray with a sphere of given radius centered at the origin.
        /// </summary>
        /// <param name="ray">The ray, in the grid's own coordinates.</param>
        /// <param name="radius">The radius of the sphere.</param>
        /// <param name="point">The intersection. It is null if there is none,
        /// but also if the ray starts inside the sphere.</param>
        /// <returns>Whether the ray hits the sphere. Always true if it starts inside.</returns>
        private static bool SphereIntersection(Ray ray, float radius, out Vector3? point)
        {
            // Positive if the ray starts inside the sphere: then it always hits, and nobody needs to know where.
            float a = radius * radius - ray.origin.sqrMagnitude;

            if (a > 0)
            {
                point = null;
                return true;
            }

            // v is how far along the ray the point closest to the center is. The two intersections are
            // at the same distance on either side of it: the square root of d.
            float v = -Vector3.Dot(ray.direction, ray.origin);
            float d = v * v + a;

            // The ray passes the sphere without touching it.
            if (d < 0)
            {
                point = null;
                return false;
            }

            float sqrt = (float)Math.Sqrt(d);

            float second = v + sqrt;

            // Even the far intersection is behind the start of the ray.
            if (second < 0)
            {
                point = null;
                return false;
            }

            float first = v - sqrt;
            point = ray.origin + ray.direction * (first > 0 ? first : second);
            return true;
        }
    }
}