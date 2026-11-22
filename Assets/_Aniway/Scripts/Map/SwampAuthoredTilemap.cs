using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

namespace AniWay
{
    // Refresh serialized AnimatedTile data after importing or entering play.
    // Authored cells and palette edits are never rebuilt or overwritten.
    [ExecuteAlways]
    public sealed class SwampAuthoredTilemap : MonoBehaviour
    {
        private readonly Dictionary<Tilemap, int> _collisionLayouts = new Dictionary<Tilemap, int>();
        internal Tilemap LandTiles { get; private set; }

        private const string LandTilemapName = "00_Existing_Moss_Floor_Tiles";

        private void OnEnable()
        {
            foreach (var map in GetComponentsInChildren<Tilemap>(true))
            {
                map.animationFrameRate = 1000f / 150f;
                map.RefreshAllTiles();
                if (map.name == LandTilemapName) LandTiles = map;
                if (IsTerrain(map)) _collisionLayouts[map] = LayoutHash(map);
            }
            Tilemap.tilemapTileChanged += OnTilesChanged;
            RefreshCollision();
        }

        private void OnDisable()
        {
            Tilemap.tilemapTileChanged -= OnTilesChanged;
            _collisionLayouts.Clear();
        }

        private void OnTilesChanged(Tilemap map, Tilemap.SyncTile[] changes)
        {
            if (!IsTerrain(map) || !map.transform.IsChildOf(transform)) return;
            int hash = LayoutHash(map);
            if (_collisionLayouts.TryGetValue(map, out int previous) && previous == hash) return;
            _collisionLayouts[map] = hash;
            RefreshCollision();
        }

        private static bool IsTerrain(Tilemap map) => map.name == LandTilemapName ||
            map.name == "03_Animated_Moss_Shore_Tiles";

        private static int LayoutHash(Tilemap map)
        {
            unchecked
            {
                int hash = 17;
                foreach (var position in map.cellBounds.allPositionsWithin)
                {
                    TileBase tile = map.GetTile(position);
                    if (tile == null) continue;
                    hash = hash * 31 + position.GetHashCode();
                    hash = hash * 31 + tile.GetInstanceID();
                }
                return hash;
            }
        }

        private void RefreshCollision()
        {
            if (!gameObject.scene.IsValid()) return;
            foreach (var border in FindObjectsByType<SwampDeepWaterBorder>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (border.gameObject.scene == gameObject.scene) border.RefreshShoreline();
        }
    }
}
