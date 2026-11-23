using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    /// <summary>전투 방 하나의 웨이브 진행. 방을 덮는 트리거 상자와 같이 방 오브젝트에 붙인다.
    /// 흐름: 플레이어가 들어옴 → 방 시작 알림 → 고리 → 적이 한꺼번에 나옴 → 다음 웨이브 → 다 처리하면 방 클리어 알림.
    /// 문 잠그기·열기는 맵 담당이 두 알림을 받아서 한다. 수치는 WaveRules 에셋에 있다.
    /// 무작위는 시드를 정한 난수 하나만 쓴다 → 같은 시드면 같은 구성이 나오고, 플레이어와 남은 적의 자리까지 같으면 같은 자리에 나온다.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomWaves : MonoBehaviour
    {
        const int FoeKinds = 3;
        const float SpawnPointGizmoRadius = 0.4f;

        [SerializeField] WaveRules _rules;
        [SerializeField] EnemyDifficulty _stageDifficulty;
        [Tooltip("웨이브마다 마릿수. 칸 수가 곧 웨이브 수다")]
        [SerializeField, Min(1)] int[] _waveCounts = { 3, 4 };
        [Tooltip("이 방에 나오는 적 3종. 동물 선택을 거쳐 오면 아래 표로 안 고른 3종의 적으로 바뀐다. 씬을 바로 플레이하면 이 값 그대로")]
        [SerializeField] EnemyBrain[] _foes = new EnemyBrain[FoeKinds];
        [Tooltip("동물 → 적 프리팹 표. 비어 있으면 늘 위의 Foes를 쓴다")]
        [SerializeField] EnemyRoster _roster;
        [Tooltip("이 오브젝트의 자식들이 생성 지점 후보다. 가장 큰 웨이브의 마릿수보다 많이 둔다")]
        [SerializeField] Transform _spawnPointRoot;
        [SerializeField] SpawnRing _ringPrefab;
        [Tooltip("같은 값이면 같은 웨이브 구성이 나온다(버그 재현용). 방마다 다른 값을 준다")]
        [SerializeField] int _seed = 1;
        [Tooltip("시험용: 진행을 시각과 함께 Console에 적는다")]
        [SerializeField] bool _logToConsole;

        [Tooltip("플레이어가 들어온 순간(문 잠금 연결용)")]
        public UnityEvent OnRoomStarted = new UnityEvent();
        [Tooltip("마지막 웨이브까지 처리하고 0.5초 뒤(문 열기 연결용). HP 회복은 없다")]
        public UnityEvent OnRoomCleared = new UnityEvent();

        readonly List<EnemyHealth> _alive = new List<EnemyHealth>();   // 이 방이 내보낸 적 중 아직 처리되지 않은 적
        Vector2[] _candidates;
        System.Random _rng;
        Transform _player;
        float _startedAt, _waveStartedAt, _nextSpawnAt;   // 웨이브 시작 = 고리를 띄우기 시작한 때
        float _handledAt = -1f;
        int _pending;                                                   // 고리를 띄워 놓고 아직 안 나온 마릿수

        public bool IsStarted { get; private set; }
        public bool IsCleared { get; private set; }
        public int WaveCount => _waveCounts.Length;
        internal int PlannedEnemyCount
        {
            get
            {
                int total = 0;
                foreach (int count in _waveCounts) total += count;
                return total;
            }
        }
        /// <summary>이 방의 스테이지 배율(개발자 엘리트 창이 같은 배율로 부를 때 쓴다).</summary>
        internal EnemyDifficulty StageDifficulty => _stageDifficulty;
        int EliteCount => _stageDifficulty != null ? _stageDifficulty.EliteCountPerWave : 0;
        /// <summary>이 방에 나오는 적 3종(동물 선택 결과가 반영된 뒤의 값).</summary>
        public IReadOnlyList<EnemyBrain> Foes => _foes;
        /// <summary>시작한 웨이브 수(0이면 아직 없음). 웨이브는 고리를 띄울 때 시작한다.</summary>
        public int StartedWaves { get; private set; }
        /// <summary>남은 적 = 살아 있는 적 + 고리를 띄워 놓은 적.</summary>
        public int RemainingEnemies => CountAlive() + _pending;
        /// <summary>다음 고리가 뜰 때까지 남은 게임 시간. 마지막 웨이브에서는 값이 없다.</summary>
        public float? NextWaveWarningRemaining => StartedWaves > 0 && StartedWaves < WaveCount && !IsCleared
            ? Mathf.Max(0f, NextWarningAt() - Time.time) : null;

        void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;   // 몸을 막지 않고, 들어온 것만 안다
            _candidates = ReadCandidates();
            UseRunFoes();
            string problem = FindSetupProblem();
            if (problem == null) return;
            Debug.LogError($"{name}: RoomWaves — {problem}", this);
            enabled = false;
        }

        // 동물 선택을 거쳐 왔으면(RunSetup) 안 고른 3종의 적으로 바꾼다. 표에 없는 동물이 있으면 Inspector 값을 쓴다
        void UseRunFoes()
        {
            if (!RunSetup.HasSelection || _roster == null) return;
            EnemyBrain[] foes = _roster.EnemiesFor(RunSetup.Foes);
            if (foes == null)
            {
                Debug.LogError($"{name}: 적 표(Roster)에 이번 판의 적이 없다 — Inspector의 Foes를 쓴다", this);
                return;
            }
            _foes = foes;
        }

        Vector2[] ReadCandidates()
        {
            if (_spawnPointRoot == null) return new Vector2[0];
            var spots = new Vector2[_spawnPointRoot.childCount];
            for (int i = 0; i < spots.Length; i++) spots[i] = _spawnPointRoot.GetChild(i).position;
            return spots;
        }

        string FindSetupProblem()
        {
            if (_rules == null) return "Rules(웨이브 규칙)를 연결해야 한다";
            if (_ringPrefab == null) return "Ring Prefab(고리)을 연결해야 한다";
            if (_waveCounts.Length == 0) return "Wave Counts가 비어 있다";
            if (_foes.Length != FoeKinds) return $"Foes는 {FoeKinds}칸이어야 한다";
            foreach (EnemyBrain foe in _foes)
                if (foe == null) return "Foes에 빈 칸이 있다";
            int largest = Mathf.Max(_waveCounts);
            if (_candidates.Length < largest) return $"생성 지점이 {largest}개 이상 있어야 한다(지금 {_candidates.Length}개)";
            return null;
        }

        // 꺼진 컴포넌트도 트리거 알림은 받으므로 켜져 있는지 먼저 본다
        void OnTriggerEnter2D(Collider2D other)
        {
            if (IsStarted || !isActiveAndEnabled || !other.CompareTag("Player")) return;
            IsStarted = true;
            _player = other.transform;   // 교대해도 플레이어 몸은 같은 오브젝트다
            _startedAt = Time.time;
            _rng = new System.Random(_seed);
            StartCoroutine(Run());
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void SkipForDeveloper()
        {
            if (IsCleared) return;
            StopAllCoroutines();
            foreach (EnemyHealth enemy in _alive)
                if (enemy != null && enemy.IsAlive) Destroy(enemy.gameObject);
            _alive.Clear();
            _pending = 0;
            IsStarted = true;
            StartedWaves = WaveCount;
            IsCleared = true;
            OnRoomCleared.Invoke();
        }
#endif

        // 방 하나의 전체 흐름. 코루틴이라 위에서 아래로 시간 순서대로 읽으면 된다
        IEnumerator Run()
        {
            Log("방 시작");
            OnRoomStarted.Invoke();
            _nextSpawnAt = Time.time + _rules.FirstWaveDelay;
            float untilFirstWarn = _rules.FirstWaveDelay - _rules.WarnSeconds;
            if (untilFirstWarn > 0f) yield return new WaitForSeconds(untilFirstWarn);   // 0이면 들어온 순간 바로 고리를 띄운다

            for (int wave = 0; wave < _waveCounts.Length; wave++)
            {
                if (wave > 0) yield return WaitForWarnTime();
                yield return WarnAndSpawn(wave);
            }

            while (CountAlive() > 0) yield return null;
            yield return new WaitForSeconds(_rules.ClearDelay);
            IsCleared = true;
            Log("방 클리어");
            OnRoomCleared.Invoke();
        }

        // 웨이브는 고리를 띄울 때 시작한다. 다음 고리 = '지금까지 나온 적을 모두 처리하고 3초'와 '현재 웨이브의 고리 후 30초' 중 먼저 오는 쪽.
        // 그때까지 기다리고, 등장 시각을 고리 시간 뒤로 정한다. 처리한 시각은 처음 0이 된 순간으로 고정한다
        IEnumerator WaitForWarnTime()
        {
            while (true)
            {
                if (_handledAt < 0f && CountAlive() == 0) _handledAt = Time.time;
                if (Time.time >= NextWarningAt()) break;
                yield return null;
            }
            _nextSpawnAt = Time.time + _rules.WarnSeconds;
        }

        float NextWarningAt()
        {
            float timeout = _waveStartedAt + _rules.NextWaveTimeout;
            return _handledAt >= 0f ? Mathf.Min(timeout, _handledAt + _rules.NextWaveAfterHandled) : timeout;
        }

        // 자리를 먼저 정해 고리를 띄우고, 정한 시각에 그 자리로 한꺼번에 내보낸다
        IEnumerator WarnAndSpawn(int wave)
        {
            _waveStartedAt = Time.time;
            _handledAt = -1f;
            StartedWaves = wave + 1;
            int count = _waveCounts[wave];
            float wait = Mathf.Max(0f, _nextSpawnAt - Time.time);
            List<Vector2> spots = SpawnSpotPicker.Pick(_candidates, _player.position, count, AlivePositions(), _rules, _rng);
            List<int> elites = EliteEnemy.PickSpots(spots.Count, EliteCount, _rng);   // 엘리트가 나올 자리(시드로). 0마리면 난수를 안 쓴다
            for (int i = 0; i < spots.Count; i++)
            {
                SpawnRing ring = Instantiate(_ringPrefab, spots[i], Quaternion.identity);
                if (elites.Contains(i)) EliteEnemy.TintRing(ring);   // 엘리트 자리는 자홍 고리
                ring.Play(wait);
            }
            _pending = spots.Count;
            Log($"고리 {spots.Count}개");
            yield return new WaitForSeconds(wait);

            List<EnemyBrain> foes = WaveComposer.Compose(_foes, count, wave, _rng);
            for (int i = 0; i < spots.Count; i++)
            {
                EnemyBrain enemy = Instantiate(foes[i], spots[i], Quaternion.identity);
                enemy.SetTarget(_player);
                enemy.ApplySpawnDifficulty(_stageDifficulty);
                if (elites.Contains(i)) EliteEnemy.Make(enemy);
                var health = enemy.GetComponent<EnemyHealth>();
                health.WaveRoom = this;
                _alive.Add(health);
                Log($"웨이브 {wave + 1}/{WaveCount}: {enemy.Data.DisplayName}{(elites.Contains(i) ? " (엘리트)" : "")} {spots[i]}");
            }
            _pending = 0;
        }

        // 처치·정화된 적(IsAlive가 거짓)과 지워진 적을 빼고 센다. 처치와 정화 모두 '처리'다
        int CountAlive()
        {
            _alive.RemoveAll(enemy => enemy == null || !enemy.IsAlive);
            return _alive.Count;
        }

        List<Vector2> AlivePositions()
        {
            CountAlive();
            var positions = new List<Vector2>(_alive.Count);
            foreach (EnemyHealth enemy in _alive) positions.Add(enemy.Position);
            return positions;
        }

        void Log(string message)
        {
            if (_logToConsole) Debug.Log($"[웨이브] +{Time.time - _startedAt:0.0}초 · {message}", this);
        }

        // 빈 오브젝트는 Scene 창에 안 보인다 → 이 방을 고르면 생성 지점을 노란 원으로 보여 준다
        void OnDrawGizmosSelected()
        {
            if (_spawnPointRoot == null) return;
            Gizmos.color = Color.yellow;
            foreach (Transform point in _spawnPointRoot) Gizmos.DrawWireSphere(point.position, SpawnPointGizmoRadius);
        }
    }
}
