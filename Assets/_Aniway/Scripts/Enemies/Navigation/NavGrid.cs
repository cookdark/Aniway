using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>방 하나의 길찾기 격자(D1-B2: BFS 거리 지도).
    /// 1) 방을 칸으로 나누고, 벽이나 늪 콜라이더가 겹치는 칸을 '막힌 칸'으로 표시한다.
    /// 2) 플레이어가 있는 칸을 0으로 두고 너비 우선 탐색(BFS)으로 모든 칸에 '플레이어까지 걸음 수'를 적는다.
    /// 3) 적은 이웃 칸 중 숫자가 더 작은 칸으로 가면 벽을 돌아서 플레이어에게 온다(물러날 때는 더 큰 칸으로).
    /// 4) 몸 크기: 벽에서 출발하는 BFS로 칸마다 '벽까지 거리'를 한 번 구한다. 몸이 안 들어가는 칸은 그 몸에게 막힌 칸이다.
    /// 필요한 '벽까지 거리'가 같은 몸끼리 거리 지도 하나를 같이 쓴다. 방(또는 시험 씬)마다 하나 두고 크기를 방에 맞춘다.</summary>
    public class NavGrid : MonoBehaviour
    {
        const int Unreached = -1;   // 아직 숫자가 없는 칸(막힌 칸, 닿을 수 없는 칸)

        [Tooltip("격자가 덮는 넓이(m). 이 오브젝트 위치가 가운데")]
        [SerializeField] Vector2 _size = new Vector2(24f, 14f);
        [Tooltip("칸 한 변(m). 타일 한 칸과 맞춘다")]
        [SerializeField] float _cellSize = 1f;
        [Tooltip("늪 외에 막힌 칸으로 칠 층 (Wall)")]
        [SerializeField] LayerMask _wallLayers;
        [Tooltip("칸 가장자리에 살짝 닿기만 한 벽은 무시하려고 검사 상자를 이만큼 줄인다(m)")]
        [SerializeField] float _edgeMargin = 0.05f;
        [Tooltip("씬 창에서 이 오브젝트를 고르면 칸마다 숫자를 보여 준다(플레이 중)")]
        [SerializeField] bool _showNumbers = true;

        // 이웃 8칸: 상하좌우 4칸 다음에 대각선 4칸
        static readonly Vector2Int[] Neighbors =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1),
        };

        /// <summary>켜져 있는 격자 전부. 적이 자기 자리를 덮는 격자를 찾는다.</summary>
        static readonly List<NavGrid> All = new List<NavGrid>();

        int _cols, _rows;
        Vector2 _origin;                   // 격자 왼쪽 아래 모서리(월드 좌표)
        bool[] _blocked;                   // 칸 번호 = x + y × _cols
        int[] _wallSteps;                  // 칸마다 벽까지 거리(칸 수): 막힌 칸 0, 그 둘레 1, 그다음 2 …
        readonly Dictionary<int, int[]> _fields = new Dictionary<int, int[]>();          // 필요한 벽까지 거리 → 칸마다 플레이어까지 걸음 수
        readonly Dictionary<int, Vector2Int> _goals = new Dictionary<int, Vector2Int>(); // 필요한 벽까지 거리 → 그 지도를 만든 플레이어 칸
        readonly Queue<int> _queue = new Queue<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        /// <summary>position을 덮는 격자. 없으면 null(그 적은 직선으로만 다가간다).</summary>
        public static NavGrid Find(Vector2 position)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Contains(position)) return All[i];
            return null;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start() => Rebuild();

        /// <summary>칸을 다시 나누고 막힌 칸을 다시 읽는다. 벽이 생기거나 없어지면 부른다.</summary>
        [ContextMenu("벽 다시 읽기")]
        public void Rebuild()
        {
            _cellSize = Mathf.Max(0.1f, _cellSize);
            _cols = Mathf.Max(1, Mathf.CeilToInt(_size.x / _cellSize));
            _rows = Mathf.Max(1, Mathf.CeilToInt(_size.y / _cellSize));
            _origin = (Vector2)transform.position - new Vector2(_cols, _rows) * (_cellSize * 0.5f);
            _blocked = new bool[_cols * _rows];

            Physics2D.SyncTransforms();                                     // 방금 옮긴 벽도 검사에 잡히게
            Vector2 box = Vector2.one * Mathf.Max(0.01f, _cellSize - _edgeMargin * 2f);
            int blockedLayers = _wallLayers.value | SwampTerrain.Mask;
            for (int y = 0; y < _rows; y++)
                for (int x = 0; x < _cols; x++)
                    _blocked[x + y * _cols] = Physics2D.OverlapBox(CenterOf(x, y), box, 0f, blockedLayers) != null;

            ComputeWallSteps();
            _fields.Clear();                                                // 거리 지도는 다음에 새로 만든다
            _goals.Clear();
        }

        // 벽에서 출발하는 BFS: 막힌 칸을 먼저 큐에 넣고, 격자 가장자리 칸(바깥도 벽으로 친다)을 넣은 뒤 둘레 8칸으로 퍼뜨린다.
        // 큐에 작은 숫자부터 들어가므로 처음 적힌 숫자가 곧 가장 가까운 벽까지의 거리다
        void ComputeWallSteps()
        {
            _wallSteps = new int[_cols * _rows];
            for (int i = 0; i < _wallSteps.Length; i++) _wallSteps[i] = _blocked[i] ? 0 : Unreached;
            _queue.Clear();
            for (int i = 0; i < _wallSteps.Length; i++)
                if (_blocked[i]) _queue.Enqueue(i);
            for (int y = 0; y < _rows; y++)
            {
                for (int x = 0; x < _cols; x++)
                {
                    int i = x + y * _cols;
                    if (_blocked[i] || (x > 0 && y > 0 && x < _cols - 1 && y < _rows - 1)) continue;
                    _wallSteps[i] = 1;
                    _queue.Enqueue(i);
                }
            }
            while (_queue.Count > 0)
            {
                int cur = _queue.Dequeue();
                foreach (Vector2Int step in Neighbors)
                {
                    int nx = cur % _cols + step.x, ny = cur / _cols + step.y;
                    if (!Inside(nx, ny) || _wallSteps[nx + ny * _cols] != Unreached) continue;
                    _wallSteps[nx + ny * _cols] = _wallSteps[cur] + 1;
                    _queue.Enqueue(nx + ny * _cols);
                }
            }
        }

        /// <summary>몸 중심에서 벽까지 clearance(m)가 필요할 때 칸의 '벽까지 거리'가 얼마여야 하나.
        /// 벽까지 거리 n인 칸의 가운데는 벽에서 (n − 0.5)칸 떨어져 있다. 예: 칸 1m, clearance 0.5m → 1 / 1.5m → 2.</summary>
        public int WallStepsFor(float clearance) => Mathf.Max(1, Mathf.CeilToInt(clearance / _cellSize + 0.5f - 0.001f));

        // 읽기 전용 — 시험 화면의 거리 지도 표시(NavGridView)가 칸을 칠할 때 쓴다
        /// <summary>칸을 나눈 뒤인가(Start에서 나눈다).</summary>
        public bool IsReady => _blocked != null;
        public int Cols => _cols;
        public int Rows => _rows;
        public float CellSize => _cellSize;
        /// <summary>격자 왼쪽 아래 모서리(월드 좌표).</summary>
        public Vector2 Origin => _origin;
        public bool IsBlocked(int x, int y) => Inside(x, y) && _blocked[x + y * _cols];
        /// <summary>그 칸에서 플레이어까지 걸음 수(wallSteps 크기의 지도). 숫자가 없으면(막힌 칸·몸이 안 들어가는 칸·닿을 수 없는 칸) −1.</summary>
        public int StepsAt(int x, int y, int wallSteps = 1) => DistAt(x, y, wallSteps);
        public Vector2 CellCenter(int x, int y) => CenterOf(x, y);
        public Vector2Int CellAt(Vector2 p) => CellOf(p);

        public bool Contains(Vector2 p)
        {
            if (_blocked == null) return false;
            Vector2 local = p - _origin;
            return local.x >= 0f && local.y >= 0f && local.x < _cols * _cellSize && local.y < _rows * _cellSize;
        }

        /// <summary>목표(플레이어)가 다른 칸으로 옮겼을 때만 거리 지도를 새로 만든다. 같은 칸이면 만들어 둔 지도를 그대로 쓴다.
        /// 너비 우선 탐색: 목표 칸 = 0 → 상하좌우 이웃 = 1 → 그 이웃 = 2 …
        /// 큐는 먼저 넣은 칸을 먼저 꺼내므로, 숫자가 작은 칸부터 차례로 채워진다. 그래서 처음 적힌 숫자가 곧 최단 걸음 수다.
        /// wallSteps = 이 지도를 쓰는 몸에게 필요한 벽까지 거리. 모자란 칸은 막힌 칸으로 친다.</summary>
        public void UpdateField(Vector2 targetPosition, int wallSteps = 1)
        {
            if (_blocked == null) return;
            Vector2Int goal = CellOf(targetPosition);
            goal.x = Mathf.Clamp(goal.x, 0, _cols - 1);
            goal.y = Mathf.Clamp(goal.y, 0, _rows - 1);
            if (_goals.TryGetValue(wallSteps, out Vector2Int last) && last == goal) return;
            _goals[wallSteps] = goal;
            int[] dist = FieldFor(wallSteps);
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreached;
            if (!TryFindStart(goal, wallSteps, out int start)) return;      // 목표가 격자 밖이면 지도가 없다

            dist[start] = 0;
            _queue.Clear();
            _queue.Enqueue(start);
            while (_queue.Count > 0)
            {
                int cur = _queue.Dequeue();
                int cx = cur % _cols, cy = cur / _cols;
                int next = dist[cur] + 1;
                Visit(dist, cx + 1, cy, next, wallSteps);
                Visit(dist, cx - 1, cy, next, wallSteps);
                Visit(dist, cx, cy + 1, next, wallSteps);
                Visit(dist, cx, cy - 1, next, wallSteps);
            }
        }

        // 몸이 들어가고 아직 숫자가 없는 칸이면 숫자를 적고 큐 뒤에 넣는다
        void Visit(int[] dist, int x, int y, int d, int wallSteps)
        {
            if (!Fits(x, y, wallSteps)) return;
            int i = x + y * _cols;
            if (dist[i] != Unreached) return;
            dist[i] = d;
            _queue.Enqueue(i);
        }

        // 지도의 출발 칸 = 플레이어 칸. 몸이 안 들어가는 칸이면 둘레를 넓혀 가며 몸이 들어가는 가장 가까운 칸을 쓴다
        bool TryFindStart(Vector2Int goal, int wallSteps, out int start)
        {
            start = -1;
            if (!Inside(goal.x, goal.y)) return false;
            int reach = Mathf.Max(_cols, _rows);
            for (int ring = 0; ring <= reach && start < 0; ring++)
            {
                int bestDistance = int.MaxValue;
                for (int dy = -ring; dy <= ring; dy++)
                {
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring || !Fits(goal.x + dx, goal.y + dy, wallSteps)) continue;
                        int distance = dx * dx + dy * dy;
                        if (distance >= bestDistance) continue;
                        bestDistance = distance;
                        start = goal.x + dx + (goal.y + dy) * _cols;
                    }
                }
            }
            return start >= 0;
        }

        /// <summary>from에서 다음에 갈 칸의 가운데. away = false면 숫자가 가장 작은 이웃(다가가기), true면 가장 큰 이웃(물러나기).
        /// 대각선은 양옆 두 칸에도 몸이 들어갈 때만 간다(벽 모서리에 끼지 않게). 갈 칸이 없으면 false.</summary>
        public bool TryGetStep(Vector2 from, bool away, out Vector2 next, int wallSteps = 1,
            LayerMask obstacles = default, float radius = 0f, float margin = 0f)
        {
            next = from;
            if (_blocked == null) return false;
            Vector2Int c = CellOf(from);
            int here = DistAt(c.x, c.y, wallSteps);
            // 내 칸에 숫자가 없으면(몸이 안 들어가는 칸에 서 있으면) 숫자가 있는 이웃 아무 데나 낫다
            int best = here != Unreached ? here : (away ? int.MinValue : int.MaxValue);
            bool found = false;
            for (int i = 0; i < Neighbors.Length; i++)
            {
                Vector2Int step = Neighbors[i];
                int nx = c.x + step.x, ny = c.y + step.y;
                int d = DistAt(nx, ny, wallSteps);
                if (d == Unreached || !Fits(nx, ny, wallSteps)) continue;
                if (step.x != 0 && step.y != 0 && (!Fits(c.x + step.x, c.y, wallSteps) || !Fits(c.x, c.y + step.y, wallSteps))) continue;
                if (away ? d > best : d < best)
                {
                    Vector2 candidate = CenterOf(nx, ny);
                    if (obstacles.value != 0 && !WallCheck.IsClear(from, candidate, radius, margin, obstacles)) continue;
                    best = d;
                    next = candidate;
                    found = true;
                }
            }
            return found;
        }

        Vector2Int CellOf(Vector2 p) =>
            new Vector2Int(Mathf.FloorToInt((p.x - _origin.x) / _cellSize), Mathf.FloorToInt((p.y - _origin.y) / _cellSize));

        Vector2 CenterOf(int x, int y) => _origin + new Vector2((x + 0.5f) * _cellSize, (y + 0.5f) * _cellSize);

        bool Inside(int x, int y) => x >= 0 && y >= 0 && x < _cols && y < _rows;
        bool Fits(int x, int y, int wallSteps) => Inside(x, y) && _wallSteps[x + y * _cols] >= wallSteps;
        int DistAt(int x, int y, int wallSteps) => Inside(x, y) ? FieldFor(wallSteps)[x + y * _cols] : Unreached;

        // 이 크기의 거리 지도. 처음 쓸 때 빈 지도를 만든다
        int[] FieldFor(int wallSteps)
        {
            if (_fields.TryGetValue(wallSteps, out int[] field)) return field;
            field = new int[_cols * _rows];
            for (int i = 0; i < field.Length; i++) field[i] = Unreached;
            _fields[wallSteps] = field;
            return field;
        }

        // 씬 창에서 이 오브젝트를 고르면 그린다(플레이 중): 빨강 = 막힌 칸, 파랑이 진할수록 플레이어에 가까운 칸,
        // 흰 선 = 그 칸에서 다음에 갈 칸 쪽, 숫자 = 플레이어까지 걸음 수
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.white;
            Gizmos.DrawWireCube(transform.position, new Vector3(_size.x, _size.y, 0f));
            if (_blocked == null) return;

            int[] dist = FieldFor(1);                                       // 가장 작은 몸의 지도를 보여 준다
            int max = 1;
            for (int i = 0; i < dist.Length; i++) max = Mathf.Max(max, dist[i]);
            Vector3 cell = new Vector3(_cellSize, _cellSize, 0f) * 0.92f;
            for (int y = 0; y < _rows; y++)
            {
                for (int x = 0; x < _cols; x++)
                {
                    int i = x + y * _cols;
                    Vector2 c = CenterOf(x, y);
                    if (_blocked[i])
                    {
                        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.45f);
                        Gizmos.DrawCube(c, cell);
                        continue;
                    }
                    if (dist[i] == Unreached) continue;
                    float near = 1f - (float)dist[i] / max;
                    Gizmos.color = new Color(0.2f, 0.55f, 1f, 0.08f + 0.4f * near);
                    Gizmos.DrawCube(c, cell);
                    if (TryGetStep(c, false, out Vector2 next))
                    {
                        Gizmos.color = Color.white;
                        Gizmos.DrawLine(c, Vector2.Lerp(c, next, 0.45f));
                    }
                    if (_showNumbers) DrawNumber(c, dist[i]);
                }
            }
        }

        // 글자는 에디터 기능(Handles)으로만 그릴 수 있어서, 게임 빌드에서는 아무것도 하지 않는다
        static void DrawNumber(Vector2 at, int number)
        {
#if UNITY_EDITOR
            UnityEditor.Handles.Label(at, number.ToString());
#endif
        }
    }
}
