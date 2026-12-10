using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    [ExecuteAlways]
    [RequireComponent(typeof(Grid))]
    public sealed class SwampWallTilemap : MonoBehaviour
    {
        private const int TilePixels = 48;
        private const int AtlasColumns = 4;
        [SerializeField] private Texture2D _source;
        [SerializeField] private Texture2D _profileSource;
        [SerializeField] private Material _material;
        [SerializeField] private Vector4[] _roomBounds;
        private RectInt[] _rooms;

        private GameObject _generated;
        private Texture2D _pixels;
        private Texture2D _profilePixels;
        private readonly List<Tile> _tiles = new List<Tile>();
        private readonly List<Sprite> _sprites = new List<Sprite>();
        private bool _dirty;

        private static readonly Color32[] Palette =
        {
            new Color32(11,17,23,255), new Color32(17,25,33,255),
            new Color32(24,35,45,255), new Color32(34,47,58,255),
            new Color32(48,63,74,255), new Color32(67,82,91,255),
            new Color32(89,102,107,255), new Color32(112,125,124,255),
            new Color32(83,88,76,255), new Color32(112,116,99,255),
            new Color32(143,146,125,255), new Color32(177,178,152,255),
            new Color32(37,49,29,255), new Color32(55,69,37,255),
            new Color32(79,92,45,255), new Color32(107,119,60,255),
            new Color32(45,42,35,255), new Color32(66,60,47,255),
            new Color32(94,84,63,255), new Color32(123,111,83,255)
        };

        private void OnEnable() => Rebuild();
        private void OnValidate() => _dirty = true;
        private void Update()
        {
            if (_dirty) Rebuild();
        }

        private void Rebuild()
        {
            _dirty = false;
            if (!gameObject.scene.IsValid()) return;
            Release();
            if (_source == null || !_source.isReadable || _material == null || _roomBounds == null || _roomBounds.Length == 0)
            {
                Debug.LogError("Swamp walls need a readable atlas, a tile material, and room bounds.", this);
                return;
            }
            _rooms = new RectInt[_roomBounds.Length];
            for (int i = 0; i < _rooms.Length; i++)
            {
                Vector4 bounds = _roomBounds[i];
                _rooms[i] = new RectInt(Mathf.RoundToInt(bounds.x), Mathf.RoundToInt(bounds.y),
                    Mathf.RoundToInt(bounds.z), Mathf.RoundToInt(bounds.w));
                if (_rooms[i].width <= 0 || _rooms[i].height <= 0 ||
                    (i > 0 && _rooms[i].xMin < _rooms[i - 1].xMax))
                {
                    Debug.LogError("Swamp room bounds must be positive and ordered from left to right.", this);
                    return;
                }
            }

            GetComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);
            _generated = new GameObject("Cliffs (48px tiles)", typeof(Tilemap), typeof(TilemapRenderer));
            _generated.hideFlags = HideFlags.HideAndDontSave;
            _generated.transform.SetParent(transform, false);
            var map = _generated.GetComponent<Tilemap>();
            map.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
            var renderer = _generated.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = -3;
            MakeTiles();
            bool profiles = _profileSource != null && _profileSource.isReadable;
            if (profiles) MakeProfiles();
            Dictionary<Vector3Int, int> layout = BuildTileLayout(_rooms, profiles);
            var cells = new Vector3Int[layout.Count];
            var tiles = new TileBase[layout.Count];
            int index = 0;
            foreach (KeyValuePair<Vector3Int, int> entry in layout)
            {
                cells[index] = entry.Key;
                tiles[index++] = _tiles[entry.Value];
            }
            // Existing wall and gate colliders remain authoritative.
            map.SetTiles(cells, tiles);
            map.CompressBounds();
        }

        private void MakeTiles()
        {
            const int size = TilePixels * AtlasColumns;
            Color32[] source = _source.GetPixels32();
            var output = new Color32[size * size];
            for (int tile = 0; tile < 16; tile++)
            {
                int column = tile % AtlasColumns, row = 3 - tile / AtlasColumns;
                for (int y = 0; y < TilePixels; y++)
                    for (int x = 0; x < TilePixels; x++)
                    {
                        int sx = Mathf.Min(_source.width - 1, (int)((column + (x + 0.5f) / TilePixels) * _source.width / AtlasColumns));
                        int sy = Mathf.Min(_source.height - 1, (int)((row + (y + 0.5f) / TilePixels) * _source.height / AtlasColumns));
                        output[(row * TilePixels + y) * size + column * TilePixels + x] = PixelColor(source[sy * _source.width + sx]);
                    }
            }
            _pixels = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Swamp cliffs - native 48px atlas", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            _pixels.SetPixels32(output);
            _pixels.Apply(false, false);
            for (int i = 0; i < 16; i++)
            {
                var rect = new Rect(i % 4 * TilePixels, (3 - i / 4) * TilePixels, TilePixels, TilePixels);
                var sprite = Sprite.Create(_pixels, rect, new Vector2(0.5f, 0.5f), TilePixels, 0, SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                sprite.name = "Swamp cliff " + i;
                _sprites.Add(sprite);
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.hideFlags = HideFlags.HideAndDontSave;
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                // The south plateau lip belongs on the far edge, below its cliff face.
                if (i == 11) tile.transform = Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
                _tiles.Add(tile);
                Debug.Assert(sprite.rect.width == TilePixels && sprite.pixelsPerUnit == TilePixels, "Wall pixel scale changed.");
            }
        }

        private static Color32 PixelColor(Color32 source)
        {
            if (source.a < 128) return new Color32(0, 0, 0, 0);
            int best = int.MaxValue;
            Color32 color = Palette[0];
            foreach (Color32 candidate in Palette)
            {
                int r = source.r - candidate.r, g = source.g - candidate.g, b = source.b - candidate.b;
                int distance = r * r + g * g + b * b;
                if (distance >= best) continue;
                best = distance;
                color = candidate;
            }
            return color;
        }

        private void MakeProfiles()
        {
            const int height = TilePixels * 3;
            var source = _profileSource.GetPixels32();
            var output = new Color32[TilePixels * 4 * height];
            for (int column = 0; column < 4; column++)
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < TilePixels; x++)
                    {
                        int sx = Mathf.Min(_profileSource.width - 1, (int)((column + (x + 0.5f) / TilePixels) * _profileSource.width / 4));
                        int sy = Mathf.Min(_profileSource.height - 1, (int)((y + 0.5f) * _profileSource.height / height));
                        output[y * TilePixels * 4 + column * TilePixels + x] = PixelColor(source[sy * _profileSource.width + sx]);
                    }
            _profilePixels = new Texture2D(TilePixels * 4, height, TextureFormat.RGBA32, false)
            {
                name = "Continuous cliff profiles (48 x 144)", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            _profilePixels.SetPixels32(output);
            _profilePixels.Apply(false, false);
            for (int i = 0; i < 4; i++)
            {
                var sprite = Sprite.Create(_profilePixels, new Rect(i * TilePixels, 0, TilePixels, height),
                    new Vector2(0.5f, 1f / 6f), TilePixels, 0, SpriteMeshType.FullRect);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                _sprites.Add(sprite);
            }
            for (int i = 0; i < 8; i++)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.hideFlags = HideFlags.HideAndDontSave;
                tile.sprite = _sprites[16 + i % 4];
                tile.colliderType = Tile.ColliderType.None;
                if (i >= 4) tile.transform = Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
                _tiles.Add(tile);
            }
        }

        internal static Dictionary<Vector3Int, int> BuildTileLayout(RectInt[] rooms, bool profiles)
        {
            HashSet<Vector3Int> walls = BuildWallCells(rooms);
            var layout = new Dictionary<Vector3Int, int>();
            foreach (Vector3Int cell in walls) layout[cell] = ChooseTile(cell, walls, rooms);
            if (!profiles) return layout;
            foreach (RectInt room in rooms)
                for (int x = room.xMin; x < room.xMax; x++)
                {
                    var north = new Vector3Int(x, room.yMax, 0);
                    var south = new Vector3Int(x, room.yMin - 1, 0);
                    layout[north] = 16 + Variation(north);
                    layout[south] = 20 + Variation(south);
                    for (int row = 1; row < 3; row++)
                    {
                        layout.Remove(north + Vector3Int.up * row);
                        layout.Remove(south + Vector3Int.down * row);
                    }
                }
            return layout;
        }

        internal static HashSet<Vector3Int> BuildWallCells(RectInt[] rooms)
        {
            var walls = new HashSet<Vector3Int>();
            foreach (RectInt room in rooms)
                for (int y = room.yMin - 3; y < room.yMax + 3; y++)
                    for (int x = room.xMin - 3; x < room.xMax + 3; x++)
                    {
                        var cell = new Vector3Int(x, y, 0);
                        if (!IsWalkable(cell, rooms)) walls.Add(cell);
                    }
            return walls;
        }

        internal static bool IsWalkable(Vector3Int cell, RectInt[] rooms)
        {
            if (cell.y >= -1 && cell.y < 2 && cell.x >= rooms[0].xMin - 3 && cell.x < rooms[rooms.Length - 1].xMax + 3) return true;
            foreach (RectInt room in rooms)
                if (room.Contains(new Vector2Int(cell.x, cell.y))) return true;
            return false;
        }

        internal static int ChooseTile(Vector3Int cell, HashSet<Vector3Int> walls, RectInt[] rooms)
        {
            if (IsWalkable(cell + Vector3Int.down, rooms)) return 2;
            if (IsWalkable(cell + Vector3Int.up, rooms)) return 3;
            if (IsWalkable(cell + Vector3Int.right, rooms)) return 4;
            if (IsWalkable(cell + Vector3Int.left, rooms)) return 5;
            if (IsWalkable(cell + new Vector3Int(1, -1, 0), rooms)) return 6;
            if (IsWalkable(cell + new Vector3Int(-1, -1, 0), rooms)) return 7;
            if (IsWalkable(cell + new Vector3Int(1, 1, 0), rooms)) return 8;
            if (IsWalkable(cell + new Vector3Int(-1, 1, 0), rooms)) return 9;
            if (!walls.Contains(cell + Vector3Int.up)) return 10;
            if (!walls.Contains(cell + Vector3Int.down)) return 11;
            if (!walls.Contains(cell + Vector3Int.left)) return 12;
            if (!walls.Contains(cell + Vector3Int.right)) return 13;
            switch (Variation(cell))
            {
                case 0: return 0;
                case 1: return 1;
                case 2: return 14;
                default: return 15;
            }
        }

        private static int Variation(Vector3Int cell)
        {
            uint hash = unchecked((uint)(cell.x * 73856093 ^ cell.y * 19349663));
            hash ^= hash >> 16;
            hash = unchecked(hash * 0x7feb352du);
            hash ^= hash >> 15;
            return (int)(hash % 4);
        }

        private void OnDisable() => Release();
        private void Release()
        {
            if (_generated != null) Dispose(_generated);
            _generated = null;
            foreach (Tile tile in _tiles) Dispose(tile);
            foreach (Sprite sprite in _sprites) Dispose(sprite);
            _tiles.Clear();
            _sprites.Clear();
            if (_pixels != null) Dispose(_pixels);
            if (_profilePixels != null) Dispose(_profilePixels);
            _pixels = null;
            _profilePixels = null;
        }

        private static void Dispose(Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
