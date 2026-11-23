using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SwampDeepWaterBorder : MonoBehaviour
    {
        [SerializeField] private Texture2D _source;
        [SerializeField] private Sprite _reeds;
        private SpriteRenderer _wall;
        private GameObject _generated;
        private readonly List<Object> _resources = new List<Object>();
        private readonly List<Rect> _islands = new List<Rect>();
        private readonly Dictionary<SpriteRenderer, bool> _hiddenWalls = new Dictionary<SpriteRenderer, bool>();
        private readonly Dictionary<Collider2D, bool> _wallColliders = new Dictionary<Collider2D, bool>();
        private bool _dirty;
        private Tilemap _landMap;
        private Tilemap _shoreMap;
        private readonly HashSet<Vector3Int> _landCells = new HashSet<Vector3Int>();
        private Matrix4x4 _worldToLand;
        private int _landMinX, _landMaxX;
        private byte[] _terrainPixels;
        private int _pixelMinX, _pixelMinY, _pixelWidth, _pixelHeight;

        // 외곽 물가는 맵 밖으로 나가지 못하게 벽 레이어를 사용합니다.
        internal static bool IsShoreline(Collider2D collider)
        {
            if (collider is not EdgeCollider2D) return false;
            var border = collider.GetComponentInParent<SwampDeepWaterBorder>();
            return border != null && border._generated != null && collider.transform.parent == border._generated.transform;
        }

        public void RefreshShoreline() => _dirty = true;

        private void OnEnable() => Rebuild();
        private void OnValidate() => _dirty = true;
        private void Update()
        {
            if (_dirty) Rebuild();
        }

        private static Rect Floor(StageLabRoom room) => new Rect((Vector2)room.transform.position,
            (room.Center - (Vector2)room.transform.position) * 2f);

        private void Rebuild()
        {
            _dirty = false;
            Release();
            if (!gameObject.scene.IsValid() || _source == null || !_source.isReadable) return;
            var ownRoom = GetComponentInParent<StageLabRoom>();
            if (ownRoom == null) return;
            _wall = GetComponent<SpriteRenderer>();
            _wall.forceRenderingOff = true;
            var rooms = new List<StageLabRoom>();
            foreach (var border in FindObjectsByType<SwampDeepWaterBorder>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (border.gameObject.scene != gameObject.scene || border._source != _source) continue;
                var room = border.GetComponentInParent<StageLabRoom>();
                if (room != null && !rooms.Contains(room)) rooms.Add(room);
            }
            rooms.Sort((a, b) => a.Center.x.CompareTo(b.Center.x));
            if (rooms.Count == 0 || rooms[0] != ownRoom) return;
            Bounds wallBounds = _wall.bounds;
            // A single owner builds the complete four-room collision. The other
            // 23 wall components only suppress their original stone sprites.
            if (wallBounds.size.x <= wallBounds.size.y || wallBounds.center.y <= ownRoom.Center.y) return;
            foreach (var authored in FindObjectsByType<SwampAuthoredTilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (authored.gameObject.scene != gameObject.scene) continue;
                foreach (var map in authored.GetComponentsInChildren<Tilemap>(true))
                {
                    if (map.name == "00_Existing_Moss_Floor_Tiles") _landMap = map;
                    if (map.name == "03_Animated_Moss_Shore_Tiles") _shoreMap = map;
                }
            }
            // Collision follows the editable floor cells, including palette edits.
            // Keep the legacy boundary until the authored land has been loaded.
            if (_landMap == null) return;
            _worldToLand = _landMap.transform.worldToLocalMatrix;
            _landMinX = _landMap.cellBounds.xMin;
            _landMaxX = _landMap.cellBounds.xMax - 1;
            foreach (var cell in _landMap.cellBounds.allPositionsWithin)
                if (_landMap.HasTile(cell)) _landCells.Add(cell);
            BuildTerrainPixels();
            foreach (var room in rooms) _islands.Add(Floor(room));
            foreach (var room in rooms)
                foreach (var renderer in room.GetComponentsInChildren<SpriteRenderer>(true))
                    if (renderer.name == "Floor" || renderer.name.StartsWith("Swamp_MossFloor") ||
                        renderer.name.StartsWith("Swamp_MudFloor") || renderer.name.StartsWith("Swamp_ForestRoom") ||
                        renderer.name == "Wall surface" || renderer.name.StartsWith("Swamp_SolidWallCore") ||
                        renderer.name.StartsWith("Swamp_ThickWall"))
                    {
                        _hiddenWalls[renderer] = renderer.forceRenderingOff;
                        renderer.forceRenderingOff = true;
                    }
            foreach (var room in rooms)
                foreach (var collider in room.GetComponentsInChildren<Collider2D>(true))
                    if (collider.name.StartsWith("Wall_") || collider.name.StartsWith("Swamp_SolidWallCore") ||
                        collider.name.StartsWith("Swamp_ThickWall"))
                    {
                        _wallColliders[collider] = collider.enabled;
                        collider.enabled = false;
                    }
            Rect first = _islands[0], last = _islands[_islands.Count - 1];
            float left = first.xMin - 4f, right = last.xMax + 4f;
            float bottom = first.yMin, top = first.yMax;
            foreach (Rect island in _islands)
            {
                bottom = Mathf.Min(bottom, island.yMin);
                top = Mathf.Max(top, island.yMax);
            }
            foreach (var room in FindObjectsByType<StageLabRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (room.gameObject.scene != gameObject.scene || rooms.Contains(room)) continue;
                Rect other = Floor(room);
                if (other.yMax <= bottom || other.yMin >= top) continue;
                if (other.xMax <= first.xMin) left = Mathf.Max(left, (other.xMax + first.xMin) * 0.5f);
                if (other.xMin >= last.xMax) right = Mathf.Min(right, (other.xMin + last.xMax) * 0.5f);
            }
            // Stage-transition bridges extend beyond the midpoint between
            // rooms. Bound both sides along their full authored floor span.
            BoundsInt landBounds = _landMap.cellBounds;
            left = Mathf.Min(left, _landMap.CellToWorld(landBounds.min).x);
            right = Mathf.Max(right, _landMap.CellToWorld(landBounds.max).x);
            Rect region = Rect.MinMaxRect(left, bottom - 4f, right, top + 4f);

            _generated = new GameObject("Swamp land boundary collision", typeof(Grid));
            _generated.hideFlags = HideFlags.DontSave;
            _generated.transform.SetParent(transform, false);
            _generated.transform.position = new Vector3(region.xMin, region.yMin, wallBounds.center.z);
            _generated.transform.rotation = Quaternion.identity;
            Vector3 scale = transform.lossyScale;
            _generated.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            _generated.GetComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);
            // Art is authored in the persistent Swamp_Editable_Tilemaps prefab.
            // This component only removes legacy walls and supplies land collision.
            AddShoreCollision(region, ownRoom);
            if (Application.isPlaying)
                foreach (var room in rooms)
                    foreach (var grid in room.GetComponentsInChildren<NavGrid>())
                        if (grid.IsReady) grid.Rebuild();
        }

        private float LandDepth(Vector2 p)
        {
            Vector3 local = _worldToLand.MultiplyPoint3x4(p);
            if (_terrainPixels != null)
            {
                float px = local.x * 48f - 0.5f, py = local.y * 48f - 0.5f;
                int x0 = Mathf.FloorToInt(px), y0 = Mathf.FloorToInt(py);
                float top = Mathf.Lerp(PixelDepth(x0, y0), PixelDepth(x0 + 1, y0), px - x0);
                float bottom = Mathf.Lerp(PixelDepth(x0, y0 + 1), PixelDepth(x0 + 1, y0 + 1), px - x0);
                return Mathf.Lerp(top, bottom, py - y0) - 0.1f;
            }
            float x = local.x - 0.5f, y = local.y - 0.5f;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float a = Mathf.Lerp(CellDepth(ix, iy), CellDepth(ix + 1, iy), x - ix);
            float b = Mathf.Lerp(CellDepth(ix, iy + 1), CellDepth(ix + 1, iy + 1), x - ix);
            // A slight inset keeps the character's feet on the moss surface,
            // above the low bank and its animated foam.
            return Mathf.Lerp(a, b, y - iy) - 0.3f;
        }

        private void BuildTerrainPixels()
        {
            if (_shoreMap == null) return;
            BoundsInt bounds = _landMap.cellBounds;
            bounds.SetMinMax(Vector3Int.Min(bounds.min, _shoreMap.cellBounds.min),
                Vector3Int.Max(bounds.max, _shoreMap.cellBounds.max));
            _pixelMinX = bounds.xMin * 48;
            _pixelMinY = bounds.yMin * 48;
            _pixelWidth = bounds.size.x * 48;
            _pixelHeight = bounds.size.y * 48;
            _terrainPixels = new byte[_pixelWidth * _pixelHeight];
            foreach (Vector3Int cell in _landCells)
                for (int row = 0; row < 48; row++)
                    System.Array.Fill(_terrainPixels, (byte)1,
                        (cell.y * 48 + row - _pixelMinY) * _pixelWidth + cell.x * 48 - _pixelMinX, 48);
            foreach (Vector3Int cell in _shoreMap.cellBounds.allPositionsWithin)
            {
                var tile = _shoreMap.GetTile<SwampShoreAnimatedTile>(cell);
                if (tile == null) continue;
                for (int row = 0; row < 48; row++)
                {
                    long bits = tile.WalkableRow(row);
                    int start = (cell.y * 48 + row - _pixelMinY) * _pixelWidth + cell.x * 48 - _pixelMinX;
                    for (int col = 0; col < 48; col++)
                        _terrainPixels[start + col] = (byte)((bits >> col) & 1L);
                }
            }
        }

        private float PixelDepth(int x, int y)
        {
            x = Mathf.Clamp(x - _pixelMinX, 0, _pixelWidth - 1);
            y -= _pixelMinY;
            if (y < 0 || y >= _pixelHeight) return -1f;
            return _terrainPixels[y * _pixelWidth + x] == 1 ? 1f : -1f;
        }

        private float CellDepth(int x, int y)
        {
            // The entry/exit paths continue into the adjacent stage. Clamping
            // only x prevents an invisible cap across either existing doorway.
            x = Mathf.Clamp(x, _landMinX, _landMaxX);
            return _landCells.Contains(new Vector3Int(x, y, 0)) ? 1f : -1f;
        }

        private void AddShoreCollision(Rect region, StageLabRoom room)
        {
            var segments = new List<Vector2[]>();
            const float step = 0.125f;
            for (float y = region.yMin; y < region.yMax; y += step)
                for (float x = region.xMin; x < region.xMax; x += step)
                {
                    Vector2 a = new Vector2(x, y), b = new Vector2(x + step, y);
                    Vector2 c = new Vector2(x + step, y + step), e = new Vector2(x, y + step);
                    Triangle(a, b, c, segments);
                    Triangle(a, c, e, segments);
                }
            var links = new Dictionary<Vector2Int, List<int>>();
            for (int i = 0; i < segments.Count; i++)
                for (int j = 0; j < 2; j++)
                {
                    Vector2Int key = Key(segments[i][j]);
                    if (!links.TryGetValue(key, out var list)) links[key] = list = new List<int>();
                    list.Add(i);
                }
            int layer = gameObject.layer;
            foreach (var collider in room.GetComponentsInChildren<Collider2D>(true))
                if (collider.name.StartsWith("Wall_")) { layer = collider.gameObject.layer; break; }
            var used = new bool[segments.Count];
            for (int i = 0; i < segments.Count; i++)
            {
                if (used[i]) continue;
                var points = new List<Vector2>();
                Vector2 current = segments[i][0];
                int next = i;
                while (next >= 0)
                {
                    used[next] = true;
                    Vector2[] segment = segments[next];
                    points.Add(current - region.min);
                    current = Key(segment[0]) == Key(current) ? segment[1] : segment[0];
                    next = -1;
                    if (links.TryGetValue(Key(current), out var list))
                        foreach (int candidate in list) if (!used[candidate]) { next = candidate; break; }
                }
                points.Add(current - region.min);
                if (points.Count < 2) continue;
                var boundary = new GameObject("Deep water shoreline collision", typeof(EdgeCollider2D));
                boundary.hideFlags = HideFlags.DontSave;
                boundary.layer = layer;
                boundary.transform.SetParent(_generated.transform, false);
                var edge = boundary.GetComponent<EdgeCollider2D>();
                edge.points = points.ToArray();
                edge.edgeRadius = 0.025f;
            }
        }

        private void Triangle(Vector2 a, Vector2 b, Vector2 c, List<Vector2[]> output)
        {
            float da = LandDepth(a), db = LandDepth(b), dc = LandDepth(c);
            Vector2 first = Vector2.zero, second = Vector2.zero;
            int count = 0;
            Crossing(a, b, da, db, ref first, ref second, ref count);
            Crossing(b, c, db, dc, ref first, ref second, ref count);
            Crossing(c, a, dc, da, ref first, ref second, ref count);
            if (count == 2 && (first - second).sqrMagnitude > 0.000001f) output.Add(new[] { first, second });
        }

        private static void Crossing(Vector2 a, Vector2 b, float da, float db,
            ref Vector2 first, ref Vector2 second, ref int count)
        {
            if ((da >= 0f) == (db >= 0f)) return;
            Vector2 p = Vector2.Lerp(a, b, da / (da - db));
            if (count++ == 0) first = p; else second = p;
        }
        private static Vector2Int Key(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x * 1024f), Mathf.RoundToInt(p.y * 1024f));
        private void OnDisable() => Release();
        private void Release()
        {
            foreach (var entry in _wallColliders)
                if (entry.Key != null) entry.Key.enabled = entry.Value;
            _wallColliders.Clear();
            foreach (var entry in _hiddenWalls)
                if (entry.Key != null) entry.Key.forceRenderingOff = entry.Value;
            _hiddenWalls.Clear();
            if (_wall != null) _wall.forceRenderingOff = false;
            if (_generated != null)
            {
                _generated.SetActive(false);
                Dispose(_generated);
            }
            _generated = null;
            foreach (Object resource in _resources) Dispose(resource);
            _resources.Clear();
            _islands.Clear();
            _landCells.Clear();
            _landMap = null;
            _shoreMap = null;
            _terrainPixels = null;
        }
        private static void Dispose(Object value)
        {
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
