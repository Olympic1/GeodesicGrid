using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Ray = UnityEngine.Ray;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid.Tests
{
    /// <summary>
    /// Measures how fast a raycast is and how much memory it leaves behind, compared with <see cref="OldRaycast"/>.
    /// </summary>
    /// <remarks>
    /// The times are only useful in Release: Debug is slower on purpose. They are also measured in Windows' own .NET,
    /// not in KSP. The game uses Mono, where the times are different.
    /// </remarks>
    [TestFixture]
    [Category("Performance")]
    [NonParallelizable]
    public class PerformanceTests
    {
        /// <summary>
        /// How many different rays each measurement uses.
        /// </summary>
        private const int RayCount = 500;

        /// <summary>
        /// How often everything is measured. Only the fastest time counts, because everything else that the computer
        /// does at the same time can only make it slower.
        /// </summary>
        private const int Rounds = 5;

        /// <summary>
        /// Where the rays of a measurement go.
        /// </summary>
        public enum Aim
        {
            /// <summary>From afar to the planet: the mouse is on the planet.</summary>
            AtPlanet,

            /// <summary>From afar, just past the planet: the mouse is next to it.</summary>
            PastPlanet,

            /// <summary>From just above the surface, to a random point of the planet.</summary>
            FromSurface,
        }

        /// <summary>
        /// Compares the old and the new raycast. The table with the results is in the output of the test.
        /// </summary>
        /// <param name="level">The level of the grid. Kethane uses 5.</param>
        /// <param name="aim">Where the rays go.</param>
        [Test]
        public void Raycast_ComparedWithOldVersion([Values(3, 5)] int level, [Values] Aim aim)
        {
            CellMap<float> heights = TestData.BumpyHeights(600000, level);
            Func<Cell, float> heightAt = cell => heights[cell];
            BoundsMap bounds = new(heightAt, level);
            Ray[] rays = CreateRays(aim, 600000);

            Func<Ray, TriangleHit?> oldRaycast = ray => OldRaycast.Raycast(ray, level, bounds, heightAt);
            Func<Ray, TriangleHit?> newRaycast = ray => Triangle.Raycast(ray, level, bounds, heightAt);

            // Faster is worthless if the answer is different. This also fills the lists with positions and neighbors.
            foreach (Ray ray in rays)
            {
                TriangleHit? expected = oldRaycast(ray);
                TriangleHit? actual = newRaycast(ray);

                Assert.That(actual?.Triangle.Index, Is.EqualTo(expected?.Triangle.Index), $"Ray {ray}");
                Assert.That(actual?.Distance, Is.EqualTo(expected?.Distance), $"Ray {ray}");
            }

            double oldTime = double.MaxValue;
            double newTime = double.MaxValue;

            // Take turns, so that a busy moment of the computer does not only affect one of the two.
            for (int i = 0; i < Rounds; i++)
            {
                oldTime = Math.Min(oldTime, MeasureTime(oldRaycast, rays));
                newTime = Math.Min(newTime, MeasureTime(newRaycast, rays));
            }

            long oldMemory = MeasureMemory(oldRaycast, rays);
            long newMemory = MeasureMemory(newRaycast, rays);

            TestContext.Out.WriteLine($"Level {level}, {aim}, per raycast:");
            TestContext.Out.WriteLine($"  time:   {oldTime,8:F1} -> {newTime,8:F1} microseconds");
            TestContext.Out.WriteLine($"  memory: {oldMemory,8} -> {newMemory,8} bytes");

            Assert.That(newMemory, Is.LessThan(100), "Bytes per raycast");

            // Times always differ a little. With this margin, the test only fails if something is really wrong.
            Assert.That(newTime, Is.LessThan(oldTime * 1.5), "Microseconds per raycast");
        }

        /// <summary>
        /// Creates the rays for a measurement. They are the same every time.
        /// </summary>
        private static Ray[] CreateRays(Aim aim, float radius)
        {
            Vector3[] starts = [.. TestData.Directions(RayCount, seed: 1)];
            Vector3[] targets = [.. TestData.Directions(RayCount, seed: 2)];

            return [.. starts.Zip(targets, (start, target) => aim switch
            {
                Aim.AtPlanet => new Ray(start * radius * 3, target * radius * 0.9f - start * radius * 3),
                // At a right angle to the start, a little above the highest point: the ray just misses.
                Aim.PastPlanet => new Ray(start * radius * 3, Vector3.Cross(start, target).normalized * radius * 1.15f - start * radius * 3),
                Aim.FromSurface => new Ray(start * radius * 1.06f, target * radius * 0.9f - start * radius * 1.06f),
                _ => throw new ArgumentOutOfRangeException(nameof(aim)),
            })];
        }

        /// <summary>
        /// Measures the average time of one raycast, in microseconds (millionths of a second).
        /// </summary>
        private static double MeasureTime(Func<Ray, TriangleHit?> raycast, Ray[] rays)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            foreach (Ray ray in rays)
            {
                raycast(ray);
            }

            return stopwatch.Elapsed.TotalMilliseconds * 1000 / rays.Length;
        }

        /// <summary>
        /// Measures the average memory that one raycast leaves behind, in bytes.
        /// </summary>
        private static long MeasureMemory(Func<Ray, TriangleHit?> raycast, Ray[] rays)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();

            foreach (Ray ray in rays)
            {
                raycast(ray);
            }

            return (GC.GetAllocatedBytesForCurrentThread() - before) / rays.Length;
        }
    }
}