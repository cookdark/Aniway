using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SwampCliffWall : MonoBehaviour
    {
        private const int TilePixels = 48;
        private const int ProfileHeight = 144;
        private const float ProfileFraction = 0.815f;
        [SerializeField] private Texture2D _source;
        [SerializeField] private int _edge = -1;
        private GameObject _generated;
        private SpriteRenderer _surface;
        private readonly List<Object> _resources = new List<Object>();
        private bool _dirty;

        private void OnEnable() => Rebuild();
        private void OnValidate() => _dirty = true;
        private void Update()
        {
            if (_dirty) Rebuild();
        }

        private static Rect Floor(StageLabRoom room)
        {
            Vector2 size = (room.Center - (Vector2)room.transform.position) * 2f;
            return new Rect((Vector2)room.transform.position, size);
        }

        private void Rebuild()
        {
            _dirty = false;
            Release();
            if (!gameObject.scene.IsValid() || _source == null || !_source.isReadable) return;
            var room = GetComponentInParent<StageLabRoom>();
            if (room == null) return;
            _surface = GetComponent<SpriteRenderer>();
            Bounds original = _surface.bounds;
            Rect floor = Floor(room);
            int edge = _edge >= 0 ? _edge : original.size.x > original.size.y
                ? (original.center.y > room.Center.y ? 0 : 1)
                : (original.center.x < room.Center.x ? 2 : 3);

            float leftPadding = 3f, rightPadding = 3f;
            foreach (var other in FindObjectsByType<StageLabRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (other == room || other.gameObject.scene != gameObject.scene) continue;
                Rect adjacent = Floor(other);
                if (adjacent.yMax <= floor.yMin || adjacent.yMin >= floor.yMax) continue;
                if (adjacent.xMax <= floor.xMin)
                    leftPadding = Mathf.Min(leftPadding, (floor.xMin - adjacent.xMax) * 0.5f);
                if (adjacent.xMin >= floor.xMax)
                    rightPadding = Mathf.Min(rightPadding, (adjacent.xMin - floor.xMax) * 0.5f);
            }
            float left = floor.xMin - leftPadding, right = floor.xMax + rightPadding;
            float bottom = floor.yMin - 3f, top = floor.yMax + 2.75f;
            Rect visual;
            if (edge == 0)
                visual = Rect.MinMaxRect(left, original.min.y, right, top);
            else if (edge == 1)
                visual = Rect.MinMaxRect(left, bottom, right, original.max.y);
            else
            {
                // Preserve the exact two ends facing each gate opening.
                float yMin = original.min.y < floor.yMin ? bottom : original.min.y;
                float yMax = original.max.y > floor.yMax ? top : original.max.y;
                visual = edge == 2
                    ? Rect.MinMaxRect(left, yMin, original.max.x, yMax)
                    : Rect.MinMaxRect(original.min.x, yMin, right, yMax);
            }
            int pixelWidth = Mathf.RoundToInt(visual.width * TilePixels);
            int pixelHeight = Mathf.RoundToInt(visual.height * TilePixels);
            if (pixelWidth < 1 || pixelHeight < 1) return;
            int columns = Mathf.CeilToInt(pixelWidth / (float)TilePixels);
            int rows = Mathf.CeilToInt(pixelHeight / (float)TilePixels);

            _generated = new GameObject("Swamp pit wall - 48px Grid", typeof(Grid));
            _generated.hideFlags = HideFlags.DontSave;
            _generated.layer = gameObject.layer;
            _generated.transform.SetParent(transform, false);
            _generated.transform.position = new Vector3(visual.xMin, visual.yMin, original.center.z);
            _generated.transform.rotation = Quaternion.identity;
            Vector3 scale = transform.lossyScale;
            _generated.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            _generated.GetComponent<Grid>().cellSize = new Vector3(1f, 1f, 0f);
            var child = new GameObject("Hand-painted swamp cliff Tilemap (48 x 48)", typeof(Tilemap), typeof(TilemapRenderer));
            child.hideFlags = HideFlags.DontSave;
            child.layer = gameObject.layer;
            child.transform.SetParent(_generated.transform, false);
            var map = child.GetComponent<Tilemap>();
            var renderer = child.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = _surface.sharedMaterial;
            renderer.sortingLayerID = _surface.sortingLayerID;
            renderer.sortingOrder = _surface.sortingOrder + (edge < 2 ? 1 : 0);
            map.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

            // One atlas per wall; each sprite is exactly 48 x 48 at 48 PPU.
            int atlasWidth = columns * TilePixels, atlasHeight = rows * TilePixels;
            var pixels = new Color32[atlasWidth * atlasHeight];
            Color32[] source = _source.GetPixels32();
            int worldX = Mathf.RoundToInt(visual.xMin * TilePixels);
            int worldY = Mathf.RoundToInt(visual.yMin * TilePixels);
            for (int y = 0; y < pixelHeight; y++)
                for (int x = 0; x < pixelWidth; x++)
                    pixels[y * atlasWidth + x] = Paint(source, edge, x, y, pixelWidth, pixelHeight, worldX, worldY);
            var texture = new Texture2D(atlasWidth, atlasHeight, TextureFormat.RGBA32, false)
            {
                name = "Swamp pit wall native 48px atlas", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            _resources.Add(texture);
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    var sprite = Sprite.Create(texture, new Rect(x * TilePixels, y * TilePixels, TilePixels, TilePixels),
                        new Vector2(0.5f, 0.5f), TilePixels, 0, SpriteMeshType.FullRect);
                    sprite.name = "Swamp pit tile " + x + "," + y;
                    sprite.hideFlags = HideFlags.HideAndDontSave;
                    var tile = ScriptableObject.CreateInstance<Tile>();
                    tile.hideFlags = HideFlags.HideAndDontSave;
                    tile.sprite = sprite;
                    tile.colliderType = Tile.ColliderType.None;
                    _resources.Add(tile);
                    _resources.Add(sprite);
                    map.SetTile(new Vector3Int(x, y, 0), tile);
                }
            map.CompressBounds();
            _surface.forceRenderingOff = true;
        }

        private Color32 Paint(Color32[] source, int edge, int x, int y, int width, int height, int worldX, int worldY)
        {
            int gx = worldX + x, gy = worldY + y;
            int column = Mod(Mathf.FloorToInt(gx / (float)TilePixels), 4);
            int px = Mod(gx, TilePixels);
            if (edge == 0)
            {
                int py = Mathf.Clamp(Mathf.FloorToInt(y * ProfileHeight / (float)height), 0, ProfileHeight - 1);
                return Sample(source, column, px, py, false);
            }
            if (edge == 1)
            {
                int depth = height - 1 - y;
                int py = depth < TilePixels ? TilePixels - 1 - depth : Mod(gy, 18);
                return Sample(source, column, px, py, true);
            }

            int distance = edge == 2 ? width - 1 - x : x;
            // Broad soil shoulders and a shaded inner face form the pit sides.
            float bend = Mathf.Sin(gy * 0.051f) * 3f + Mathf.Sin(gy * 0.117f) * 2f;
            int faceWidth = 24 + Mathf.RoundToInt(bend);
            if (distance < faceWidth)
            {
                Color32 rock = Sample(source, Mod(Mathf.FloorToInt(gy / 72f), 4),
                    Mathf.Clamp(distance * TilePixels / faceWidth, 0, TilePixels - 1), 24 + Mod(gy, 80), false);
                float shade = Mathf.Lerp(0.6f, 1f, distance / (float)faceWidth);
                rock.r = (byte)(rock.r * shade);
                rock.g = (byte)(rock.g * shade);
                rock.b = (byte)(rock.b * shade);
                return rock;
            }
            return Sample(source, Mod(Mathf.FloorToInt(gy / (float)TilePixels), 4), Mod(gx, TilePixels), Mod(gy, 18), true);
        }

        private Color32 Sample(Color32[] source, int column, int x, int y, bool foreground)
        {
            float strip = _source.width / 4f;
            int sx = Mathf.Clamp(Mathf.FloorToInt(column * strip + 3f + (x + 0.5f) * (strip - 6f) / TilePixels), 0, _source.width - 1);
            int split = Mathf.RoundToInt(_source.height * ProfileFraction);
            float fromTop = foreground
                ? split + (TilePixels - 0.5f - y) * (_source.height - split) / TilePixels
                : (ProfileHeight - 0.5f - y) * split / ProfileHeight;
            int sy = Mathf.Clamp(_source.height - 1 - Mathf.FloorToInt(fromTop), 0, _source.height - 1);
            Color32 color = source[sy * _source.width + sx];
            if (color.a < 128) return new Color32(0, 0, 0, 0);
            color.a = 255;
            return color;
        }

        private static int Mod(int value, int modulus) => (value % modulus + modulus) % modulus;
        private void OnDisable() => Release();
        private void Release()
        {
            if (_surface != null) _surface.forceRenderingOff = false;
            if (_generated != null) Dispose(_generated);
            _generated = null;
            foreach (Object resource in _resources) Dispose(resource);
            _resources.Clear();
        }

        private static void Dispose(Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
