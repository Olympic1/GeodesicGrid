using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid.EnumerableExtensions;
using Ray = UnityEngine.Ray;
using Transform = UnityEngine.Transform;
using Vector3 = UnityEngine.Vector3;

namespace GeodesicGrid
{
    /// <summary>
    /// One cell (tile) of the grid: a hexagon, or one of the 12 pentagons, somewhere on the sphere.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Read README.md first: it explains levels, parents and directions with pictures.
    /// </para>
    /// <para>
    /// A cell is nothing more than a number, its <see cref="Index"/>. Everything else (position, neighbors, ...)
    /// is calculated from that number. That makes a cell as cheap to copy, compare and store as a uint.
    /// </para>
    /// <para>How the numbers are handed out:</para>
    /// <list type="bullet">
    /// <item><description>0 is the North Pole, 1 is the South Pole.</description></item>
    /// <item><description>2 to 11 are the other ten pentagons: even = northern ring, odd = southern ring.</description></item>
    /// <item><description>Every next level keeps all existing cells and adds new ones after them. Each existing cell,
    /// except the two poles, gets three children: Down, Straight and Up, in that order.</description></item>
    /// </list>
    /// <para>
    /// The same cell therefore exists at its own level and at every finer level. Its center never moves, but the
    /// finer the level, the smaller the cell and the closer its neighbors. That is why many methods ask for a level.
    /// </para>
    /// <para>
    /// Positions and neighbors are cached in static lists without locking: do not use this from several threads at once.
    /// </para>
    /// </remarks>
    /// <param name="index">The number of the cell. See the remarks for the numbering.</param>
    public readonly struct Cell(uint index) : IEquatable<Cell>
    {
        /// <summary>
        /// Runs once, the first time a Cell is used: writes the license file next to the DLL.
        /// </summary>
        static Cell()
        {
            LicenseSentinel.Run();
        }

        /// <summary>
        /// The number of this cell. It is the same at every level.
        /// This is the only data in a cell: all the rest is derived from it.
        /// </summary>
        public uint Index { get; } = index;

        /// <summary>
        /// Creates a cell from its position in the list of cells that were added after the given level.
        /// </summary>
        /// <param name="subindex">0 for the first new cell, 1 for the second, ...</param>
        /// <param name="level">The level BEFORE the one the cell belongs to: its cells come first in the numbering.</param>
        private Cell(uint subindex, int level) : this(subindex + CountAtLevel(level)) { }

        /// <summary>
        /// The level at which this cell first appears: 0 for the 12 pentagons, 1 for the 30 cells added next, ...
        /// </summary>
        public int Level
        {
            get
            {
                // The cells of level n (n >= 1) start at number 10 * 4^(n-1) + 2.
                // Subtract 2 and divide by 5, and they start at 2 * 4^(n-1) = 2^(2n-1).
                // So the base 2 logarithm is 2n-1 or 2n, and (that + 1) / 2, rounded down, is n.
                // Math.Max keeps the two poles from going below zero.
                return (IntMath.LogBase2((Math.Max(2, Index) - 2) / 5) + 1) / 2;
            }
        }

        /// <summary>
        /// Whether this is one of the 12 original cells, which have five neighbors. All other cells are hexagons.
        /// </summary>
        /// <remarks>
        /// A sphere cannot be covered with hexagons alone. There are always exactly 12 pentagons, at every level.
        /// </remarks>
        public bool IsPentagon => Index < 12;

        #region Cache control

        /// <summary>
        /// Frees the memory of the stored positions and neighbors. They are calculated again when needed.
        /// </summary>
        public static void ClearCache()
        {
            NeighborCache.Clear();
            PositionCache.Clear();
        }

        #endregion

        #region Enumeration

        /// <summary>
        /// Enumerates all cells of the grid at the given level, in the order of their number.
        /// </summary>
        public static IEnumerable<Cell> AtLevel(int level)
        {
            uint count = CountAtLevel(level);

            for (uint i = 0; i < count; i++)
            {
                yield return new Cell(i);
            }
        }

        /// <summary>
        /// The number of cells in the whole grid at the given level: 12, 42, 162, 642, 2562, ...
        /// </summary>
        public static uint CountAtLevel(int level)
        {
            // 10 * 4^level + 2. Shifting 1 to the left by 2 * level places is a fast way to write 4^level.
            return 10 * (1u << (level << 1)) + 2;
        }

        #endregion

        #region Position

        /// <summary>
        /// The positions that are already calculated. Item i holds the cells that are new at level i + 1, by subindex.
        /// </summary>
        /// <remarks>
        /// Level 0 is not stored: those 12 positions are calculated directly.
        /// </remarks>
        private static readonly List<Vector3[]> PositionCache = [];

        /// <summary>
        /// The center of this cell, as a point on a sphere with radius 1 around (0, 0, 0).
        /// The y-axis goes through the poles.
        /// </summary>
        /// <remarks>
        /// Multiply it by a distance from the center to get a point on the real surface.
        /// The first use of a level calculates the positions of all its cells, and of the levels before it.
        /// </remarks>
        public Vector3 Position
        {
            get
            {
                if (Index == 0)
                {
                    return new Vector3(0, 1, 0);
                }

                if (Index == 1)
                {
                    return new Vector3(0, -1, 0);
                }

                if (IsPentagon)
                {
                    // The ten pentagons between the poles lie on two rings, at latitude atan(1/2) = 26.57 degrees
                    // north and south. The longitude goes up by 36 degrees per number (PI / 5), which alternates
                    // between the rings, so within one ring they are 72 degrees apart.
                    double lat = Math.Atan(0.5);
                    double lon = Index * Math.PI / 5;

                    if (Index % 2 != 0)
                    {
                        lat = -lat;
                    }

                    return new Vector3(
                        (float)(Math.Cos(lat) * Math.Cos(lon)),
                        (float)Math.Sin(lat),
                        (float)(Math.Cos(lat) * Math.Sin(lon)));
                }

                // Fill the cache up to our level, one level at a time: each needs the positions of the previous.
                int thisLevel = Level;

                for (int i = PositionCache.Count; i < thisLevel; i++)
                {
                    // Level i + 1 adds 30 * 4^i cells: three for each of the 10 * 4^i cells that are not a pole.
                    Vector3[] cache = new Vector3[30 << (2 * i)];

                    uint count = CountAtLevel(i);

                    for (uint j = 0; j < cache.Length; j++)
                    {
                        Cell cell = new(count + j);

                        // A new cell lies halfway between two older ones. The sum of two points gives the direction of
                        // the middle, and "normalized" pushes that middle back out to the surface of the sphere.
                        cache[j] = (cell.GetParent().Position + cell.GetSecondParent().Position).normalized;
                    }

                    PositionCache.Add(cache);
                }

                return PositionCache[thisLevel - 1][Subindex];
            }
        }

        #endregion

        #region Raycast

        /// <summary>
        /// Finds the cell that a ray (for example from the mouse pointer) hits, or null if it misses the grid.
        /// </summary>
        /// <param name="ray">The ray. Its direction must have length 1, which Unity's Ray takes care of.</param>
        /// <param name="level">The level of the grid to look at.</param>
        /// <param name="bounds">The lowest and highest surface per triangle, made with the same heightAt
        /// and at least this level.</param>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.
        /// Not the height above sea level!</param>
        /// <param name="gridTransform">Where the grid is in the world, or null if the ray is already
        /// in the grid's own coordinates.</param>
        public static Cell? Raycast(Ray ray, int level, BoundsMap bounds, Func<Cell, float> heightAt, Transform gridTransform = null)
        {
            TriangleHit? hit = Triangle.Raycast(ray, level, bounds, heightAt, gridTransform);

            if (!hit.HasValue)
            {
                return null;
            }

            Vector3 barycentric = hit.Value.BarycentricCoordinate;
            Triangle triangle = hit.Value.Triangle;

            // The corners of a triangle are the centers of three cells. The barycentric coordinate says how much each
            // corner weighs at the hit point: the largest weight is the nearest corner, and so the cell that was hit.
            if ((barycentric.x >= barycentric.y) && (barycentric.x >= barycentric.z))
            {
                return triangle.GetVertices(level).ElementAt(0);
            }

            if ((barycentric.y >= barycentric.x) && (barycentric.y >= barycentric.z))
            {
                return triangle.GetVertices(level).ElementAt(1);
            }

            return triangle.GetVertices(level).ElementAt(2);
        }

        /// <summary>
        /// Enumerates the corners of this cell (five or six) on the sphere with radius 1, for example to draw it.
        /// </summary>
        /// <remarks>
        /// Three cells meet at each corner: this one and two neighbors next to each other.
        /// The corner is the middle of their centers.
        /// </remarks>
        public IEnumerable<Vector3> GetVertices(int level)
        {
            Vector3 position = Position;
            return GetNeighbors(level)
                .Select(c => c.Position)
                .EdgesCircular()
                .Select(p => (position + p.First + p.Second).normalized);
        }

        /// <summary>
        /// Enumerates the corners of this cell on the real surface instead of on the sphere with radius 1.
        /// </summary>
        /// <param name="level">The level of the grid.</param>
        /// <param name="heightAt">The distance from the center of the grid to the surface, at a cell.</param>
        /// <remarks>
        /// Each corner gets the average height of the three cells that meet there, so neighboring cells join without gaps.
        /// </remarks>
        public IEnumerable<Vector3> GetVertices(int level, Func<Cell, float> heightAt)
        {
            Vector3 position = Position;
            float height = heightAt(this);

            foreach (Pair<Cell> pair in GetNeighbors(level).EdgesCircular())
            {
                yield return (position + pair.First.Position + pair.Second.Position).normalized * (height + heightAt(pair.First) + heightAt(pair.Second)) / 3;
            }
        }

        #endregion

        #region Searching

        /// <summary>
        /// Finds the cell at the given level containing the given direction vector.
        /// </summary>
        /// <param name="line">The direction from the center of the grid. The length does not matter.</param>
        /// <param name="level">The level of the grid.</param>
        public static Cell Containing(Vector3 line, int level)
        {
            // Start at the nearest pole and move to the best neighbor, once per level. The steps get smaller at every
            // level, so this needs only a few comparisons, instead of one for each cell of the grid.
            Cell closest = new(line.y < 0 ? 1u : 0);

            for (int i = 0; i <= level; i++)
            {
                closest = closest.SearchNeighbors(line, i);
            }

            // Usually we are there now. But close to a border the best cell can be one step further,
            // so keep moving until no neighbor is closer.
            while (true)
            {
                Cell next = closest.SearchNeighbors(line, level);

                if (next == closest)
                {
                    return closest;
                }

                closest = next;
            }
        }

        /// <summary>
        /// Determines whether this cell contains the given direction vector at the given level.
        /// </summary>
        /// <param name="line">The direction from the center of the grid. The length does not matter.</param>
        /// <param name="level">The level of the grid.</param>
        public bool Contains(Vector3 line, int level)
        {
            // The dot product gets larger as two directions get closer together. A direction is in this cell
            // if no neighbor is closer to it than this cell is.
            float dot = Vector3.Dot(Position, line);
            return GetNeighbors(level).All(c => Vector3.Dot(c.Position, line) <= dot);
        }

        /// <summary>
        /// Picks whichever is closest to the direction: this cell or one of its neighbors.
        /// </summary>
        private Cell SearchNeighbors(Vector3 line, int level)
        {
            return GetNeighbors(level).Prepend(this).MaxBy(c => Vector3.Dot(c.Position, line));
        }

        #endregion

        #region Neighbors

        /// <summary>
        /// Enumerates the cell neighbors at the same level as the current cell.
        /// </summary>
        public IEnumerable<Cell> GetNeighbors()
        {
            return GetNeighbors(Level);
        }

        /// <summary>
        /// Enumerates the cell neighbors at the given level.
        /// </summary>
        /// <param name="level">The level of the grid. Cannot be lower than <see cref="Level"/>:
        /// this cell does not exist there.</param>
        /// <remarks>
        /// There are six, or five for a pentagon. They come in order around the cell, clockwise seen from outside
        /// the sphere in Unity, so each one is also a neighbor of the next.
        /// </remarks>
        public IEnumerable<Cell> GetNeighbors(int level)
        {
            if (level < Level)
            {
                throw new ArgumentException("Cannot find neighbors at a level index lower than this cell", nameof(level));
            }

            // The poles have no directions of their own: go to the pentagons of the nearest ring,
            // and from each of them come back toward the pole until right next to it.
            if (Index == 0)
            {
                for (uint i = 10; i > 0; i -= 2)
                {
                    yield return new Cell(i).Approach(ChildType.Up, level);
                }
            }
            else if (Index == 1)
            {
                for (uint i = 3; i < 12; i += 2)
                {
                    yield return new Cell(i).Approach(ChildType.Down, level);
                }
            }
            else
            {
                // First the three in front (Up, Straight, Down), then around the back (Down, Straight, Up).
                yield return GetFrontNeighbor(ChildType.Up, level);
                yield return GetFrontNeighbor(ChildType.Straight, level);
                yield return GetFrontNeighbor(ChildType.Down, level);

                // A pentagon misses one neighbor at the back: Down on the southern ring, Up on the northern ring.
                bool root = IsPentagon;

                if (!(root && Index % 2 != 0))
                {
                    yield return GetBackNeighbor(ChildType.Down, level);
                }

                yield return GetBackNeighbor(ChildType.Straight, level);

                if (!(root && Index % 2 == 0))
                {
                    yield return GetBackNeighbor(ChildType.Up, level);
                }
            }
        }

        #endregion

        #region Grid structure

        /// <summary>
        /// Which child of its parent this cell is, or in other words: in which direction it lies from its parent.
        /// </summary>
        internal ChildType Direction => (ChildType)(Subindex % 3);

        /// <summary>
        /// The position of this cell among the cells that are new at its level: 0 for the first, 1 for the second, ...
        /// </summary>
        private uint Subindex
        {
            get
            {
                if (IsPentagon)
                {
                    throw new InvalidOperationException("Top-level cells don't have a subindex");
                }

                return Index - CountAtLevel(Level - 1);
            }
        }

        /// <summary>
        /// Whether this is the north or South Pole. Poles have no children, and no directions.
        /// </summary>
        private bool IsPolar => Index < 2;

        /// <summary>
        /// The cell of an earlier level that this cell is a child of.
        /// </summary>
        /// <remarks>
        /// This is not always the level right before: a cell of level 3 can have a parent of level 0.
        /// </remarks>
        public Cell GetParent()
        {
            if (Level == 0)
            {
                throw new InvalidOperationException("Cannot find parent of a top-level cell");
            }

            // Each parent has three children in a row. The + 2 skips the poles, which have none.
            return new Cell(Subindex / 3 + 2);
        }

        /// <summary>
        /// The other cell that this one lies halfway to: its parent's neighbor, one level up, in our direction.
        /// </summary>
        private Cell GetSecondParent()
        {
            if (Level == 0)
            {
                throw new InvalidOperationException("Cannot find parent of a top-level cell");
            }

            return GetParent().GetFrontNeighbor(Direction, Level - 1);
        }

        /// <summary>
        /// The child that this cell gets at the given level. A cell gets three new children at every level after its own.
        /// </summary>
        private Cell GetChild(ChildType direction, int level)
        {
            if (IsPolar)
            {
                throw new ArgumentException("Cannot find child of a polar cell");
            }

            // The reverse of GetParent(): three children per cell, not counting the poles.
            return new Cell((Index - 2) * 3 + (byte)direction, level - 1);
        }

        /// <summary>
        /// Moves toward the neighbor in the given direction, halving the remaining distance at every level.
        /// </summary>
        /// <param name="direction">The direction to move in.</param>
        /// <param name="levels">The number of steps. The result has a level this much higher than this cell.</param>
        /// <remarks>
        /// After the last step, the cell is right next to that neighbor. This is how a coarse cell
        /// finds out who touches it at a much finer level.
        /// It gives the same as taking the child in this direction, then the child of that child, and so on. But it
        /// calculates the result at once, without the steps in between.
        /// </remarks>
        private Cell Approach(ChildType direction, int levels)
        {
            if (levels == 0)
            {
                return this;
            }

            if (IsPolar)
            {
                throw new ArgumentException("Cannot find child of a polar cell");
            }

            // One GetChild() at level l, written out:   next = 3 * index + (direction - 4) + 10 * 4^l
            // Doing that n times, starting at level l, adds up to this formula:
            //   3^n * index + (direction - 4) * (3^n - 1) / 2 + 10 * 4^l * (4^n - 3^n)
            // Below, a is 3^n, n is levels, and the signs are swapped so that everything is subtracted from index * a.
            uint a = (uint)IntMath.Pow(3, (uint)levels);
            return new Cell(Index * a - (uint)((5 * (4 << (2 * Level)) * (a - (1 << (2 * levels))) - ((byte)direction - 4) * (a - 1)) / 2));
        }

        /// <summary>
        /// Keeps a number within 2 to 11, the ten pentagons around the middle: after 11 comes 2 again.
        /// </summary>
        private static uint Wrap(uint index)
        {
            return (index + 8) % 10 + 2;
        }

        /// <summary>
        /// The front neighbors that are already calculated. Item i holds, for the cells that are new at level i + 1,
        /// their three front neighbors at that level: the first number is the subindex, the second the direction.
        /// </summary>
        private static readonly List<Cell[,]> NeighborCache = [];

        /// <summary>
        /// The neighbor at the front of this cell, in one of the three directions, at the given level.
        /// </summary>
        /// <param name="direction">Up, Straight or Down.</param>
        /// <param name="level">The level of the grid. Cannot be lower than <see cref="Level"/>.</param>
        /// <remarks>
        /// The "front" is the side on which a cell gets its children. The other neighbors are at the back.
        /// The poles have no front, so they are not allowed here.
        /// </remarks>
        public Cell GetFrontNeighbor(ChildType direction, int level)
        {
            int thisLevel = Level;

            if (level < thisLevel)
            {
                throw new ArgumentException("Cannot find neighbor at a level index lower than this cell");
            }

            // Case 1: between the original 12 pentagons, where the numbering gives the answer.
            if (level == 0)
            {
                if (IsPolar)
                {
                    throw new ArgumentException("Cannot find neighbor of a polar cell");
                }

                // Straight: the next pentagon on the same ring.
                if (direction == ChildType.Straight)
                {
                    return new Cell(Wrap(Index + 2));
                }

                if ((Index % 2 == 0 && direction == ChildType.Up) || (Index % 2 == 1 && direction == ChildType.Down))
                {
                    // Up from the northern ring, or Down from the southern ring: a pole.
                    // Even is the northern ring, so 0, the North Pole. Odd gives 1, the South Pole.
                    return new Cell(Index % 2);
                }

                // Otherwise: the next pentagon on the other ring.
                return new Cell(Wrap(Index + 1));
            }

            if (level == thisLevel)
            {
                // Case 2: at the level where this cell is new. Its neighbors follow from those of its parent, one level
                // up. They are looked up in the cache, which is first filled up to our level if necessary.
                for (int cacheLevel = NeighborCache.Count + 1; cacheLevel <= thisLevel; cacheLevel++)
                {
                    Cell[,] cache = new Cell[30 << (2 * (cacheLevel - 1)), 3];

                    uint count = CountAtLevel(cacheLevel - 1);

                    for (uint j = 0; j < cache.GetLength(0); j++)
                    {
                        for (byte k = 0; k < 3; k++)
                        {
                            Cell cell = new(count + j);
                            ChildType dir = (ChildType)k;

                            // "first" is our parent. We lie halfway between it and its neighbor in direction thisDir.
                            ChildType thisDir = cell.Direction;
                            Cell first = cell.GetParent();

                            if (thisDir == dir)
                            {
                                // Keep going the way we came from our parent: that is the cell on our other side.
                                cache[j, k] = first.GetFrontNeighbor(dir, cacheLevel - 1);
                            }
                            else if (thisDir == dir.Flip())
                            {
                                // We are the Up child and look Down, or the reverse: between them is the Straight child.
                                cache[j, k] = first.GetFrontNeighbor(ChildType.Straight, cacheLevel);
                            }
                            else
                            {
                                // Left: Straight combined with Up or Down (call that one X). The Straight child looking X
                                // and the X child looking Straight see the same cell. It lies halfway between
                                // the parent's Straight neighbor and its X neighbor ("other").
                                if (dir == ChildType.Straight)
                                {
                                    dir = thisDir;
                                }

                                Cell other = first.GetFrontNeighbor(dir, cacheLevel - 1);

                                // Usually that is a child of "other". But directions turn at a polar seam (see IsPolarSeam()),
                                // and there it is a child of the parent's Straight neighbor.
                                if (other.IsPolarSeam() && (first.GetRoot() != other.GetRoot()))
                                {
                                    cache[j, k] = first
                                        .GetFrontNeighbor(ChildType.Straight, cacheLevel - 1)
                                        .GetFrontNeighbor(dir, cacheLevel);
                                }
                                else
                                {
                                    cache[j, k] = other.GetFrontNeighbor(dir.Flip(), cacheLevel);
                                }
                            }
                        }
                    }

                    NeighborCache.Add(cache);
                }

                return NeighborCache[thisLevel - 1][Subindex, (byte)direction];
            }

            // Case 3: at a finer level than our own. The closest cells in front are then our own new children.
            return GetChild(direction, level);
        }

        /// <summary>
        /// The pentagon that this cell descends from: parent of parent of parent, ... until level 0.
        /// </summary>
        private Cell GetRoot()
        {
            Cell cell = this;

            while (!cell.IsPentagon)
            {
                cell = cell.GetParent();
            }

            return cell;
        }

        /// <summary>
        /// The neighbor at the back of this cell, in one of the three directions, at the given level.
        /// </summary>
        /// <param name="direction">Whether to take the one at the Up-side, the Down-side or in the middle.</param>
        /// <param name="level">The level of the grid. Cannot be lower than <see cref="Level"/>.</param>
        /// <remarks>
        /// <para>
        /// The back is harder than the front, because this cell has no children there. The trick is always the same:
        /// find a cell on the other side that has us in FRONT of it, and come back from there toward us.
        /// </para>
        /// <para>
        /// "Approach" does the coming back. If level is our own level it takes zero steps and changes nothing.
        /// </para>
        /// </remarks>
        private Cell GetBackNeighbor(ChildType direction, int level)
        {
            int thisLevel = Level;

            if (level < thisLevel)
            {
                throw new ArgumentException("Cannot find neighbor at a level index lower than this cell");
            }

            if (thisLevel == 0)
            {
                if (IsPolar)
                {
                    throw new ArgumentException("Cannot find neighbor of a polar cell");
                }

                if (direction == ChildType.Straight)
                {
                    // The previous pentagon on the same ring has us as its Straight neighbor.
                    return new Cell(Wrap(Index - 2)).Approach(ChildType.Straight, level);
                }

                // The previous pentagon on the other ring. It is only on one side: the northern ring has it
                // at the Down-side, the southern ring at the Up-side. On the other side is nothing.
                bool north = Index % 2 == 0;
                bool down = direction == ChildType.Down;

                if (north != down)
                {
                    throw new InvalidOperationException("This top-level cell has no back neighbor in that direction");
                }

                return new Cell(Wrap(Index - 1)).Approach(direction.Flip(), level);
            }

            ChildType thisDir = Direction;

            // Our parent is behind us, and we are in direction thisDir from it.
            Cell first = GetParent();

            // At a finer level there are other cells in between: take the one closest to us.
            if (level != thisLevel)
            {
                first = first.GetChild(thisDir, thisLevel + 1).Approach(thisDir, level - thisLevel - 1);
            }

            // Exactly behind us, seen from our parent. For example: we are its Up child, so it is at our Down-side.
            if (thisDir == direction.Flip())
            {
                return first;
            }

            if (thisDir == ChildType.Straight)
            {
                // We are the Straight child and look back Up or Down. That is where our parent's Up and Down
                // children are, so the neighbor is in front of the cell found above.
                return first.GetFrontNeighbor(direction, level);
            }

            // Left: we are the Up or Down child, and look at the side where our parent has no children.
            // The cell there ("common") is a back neighbor of our parent. The neighbor
            // we want is one of its children, and which one depends on the polar seam.
            first = GetParent();

            ChildType other = thisDir.Flip();
            bool seam = IsPolarSeam();

            ChildType commonDir = thisDir;

            // A pentagon misses one of its back neighbors. The Straight one takes its place.
            if (first.IsPentagon && ((thisDir == ChildType.Down) != (first.Index % 2 == 0)))
            {
                commonDir = ChildType.Straight;
            }

            Cell common = first.GetBackNeighbor(commonDir, thisLevel - 1);

            if ((direction == ChildType.Straight) == seam)
            {
                return common
                    .GetFrontNeighbor(ChildType.Straight, thisLevel)
                    .Approach(seam ? thisDir : other, level - thisLevel);
            }

            return common
                .GetFrontNeighbor(seam ? thisDir : other, thisLevel)
                .Approach(ChildType.Straight, level - thisLevel);
        }

        /// <summary>
        /// Whether this cell is on a "polar seam": one of the lines from a pole to the pentagons of the nearest ring.
        /// The poles are too.
        /// </summary>
        /// <remarks>
        /// The descendants of one pentagon form a patch in which Up, Straight and Down keep the same meaning. Around a
        /// pole five patches meet, each turned with respect to the next. Crossing the line between two of them
        /// therefore changes what the directions mean, and the neighbor calculations have to correct for that.
        /// </remarks>
        private bool IsPolarSeam()
        {
            if (IsPentagon)
            {
                return IsPolar;
            }

            // We are on such a line if every step from the pentagon to here went in the same direction,
            // and that direction leads to a pole.
            ChildType dir = Direction;
            Cell cell = GetParent();

            while (!cell.IsPentagon)
            {
                if (cell.Direction != dir)
                {
                    return false;
                }

                cell = cell.GetParent();
            }

            return cell.GetFrontNeighbor(dir, 0).IsPolar;
        }

        #endregion

        #region Standard overrides

        /// <summary>
        /// Two cells are equal if they have the same number.
        /// </summary>
        public bool Equals(Cell other)
        {
            return Index == other.Index;
        }

        /// <summary>
        /// A number that lets dictionaries and hash sets find this cell quickly.
        /// </summary>
        public override int GetHashCode()
        {
            return unchecked((int)Index * 31);
        }

        /// <summary>
        /// The letter C and the number, for example C42.
        /// </summary>
        public override string ToString()
        {
            return $"C{Index}";
        }

        /// <summary>
        /// Whether the other object is a cell with the same number.
        /// </summary>
        public override bool Equals(object obj)
        {
            if (obj is Cell cell)
            {
                return Equals(cell);
            }

            return false;
        }

        /// <summary>
        /// Whether two cells have the same number.
        /// </summary>
        public static bool operator ==(Cell a, Cell b)
        {
            return a.Equals(b);
        }

        /// <summary>
        /// Whether two cells have different numbers.
        /// </summary>
        public static bool operator !=(Cell a, Cell b)
        {
            return !(a == b);
        }

        #endregion
    }
}