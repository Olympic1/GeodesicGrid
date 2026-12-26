using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Ray = UnityEngine.Ray;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// Checks which cell or triangle a ray hits, on a sphere with radius 1 and on one as large as Kerbin.
    /// </summary>
    [TestFixture(1f)]
    [TestFixture(600000f)]
    public class RaycastTests
    {
        /// <summary>
        /// The level of the grid in these tests.
        /// </summary>
        private const int Level = 3;

        private readonly float _radius;
        private readonly Func<Cell, float> _heightAt;
        private readonly BoundsMap _bounds;

        /// <summary>
        /// Prepares a bumpy planet.
        /// </summary>
        /// <param name="radius">The average distance from the center to the surface.</param>
        public RaycastTests(float radius)
        {
            CellMap<float> heights = TestData.BumpyHeights(radius, Level);

            _radius = radius;
            _heightAt = cell => heights[cell];
            _bounds = new BoundsMap(_heightAt, Level);
        }

        /// <summary>
        /// A ray straight down has to hit the cell of the nearest corner. Tested near every corner of every triangle.
        /// </summary>
        /// <remarks>
        /// The rays aim inside the triangles on purpose. Exactly on an edge, rounding can make a ray slip between
        /// two triangles. With random rays that happens only about 1 in 200 000 times.
        /// </remarks>
        [Test]
        public void Raycast_StraightDown_HitsTheCellBelow()
        {
            foreach (Triangle triangle in Triangle.AtLevel(Level))
            {
                Cell[] corners = [.. triangle.GetVertices(Level)];
                Vector3 middle = (corners[0].Position + corners[1].Position + corners[2].Position) / 3;

                foreach (Cell corner in corners)
                {
                    Vector3 target = Vector3.Lerp(corner.Position, middle, 0.3f).normalized;
                    Ray ray = new(target * _radius * 2, -target);

                    Assert.That(Cell.Raycast(ray, Level, _bounds, _heightAt), Is.EqualTo(corner), $"Triangle {triangle.Index}");
                }
            }
        }

        /// <summary>
        /// Compares with the slow but certain way: test every triangle of the grid.
        /// </summary>
        [Test]
        public void Raycast_FromAfar_FindsTheNearestHit()
        {
            AssertSameAsTestingEveryTriangle(RaysBetweenPoints(startHeight: 3, seed: 1));
        }

        /// <summary>
        /// Before the bugfix, about 1 in 100 of these rays missed a surface that was there.
        /// </summary>
        [Test]
        public void Raycast_FromCloseToTheSurface_FindsTheNearestHit()
        {
            AssertSameAsTestingEveryTriangle(RaysBetweenPoints(startHeight: 1.03f, seed: 2));
        }

        [Test]
        public void Raycast_FromInside_FindsTheNearestHit()
        {
            AssertSameAsTestingEveryTriangle(RaysBetweenPoints(startHeight: 0.97f, seed: 3));
        }

        /// <summary>
        /// Before the bugfix, the planet was also hit if it was behind the start of the ray.
        /// </summary>
        [Test]
        public void Raycast_AwayFromThePlanet_HitsNothing()
        {
            foreach (Vector3 direction in TestData.Directions(500, seed: 4))
            {
                Ray ray = new(direction * _radius * 3, direction);

                Assert.That(Cell.Raycast(ray, Level, _bounds, _heightAt), Is.Null);
                Assert.That(Triangle.AtLevel(Level).Any(t => t.Raycast(ray, Level, _heightAt).HasValue), Is.False);
            }
        }

        /// <summary>
        /// The weights of the three corners say where in the triangle the hit is. Together they are always 1,
        /// and they lead to the same point as following the ray.
        /// </summary>
        [Test]
        public void Raycast_GivesTheRightPointInTheTriangle()
        {
            int hits = 0;

            foreach (Ray ray in RaysBetweenPoints(startHeight: 3, seed: 5))
            {
                TriangleHit? hit = Triangle.Raycast(ray, Level, _bounds, _heightAt);

                if (!hit.HasValue)
                {
                    continue;
                }

                hits++;

                Vector3 weights = hit.Value.BarycentricCoordinate;
                Vector3[] corners = [.. hit.Value.Triangle.GetVertices(Level).Select(c => c.Position * _heightAt(c))];
                Vector3 point = corners[0] * weights.x + corners[1] * weights.y + corners[2] * weights.z;

                Assert.That(weights.x + weights.y + weights.z, Is.EqualTo(1).Within(1e-5));
                Assert.That((point - ray.GetPoint(hit.Value.Distance)).magnitude, Is.LessThan(1e-4 * _radius));
            }

            Assert.That(hits, Is.GreaterThan(100));
        }

        /// <summary>
        /// A raycast can run at every frame. Memory that it leaves behind has to be cleaned up, which makes the game stutter.
        /// </summary>
        [Test]
        public void Raycast_LeavesNoMemoryBehind()
        {
            const int count = 1000;
            Vector3 direction = new Vector3(0.6f, 0.5f, 0.2f).normalized;
            Ray ray = new(direction * _radius * 3, -direction);

            // The first time fills the lists with positions and neighbors. That happens only once.
            Assert.That(Cell.Raycast(ray, Level, _bounds, _heightAt), Is.Not.Null);

            long before = GC.GetAllocatedBytesForCurrentThread();

            for (int i = 0; i < count; i++)
            {
                Cell.Raycast(ray, Level, _bounds, _heightAt);
            }

            long perRay = (GC.GetAllocatedBytesForCurrentThread() - before) / count;

            Assert.That(perRay, Is.LessThan(100), "Bytes per raycast");
        }

        /// <summary>
        /// Enumerates rays from a random point at the given height, to a random point just below the surface.
        /// </summary>
        /// <param name="startHeight">Where the rays start: 1 is the average surface, 2 is twice as far from the center.</param>
        /// <param name="seed">The start of the random sequence.</param>
        private IEnumerable<Ray> RaysBetweenPoints(float startHeight, int seed)
        {
            Vector3[] points = [.. TestData.Directions(1000, seed)];

            for (int i = 0; i < points.Length; i += 2)
            {
                Vector3 start = points[i] * _radius * startHeight;
                Vector3 end = points[i + 1] * _radius * 0.94f;

                yield return new Ray(start, end - start);
            }
        }

        /// <summary>
        /// Checks that the fast search finds the same hits as testing every triangle one by one.
        /// </summary>
        private void AssertSameAsTestingEveryTriangle(IEnumerable<Ray> rays)
        {
            Triangle[] all = [.. Triangle.AtLevel(Level)];
            int hits = 0;

            foreach (Ray ray in rays)
            {
                TriangleHit? found = Triangle.Raycast(ray, Level, _bounds, _heightAt);
                float[] distances = [.. all
                    .Select(t => t.Raycast(ray, Level, _heightAt))
                    .Where(h => h is { Distance: >= 0 })
                    .Select(h => h.Value.Distance)];

                Assert.That(found.HasValue, Is.EqualTo(distances.Length > 0), $"Ray {ray}");

                if (found.HasValue)
                {
                    hits++;
                    Assert.That(found.Value.Distance, Is.EqualTo(distances.Min()).Within(1e-5 * _radius), $"Ray {ray}");
                }
            }

            // Without enough hits, this test would prove nothing.
            Assert.That(hits, Is.GreaterThan(50));
        }
    }
}