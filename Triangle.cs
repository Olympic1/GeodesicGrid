using System;
using System.Collections.Generic;
using Ray = UnityEngine.Ray;
using Transform = UnityEngine.Transform;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid
{
    /// <summary>
    /// One triangle of the grid. Its three corners are the centers of three cells that touch each other.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cells and triangles are two views of the same grid. Triangles are easier to calculate with,
    /// for example to find out what a ray hits; cells are what you store data in.
    /// </para>
    /// <para>
    /// A triangle is also just a number. Every cell except the poles owns the two triangles in front of it:
    /// Up (between its Up and Straight neighbors) and Down (between its Straight and Down neighbors).
    /// That cell is called the root of the triangle.
    /// </para>
    /// <para>
    /// Just like a cell, a number is valid at several levels. But unlike a cell, a triangle then becomes a different, smaller
    /// one: the quarter in the corner at the root cell. So a triangle only has a meaning together with a level.
    /// </para>
    /// </remarks>
    public readonly struct Triangle
    {
        /// <summary>
        /// Which of the two triangles in front of the root cell it is.
        /// </summary>
        private enum FaceDirection
        {
            /// <summary>Between the Up and Straight neighbors of the root cell.</summary>
            Up = 0,

            /// <summary>Between the Straight and Down neighbors of the root cell.</summary>
            Down = 1,
        }

        /// <summary>
        /// The number of this triangle, from 0 to <see cref="CountAtLevel"/> - 1. This is the only data in a triangle.
        /// </summary>
        /// <remarks>
        /// It is 2 * (number of the root cell - 2) + direction. The - 2 is because the poles own no triangles.
        /// </remarks>
        public uint Index { get; }

        /// <summary>
        /// Creates one of the two triangles in front of a cell.
        /// </summary>
        /// <param name="cell">The root cell. Cannot be a pole, because those own no triangles.</param>
        /// <param name="direction">Which of the two triangles.</param>
        private Triangle(Cell cell, FaceDirection direction)
        {
            if (cell.Index < 2)
            {
                throw new ArgumentException("Cannot root a triangle at a polar cell");
            }

            Index = (cell.Index - 2) * 2 + (uint)direction;
        }

        /// <summary>
        /// Creates the triangle with the given number.
        /// </summary>
        private Triangle(uint index)
        {
            Index = index;
        }

        /// <summary>
        /// The cell that owns this triangle. Its center is the first corner.
        /// </summary>
        private Cell GetRoot()
        {
            return new Cell(2 + Index / 2);
        }

        /// <summary>
        /// Which of the two triangles of the root cell this is.
        /// </summary>
        private FaceDirection GetDirection()
        {
            return (FaceDirection)(Index % 2);
        }

        /// <summary>
        /// The number of triangles in the whole grid at the given level: 20, 80, 320, 1280, ...
        /// </summary>
        public static uint CountAtLevel(int level)
        {
            return (Cell.CountAtLevel(level) - 2) * 2;
        }

        /// <summary>
        /// Enumerates all triangles of the grid at the given level, in the order of their number.
        /// </summary>
        public static IEnumerable<Triangle> AtLevel(int level)
        {
            for (uint i = 0; i < CountAtLevel(level); i++)
            {
                yield return new Triangle(i);
            }
        }

        /// <summary>
        /// Finds the larger triangle that this one is a part of: the reverse of <see cref="GetChildren(int)"/>.
        /// </summary>
        /// <param name="level">The level of the larger triangle. This can be several levels coarser.</param>
        public Triangle GetParent(int level)
        {
            Cell cell = GetRoot();
            FaceDirection dir = GetDirection();

            // Go back one parent cell at a time, until we reach a cell that exists at the wanted level.
            while (level < cell.Level)
            {
                // The Up child of a cell lies on the edge of its Up triangle, and both triangles in front of that child
                // are inside it. The same goes for Down. The Straight child lies between the two triangles of its
                // parent, so there the direction stays the same.
                if (cell.Direction == ChildType.Up)
                {
                    dir = FaceDirection.Up;
                }
                else if (cell.Direction == ChildType.Down)
                {
                    dir = FaceDirection.Down;
                }

                cell = cell.GetParent();
            }

            return new Triangle(cell, dir);
        }

        /// <summary>
        /// Enumerates the four smaller triangles that this triangle is divided into, one level further.
        /// </summary>
        /// <param name="level">The level of the children, so one higher than the level of this triangle.</param>
        /// <remarks>
        /// <code>
        ///           /\
        ///          /  \
        ///         /____\        Three children in the corners
        ///        /\    /\       and one upside down in the middle.
        ///       /  \  /  \
        ///      /____\/____\
        /// </code>
        /// </remarks>
        public IEnumerable<Triangle> GetChildren(int level)
        {
            GetChildren(level, out Triangle first, out Triangle second, out Triangle third, out Triangle fourth);

            yield return first;
            yield return second;
            yield return third;
            yield return fourth;
        }

        /// <summary>
        /// The same as <see cref="GetChildren(int)"/>, but without creating an object in memory.
        /// That matters for a raycast, which asks for the children of many triangles.
        /// </summary>
        private void GetChildren(int level, out Triangle first, out Triangle second, out Triangle third, out Triangle fourth)
        {
            Cell root = GetRoot();

            if (level <= root.Level)
            {
                throw new ArgumentException("Cannot find triangle children at level index not higher than the root cell");
            }

            FaceDirection dir = GetDirection();

            // The corner at the root cell: it has the same number as we do.
            first = this;

            // The corner in the Straight direction.
            second = new Triangle(root.GetFrontNeighbor(ChildType.Straight, level), dir);

            // The last corner and the middle. Both have the new cell on our Up or Down-side as their root.
            Cell cell = root.GetFrontNeighbor(dir == FaceDirection.Down ? ChildType.Down : ChildType.Up, level);
            third = new Triangle(cell, FaceDirection.Down);
            fourth = new Triangle(cell, FaceDirection.Up);
        }

        /// <summary>
        /// Enumerates the three cells whose centers are the corners of this triangle. The first is the root cell.
        /// </summary>
        /// <param name="level">The level of the grid.</param>
        /// <remarks>
        /// They come clockwise, seen from outside the sphere in Unity. That is the order Unity wants for a mesh,
        /// and <see cref="Raycast(Ray, int, Func{Cell, float})"/> uses it to tell the outside from the inside.
        /// </remarks>
        public IEnumerable<Cell> GetVertices(int level)
        {
            GetVertices(level, out Cell first, out Cell second, out Cell third);

            yield return first;
            yield return second;
            yield return third;
        }

        /// <summary>
        /// The same as <see cref="GetVertices(int)"/>, but without creating an object in memory.
        /// That matters for a raycast, which asks for the corners of many triangles.
        /// </summary>
        internal void GetVertices(int level, out Cell first, out Cell second, out Cell third)
        {
            first = GetRoot();

            if (level < first.Level)
            {
                throw new ArgumentException("Cannot find triangle vertices at a level lower than the root cell");
            }

            if (GetDirection() == FaceDirection.Up)
            {
                second = first.GetFrontNeighbor(ChildType.Up, level);
                third = first.GetFrontNeighbor(ChildType.Straight, level);
            }
            else
            {
                second = first.GetFrontNeighbor(ChildType.Straight, level);
                third = first.GetFrontNeighbor(ChildType.Down, level);
            }
        }

        /// <summary>
        /// Finds the first triangle of the whole grid that a ray hits, or null if it misses.
        /// </summary>
        /// <param name="ray">The ray. Its direction must have length 1, which Unity's Ray takes care of.</param>
        /// <param name="level">The level of the grid to look at.</param>
        /// <param name="bounds">The lowest and highest surface per triangle, made with the same heightAt
        /// and at least this level.</param>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.</param>
        /// <param name="gridTransform">Where the grid is in the world, or null if the ray is already
        /// in the grid's own coordinates.</param>
        /// <remarks>
        /// <para>
        /// Testing every triangle would be slow. Instead, this starts with the 20 large ones, throws away those that the
        /// ray cannot touch, divides the rest into four, and repeats that until the wanted level.
        /// </para>
        /// <para>
        /// The distance in the result is measured in the grid's own coordinates.
        /// </para>
        /// </remarks>
        public static TriangleHit? Raycast(Ray ray, int level, BoundsMap bounds, Func<Cell, float> heightAt, Transform gridTransform = null)
        {
            // From world coordinates to the coordinates of the grid, with its center at (0, 0, 0).
            if (gridTransform != null)
            {
                ray = new Ray(gridTransform.InverseTransformPoint(ray.origin), gridTransform.InverseTransformDirection(ray.direction));
            }

            // How close the ray (made endless in both directions) gets to the center of the grid.
            float closest = (ray.origin - Vector3.Dot(ray.origin, ray.direction) * ray.direction).magnitude;
            TriangleHit? nearest = null;

            for (uint i = 0; i < CountAtLevel(0); i++)
            {
                new Triangle(i).RaycastParts(ray, 0, level, bounds, heightAt, closest, ref nearest);
            }

            return nearest;
        }

        /// <summary>
        /// Finds the first hit within this triangle, by dividing it into four again and again until the wanted level.
        /// </summary>
        /// <param name="ray">The ray, in the grid's own coordinates.</param>
        /// <param name="ownLevel">The level of this triangle.</param>
        /// <param name="level">The level of the grid to look at.</param>
        /// <param name="bounds">The lowest and highest surface per triangle.</param>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.</param>
        /// <param name="closest">How close the ray gets to the center of the grid.</param>
        /// <param name="nearest">The nearest hit so far. It is replaced if there is a nearer one in this triangle.</param>
        /// <remarks>
        /// This method calls itself for each of the four parts. It uses no lists: a raycast can run at every frame, and
        /// whatever it leaves behind in memory has to be cleaned up later, which makes the game stutter.
        /// </remarks>
        private void RaycastParts(Ray ray, int ownLevel, int level, BoundsMap bounds, Func<Cell, float> heightAt, float closest, ref TriangleHit? nearest)
        {
            // Small enough: test it exactly, and keep the nearest hit.
            if (ownLevel >= level)
            {
                TriangleHit? hit = Raycast(ray, level, heightAt);

                if (hit.HasValue && (!nearest.HasValue || hit.Value.Distance < nearest.Value.Distance))
                {
                    nearest = hit;
                }

                return;
            }

            // Quick check: even the highest point of this triangle is lower than the ray ever gets.
            float max = bounds.GetMax(this, ownLevel);

            if (max < closest)
            {
                return;
            }

            if (!IntersectsCell(ray, this, ownLevel, bounds.GetMin(this, ownLevel), max))
            {
                return;
            }

            GetChildren(ownLevel + 1, out Triangle first, out Triangle second, out Triangle third, out Triangle fourth);

            first.RaycastParts(ray, ownLevel + 1, level, bounds, heightAt, closest, ref nearest);
            second.RaycastParts(ray, ownLevel + 1, level, bounds, heightAt, closest, ref nearest);
            third.RaycastParts(ray, ownLevel + 1, level, bounds, heightAt, closest, ref nearest);
            fourth.RaycastParts(ray, ownLevel + 1, level, bounds, heightAt, closest, ref nearest);
        }

        /// <summary>
        /// Calculates where a ray hits this one triangle, or returns null if it misses.
        /// </summary>
        /// <param name="ray">The ray, in the grid's own coordinates.</param>
        /// <param name="level">The level of this triangle.</param>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.</param>
        /// <remarks>
        /// <para>
        /// This is the well-known Möller–Trumbore algorithm. Only hits on the outside of the triangle count,
        /// and only if the triangle is in front of the start of the ray.
        /// </para>
        /// </remarks>
        public TriangleHit? Raycast(Ray ray, int level, Func<Cell, float> heightAt)
        {
            // The three corners, on the real surface.
            GetVertices(level, out Cell first, out Cell second, out Cell third);
            Vector3 v0 = first.Position * heightAt(first);
            Vector3 v1 = second.Position * heightAt(second);
            Vector3 v2 = third.Position * heightAt(third);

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
            return new TriangleHit(this, t, new Vector3(1 - w, u, v));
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
            SphereIntersection(ray, max, out Vector3? entry);

            float radius = ray.origin.magnitude;

            // The ray starts above the slice: does it come in through the top?
            if (radius >= max)
            {
                if (entry.HasValue && TriangleContains(triangle, level, entry.Value))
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
            triangle.GetVertices(level, out Cell first, out Cell second, out Cell third);

            return IntersectsFace(ray, second.Position, first.Position, min, max)
                || IntersectsFace(ray, third.Position, second.Position, min, max)
                || IntersectsFace(ray, first.Position, third.Position, min, max);
        }

        /// <summary>
        /// Whether a direction, seen from the center of the grid, goes through a triangle. The height does not matter.
        /// </summary>
        private static bool TriangleContains(Triangle triangle, int level, Vector3 line)
        {
            // Shoot from a distance of 1 straight to the center, at a copy of the triangle at a distance of 0.5.
            return triangle.Raycast(new Ray(line.normalized, -line), level, c => 0.5f).HasValue;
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