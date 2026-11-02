using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>시험 화면: 길찾기 격자(NavGrid)의 BFS 거리 지도를 Game 창 바닥에 칠한다. F9로 켜고 끈다(처음엔 꺼짐 — Mac은 fn+F9).
    /// 칸 색: 플레이어까지 걸음 수가 작을수록(가까울수록) 진한 파랑, 막힌 칸(벽)은 빨강, 닿을 수 없는 칸은 칠하지 않는다. 칸 가운데에 걸음 수.
    /// 그리는 법: 칸 하나 = 그림(텍스처) 한 픽셀. 격자 크기(시험 방은 26 × 16)의 작은 그림에 칸 색을 칠하고, 1픽셀이 1칸이 되게 늘려 바닥에 깐다.
    /// 지도를 읽기만 한다 — 적이 쓰는 것과 같은 지도다.</summary>
    public class NavGridView : MonoBehaviour
    {
        [SerializeField] NavGrid _grid;
        [Tooltip("그림 순서. 벽(−3)보다 위, 예고(−1)·적 몸(0)보다 아래")]
        [SerializeField] int _sortingOrder = -2;
        [SerializeField] Color _nearColor = new Color(0.2f, 0.55f, 1f, 0.6f);    // 걸음 수 0(플레이어 칸)
        [SerializeField] Color _farColor = new Color(0.2f, 0.55f, 1f, 0.06f);    // 가장 먼 칸
        [SerializeField] Color _wallColor = new Color(1f, 0.25f, 0.2f, 0.55f);   // 막힌 칸
        [Tooltip("칸 가운데에 걸음 수를 쓴다")]
        [SerializeField] bool _numbers = true;
        [SerializeField] int _fontSize = 15;                                       // 1080p 기준 픽셀

        bool _show;
        Transform _player;
        Texture2D _texture;
        Color32[] _pixels;
        SpriteRenderer _renderer;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame) _show = !_show;
        }

        // 적이 움직인 뒤(LateUpdate)에 지도를 칠한다
        void LateUpdate()
        {
            if (_renderer != null) _renderer.enabled = _show;
            if (!_show || _grid == null || !_grid.IsReady) return;
            if (_player == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go != null) _player = go.transform;
            }
            // 모든 적이 플레이어를 직접 보면 아무도 지도를 쓰지 않아 옛 지도가 남는다 → 여기서도 최신으로(같은 칸이면 바로 끝난다)
            if (_player != null) _grid.UpdateField(_player.position);
            if (_texture == null) CreateMap();
            Paint();
        }

        // 격자 크기의 그림 한 장과, 그것을 바닥에 깔 스프라이트를 만든다
        void CreateMap()
        {
            _texture = new Texture2D(_grid.Cols, _grid.Rows, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,           // 픽셀 사이를 섞지 않는다 → 칸 경계가 또렷하다
                wrapMode = TextureWrapMode.Clamp,
            };
            _pixels = new Color32[_grid.Cols * _grid.Rows];
            // 1m에 들어가는 픽셀 수(Pixels Per Unit) = 1 ÷ 칸 크기 → 1픽셀이 1칸. 기준점은 왼쪽 아래 모서리.
            // FullRect: 투명한 칸도 잘라 내지 않고 그림 전체를 네모 하나로 그린다
            var sprite = Sprite.Create(_texture, new Rect(0f, 0f, _grid.Cols, _grid.Rows), Vector2.zero,
                1f / _grid.CellSize, 0, SpriteMeshType.FullRect);
            var go = new GameObject("NavGridMap");
            go.transform.SetParent(transform, false);
            go.transform.position = _grid.Origin;
            _renderer = go.AddComponent<SpriteRenderer>();
            _renderer.sprite = sprite;
            _renderer.sortingOrder = _sortingOrder;
        }

        // 칸마다 색을 정해 그림에 한 번에 칠한다(픽셀 번호 = x + y × 가로 칸 수 — 격자의 칸 번호와 같다)
        void Paint()
        {
            int max = 1;
            for (int y = 0; y < _grid.Rows; y++)
                for (int x = 0; x < _grid.Cols; x++) max = Mathf.Max(max, _grid.StepsAt(x, y));
            for (int y = 0; y < _grid.Rows; y++)
                for (int x = 0; x < _grid.Cols; x++) _pixels[x + y * _grid.Cols] = CellColor(x, y, max);
            _texture.SetPixels32(_pixels);
            _texture.Apply();
        }

        Color CellColor(int x, int y, int max)
        {
            if (_grid.IsBlocked(x, y)) return _wallColor;
            int steps = _grid.StepsAt(x, y);
            if (steps < 0) return Color.clear;                              // 닿을 수 없는 칸
            return Color.Lerp(_nearColor, _farColor, (float)steps / max);   // 0이면 진하게, 멀수록 옅게
        }

        // 칸 가운데에 걸음 수(글자는 IMGUI로 그 위에 쓴다)
        void OnGUI()
        {
            if (!_show || !_numbers || _texture == null || Event.current.type != EventType.Repaint) return;
            var cam = Camera.main;
            if (cam == null) return;
            var color = new Color(1f, 1f, 1f, 0.7f);
            for (int y = 0; y < _grid.Rows; y++)
            {
                for (int x = 0; x < _grid.Cols; x++)
                {
                    int steps = _grid.StepsAt(x, y);
                    if (steps >= 0) DebugGui.TextAt(DebugGui.ToGui(cam, _grid.CellCenter(x, y)), steps.ToString(), color, _fontSize);
                }
            }
        }

        void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }
    }
}
