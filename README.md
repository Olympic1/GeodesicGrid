# GeodesicGrid

A library that divides a sphere, such as a planet in Kerbal Space Program, into almost equal hexagonal cells.
You can store a value in each cell, ask for its neighbors, and find out which cell the mouse points at.

## Why not just latitude and longitude?

A grid of latitude and longitude has large tiles at the equator and tiny slivers at the poles. This grid looks like a
football instead: the cells are about the same size everywhere, and almost every cell has six neighbors.

"Almost", because a sphere cannot be covered with hexagons alone. There are always exactly **12 pentagons**, with five
neighbors. All other cells are hexagons.

## Levels: from coarse to fine

The grid starts with 12 points: the corners of an icosahedron, a shape of 20 equal triangles (a 20-sided die).
Every next level adds a point in the middle of each edge, and pushes it out to the surface of the sphere. That
divides each triangle into four:

```
        level 0                    level 1

           o                          o
          / \                        / \
         /   \                      /   \
        /     \                    x-----x          o = point that already existed
       /       \                  / \   / \         x = new point, halfway along an edge
      /         \                /   \ /   \
     o-----------o              o-----x-----o
```

| Level | Cells (`10 * 4^n + 2`) | Triangles (`20 * 4^n`) |
|------:|-----------------------:|-----------------------:|
|     0 |                     12 |                     20 |
|     1 |                     42 |                     80 |
|     2 |                    162 |                    320 |
|     3 |                    642 |                   1280 |
|     4 |                   2562 |                   5120 |
|     5 |                  10242 |                  20480 |

## Cells and triangles

They are two ways to look at the same points:

- A **triangle** has three points as its *corners*.
- A **cell** has one point as its *center*, and covers everything that is closer to it than to another point.

Around most points there are six triangles, so the cell is a hexagon. Around the first 12 there are five: the pentagons.

## The numbering

A cell is only a number (`Cell.Index`). Everything else is calculated from it.

| Number  | Cell                                                                        |
|---------|-----------------------------------------------------------------------------|
| 0       | North pole                                                                  |
| 1       | South pole                                                                  |
| 2 to 11 | The other 10 pentagons. Even: ring at 26.57° north. Odd: ring at 26.57° south |
| 12 to 41 | New at level 1                                                             |
| 42 to 161 | New at level 2, and so on                                                 |

Existing cells keep their number at every finer level. Only their size changes, and who their neighbors are.
That is why many methods ask for a `level`.

### Parents, children and directions

At every new level, each existing cell except the poles gets three **children**. They lie halfway to its three neighbors at
the **front**:

```
              Up
             /
            /
    parent o---- Straight
            \
             \
              Down
```

So each child has a parent, and lies in one of three directions from it (`ChildType`). For the pentagons, Up is toward the
north pole and Down toward the south pole. Because the children are numbered in the order Down, Straight, Up, simple
arithmetic gets you from parent to child and back:

- level 1 has the children of cell 2 (numbers 12, 13, 14), then of cell 3 (15, 16, 17), and so on;
- the parent of a cell is `(number - 12) / 3 + 2` at level 1. For other levels, replace 12 by the number of cells one level coarser.

The neighbors at the front are easy to find: that is where the children are. Those at the back take more work,
and so do cells near the poles, where the directions turn. That is what most of the code in `Cell.cs` is about.

## Which file does what?

| File | Purpose |
|------|---------|
| `Cell.cs` | A cell: position, neighbors, corners, and finding the cell at a direction |
| `ChildType.cs` | The three directions: Down, Straight, Up |
| `CellMap.cs` | One value per cell, for example a height |
| `CellSet.cs` | A yes or no per cell, for example "scanned" |
| `Triangle.cs` | A triangle, and finding which one a ray hits |
| `TriangleHit.cs` | The result of that search |
| `BoundsMap.cs` | Lowest and highest surface per triangle, to make that search fast |
| `IntMath.cs` | Power and logarithm for whole numbers |
| `EnumerableExtensions/` | Small general helpers for lists |
| `LicenseSentinel.cs` | Writes the license next to the DLL |
| `Tests/` | Automatic checks of all of the above. Not part of the DLL |

## Example

```csharp
const int level = 4;

// Give every cell a value: here the distance from the center of the planet to the surface.
var heights = new CellMap<float>(level, cell => 600000f);

// Which cell is in this direction from the center?
Cell cell = Cell.Containing(new Vector3(1, 0.5f, 0), level);
heights[cell] = 601000f;

// Who are its neighbors?
foreach (Cell neighbor in cell.GetNeighbors(level))
{
    heights[neighbor] = 600500f;
}

// Which cell does a ray hit? The BoundsMap has to be made again when the heights change.
var bounds = new BoundsMap(c => heights[c], level);
Cell? hit = Cell.Raycast(ray, level, bounds, c => heights[c], planetTransform);
```

## Good to know

- A "height" is always the distance from the **center** of the grid, not the height above sea level.
- Positions (`Cell.Position`) are on a sphere with radius 1. Multiply them by the height to get the real surface.
- Do not use the library from several threads at once: it stores positions and neighbors in shared lists.
- `Cell.ClearCache()` frees the memory of those lists.

## Building

See the explanation at the top of `Directory.Build.props`.

## Testing

```
dotnet test GeodesicGrid.sln
```

Or use the Test Explorer in Visual Studio. Run the tests after every change: they check, among other things, that

- every cell keeps its number and its place, because saved games depend on that;
- neighbors, parents and children agree with each other;
- `Containing` and `Raycast` give the same answer as trying every cell or triangle one by one.

To see how fast a raycast is, compared with the version before December 2026:

```
dotnet test GeodesicGrid.sln -c Release --filter TestCategory=Performance --logger "console;verbosity=detailed"
```

KSP has to be installed, just like for building, but it does not have to be running.

## License

BSD 2-Clause: see `GeodesicGrid-LICENSE.txt`.
