# Editable desert terrain (48 x 48)

Open `Desert_48px_Tile_Palette.prefab` in Window > 2D > Tile Palette. The scene contains `Desert_Editable_48px`, with four editable layers per room. Tiles are reusable original 48px sand, cliff and detail assets; no whole-map background image is used.

| Layer | Sorting order | Purpose |
| --- | ---: | --- |
| Sand floor | -40 | Continuous walkable sand and doorway floor |
| Ground details | -30 | Pebbles, grass, bones; no collision |
| Cliff back | -20 | Three-tile north cliffs, side faces and exterior ground |
| Actors and obstacles | 1000 - round(feet Y * 32) | Temporary SortingGroups preserve internal actor/FX order |
| Foreground rim | 2000 | The near edge of the southern wall |

`DesertDepthSorting` affects only these four desert rectangles, restores actors when they leave, and removes temporary groups when disabled. Existing colliders provide the foot positions, including the original sibling colliders beneath the replacement obstacle art. Actor prefabs and global sorting settings are unchanged.

The original four room sizes, all placed obstacles/colliders, doors, arrival/spawn points and camera limits are preserved. The old procedural `DesertRoomTiles` components remain disabled for review; the terrain is saved as native Tilemaps, not rebuilt on startup. Six centered obstacle sprite imports retain the original PNG pixels and fit the eight existing obstacle footprints. Sixteen empty sprite overrides on the placed desert prefabs were removed to restore their original images.

The source `Pit48` pack remains intact. Its tiles can be painted directly from this palette. Terrain colliders remain the original authored scene colliders.
