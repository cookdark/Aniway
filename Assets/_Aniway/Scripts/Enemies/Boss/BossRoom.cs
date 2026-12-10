using UnityEngine;
using UnityEngine.Events;

namespace AniWay
{
    /// <summary>보스 방: 플레이어가 들어오면 보스를 내보내고, 장치·기둥·드론 자리를 가지고, 다른 담당에게 줄 알림을 낸다.
    /// 문 잠그기·음악은 맵 담당, 보상(음식 수·회복·버프·작별)은 시스템 담당이 알림을 받아서 한다. 방을 덮는 트리거 상자와 같이 붙인다.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BossRoom : MonoBehaviour
    {
        const float SpotGizmoRadius = 0.4f;

        [SerializeField] BossBrain _bossPrefab;
        [Tooltip("보스가 나올 자리")]
        [SerializeField] Transform _bossStart;
        [Tooltip("이 오브젝트의 자식들이 탄막 장치 자리다")]
        [SerializeField] Transform _deviceSpotRoot;
        [Tooltip("이 오브젝트의 자식들이 오염 기둥 자리다(3곳, 하나는 장치 자리 옆)")]
        [SerializeField] Transform _pillarSpotRoot;
        [Tooltip("이 오브젝트의 자식들이 드론 나올 자리 후보다")]
        [SerializeField] Transform _droneSpotRoot;

        [Tooltip("보스전 시작(문 잠금·음악 연결용)")]
        public UnityEvent OnBossStarted = new UnityEvent();
        [Tooltip("약해짐 — HP 35% 전환이 끝나고 기둥이 나온 순간")]
        public UnityEvent OnBossWeakened = new UnityEvent();
        [Tooltip("영구 기절 — 기둥 3개를 다 정화한 순간")]
        public UnityEvent OnBossStunned = new UnityEvent();
        [Tooltip("처치 완료(보상 연결용). 정화 완료와 합쳐서 한 번만 온다")]
        public UnityEvent OnBossKilled = new UnityEvent();
        [Tooltip("정화 완료(씨앗 +1·보상 연결용). 처치와 합쳐서 한 번만 온다")]
        public UnityEvent OnBossPurified = new UnityEvent();
        [Tooltip("부하 처치")]
        public UnityEvent OnMinionKilled = new UnityEvent();

        bool _entered;

        /// <summary>지금 보스. 없으면 null. HP·35% 지점·격앙·기절·기둥 진행도를 읽을 수 있다.</summary>
        public BossBrain Boss { get; private set; }
        public Vector2[] DeviceSpots { get; private set; }
        public Vector2[] PillarSpots { get; private set; }
        internal float PillarRadius => _bossPrefab.Settings.PillarRadius;
        public Vector2[] DroneSpots { get; private set; }

        void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;   // 몸을 막지 않고, 들어온 것만 안다
            DeviceSpots = ReadSpots(_deviceSpotRoot);
            PillarSpots = ReadSpots(_pillarSpotRoot);
            DroneSpots = ReadSpots(_droneSpotRoot);
            if (_bossPrefab == null || _bossStart == null)
            {
                Debug.LogError($"{name}: BossRoom의 Boss Prefab·Boss Start를 연결해야 한다", this);
                enabled = false;
            }
        }

        static Vector2[] ReadSpots(Transform root)
        {
            if (root == null) return new Vector2[0];
            var spots = new Vector2[root.childCount];
            for (int i = 0; i < spots.Length; i++) spots[i] = root.GetChild(i).position;
            return spots;
        }

        // 꺼진 컴포넌트도 트리거 알림은 받으므로 켜져 있는지 먼저 본다
        void OnTriggerEnter2D(Collider2D other)
        {
            if (_entered || !isActiveAndEnabled || !other.CompareTag("Player")) return;
            _entered = true;
            StartFight();
        }

        /// <summary>보스를 내보낸다. 이미 있으면 아무것도 안 한다(시험 키로도 부른다).</summary>
        public void StartFight()
        {
            if (!isActiveAndEnabled || Boss != null) return;
            _entered = true;
            Boss = Instantiate(_bossPrefab, _bossStart.position, Quaternion.identity);
            Boss.Setup(this);
            Boss.Weakened += OnBossWeakened.Invoke;
            Boss.PermanentlyStunned += OnBossStunned.Invoke;
            Boss.Killed += OnBossKilled.Invoke;
            Boss.Purified += OnBossPurified.Invoke;
            Boss.MinionKilled += OnMinionKilled.Invoke;
            OnBossStarted.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void SkipForDeveloper()
        {
            enabled = false;
            if (Boss == null) return;
            Boss.OnDied();
            Destroy(Boss.gameObject);
            Boss = null;
        }
#endif

        // 빈 오브젝트는 Scene 창에 안 보인다 → 이 방을 고르면 자리를 색 원으로 보여 준다(장치 빨강·기둥 보라·드론 노랑)
        void OnDrawGizmosSelected()
        {
            DrawSpots(_deviceSpotRoot, Color.red);
            DrawSpots(_pillarSpotRoot, new Color(0.62f, 0.3f, 0.85f));
            DrawSpots(_droneSpotRoot, Color.yellow);
        }

        static void DrawSpots(Transform root, Color color)
        {
            if (root == null) return;
            Gizmos.color = color;
            foreach (Transform spot in root) Gizmos.DrawWireSphere(spot.position, SpotGizmoRadius);
        }
    }
}
