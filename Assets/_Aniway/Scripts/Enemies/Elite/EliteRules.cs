using UnityEngine;

namespace AniWay
{
    /// <summary>엘리트 잡몹의 수치와 그림 재료(모두 시험값). 에셋 하나를 Resources에서 읽는다 — 메뉴 AniWay → 엘리트 규칙 만들기.
    /// 웨이브마다 몇 마리를 엘리트로 할지는 스테이지 난이도(EnemyDifficulty.EliteCountPerWave)에 있다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/엘리트 규칙", fileName = ResourceName)]
    public class EliteRules : ScriptableObject
    {
        public const string ResourceName = "EliteRules";

        [Header("강하기")]
        [Tooltip("최대 HP 배율. 스테이지 HP 배율과 곱한다")]
        public float HpMultiplier = 2.5f;

        [Header("겉모습")]
        [Tooltip("엘리트 HP 바의 크기 배율")]
        public float HpBarScale = 1.3f;
        [Min(1f)]
        [Tooltip("발 위치를 기준으로 한 스프라이트 배율")]
        public float ArtScale = 1.3f;
        [Tooltip("외곽선과 나올 자리 고리, HP 바 옆 글자 색")]
        public Color MarkColor = new Color(1f, 0.22f, 0.82f);
        public Material OutlineMaterial;
        public Visual[] Visuals = System.Array.Empty<Visual>();

        [System.Serializable]
        public struct Visual
        {
            public AnimatorOverrideController Controller;
        }

        [Header("강화")]
        [Tooltip("돌진 2연속의 두 번째 예고(초). 0.4초보다 짧게는 안 된다")]
        public float SecondChargeTelegraph = 0.5f;
        [Tooltip("산탄(2발 이상인 탄 공격)의 발 수")]
        public int SpreadCount = 5;
        [Tooltip("산탄 전체 퍼짐 각도(도). 70°면 4m에서 탄 사이로 빠질 수 있다")]
        public float SpreadDegrees = 70f;
        [Tooltip("거북이 껍질 끝 파동과 그 예고 원의 반지름(m)")]
        public float ShellWaveRadius = 3f;

        [Header("장판(여우 착지 불·코브라 독 뿜기 독)")]
        [Tooltip("장판이 남는 시간(초)")]
        public float ZoneSeconds = 3f;
        [Tooltip("장판 위 플레이어가 이 간격(초)마다 피해를 받는다")]
        public float ZoneInterval = 0.5f;
        [Tooltip("한 번에 주는 피해(스테이지 피해 배율을 곱한다). 틱 피해라 정화가 안 끊기고 맞은 횟수에 안 든다")]
        public int ZoneDamage = 2;

        [Header("장판 그림")]
        [Tooltip("불: 여우 착지 불꽃 고리에서 오갈 장(1부터 센 번호, 4→5→6→5→4…)")]
        public Vector2Int FireLoopFrames = new Vector2Int(4, 6);
        [Tooltip("불: 장판이 끝날 때 넘기는 끝 장(꺼짐)")]
        public Vector2Int FireEndFrames = new Vector2Int(7, 8);
        [Tooltip("불 장을 넘기는 빠르기(장/초)")]
        public float FireArtFps = 12f;
        [Tooltip("착지 터짐이 고리 장(4장)에 닿을 때 장판 그림을 시작한다(초)")]
        public float FireArtDelay = 0.15f;
        [Tooltip("불꽃 고리는 판정 원보다 납작해서 세로만 이만큼 늘린다")]
        public float FireArtStretchY = 1.2f;
        [Tooltip("코브라 전용 독 장판. 가로 6m, 세로 1.2m 기준으로 그린 중앙 피벗 스프라이트")]
        public FxSlot CobraPoisonGround = new FxSlot();
        [Tooltip("코브라 전용 그림이 비어 있을 때 사용하는 전갈 독 웅덩이")]
        public FxSlot PoisonPuddle = new FxSlot();
        [Tooltip("독: 고인 독 장판에서 오갈 장(1부터 센 번호)")]
        public Vector2Int PoisonLoopFrames = new Vector2Int(5, 6);
        [Tooltip("독: 장판이 끝날 때 넘기는 끝 장(사라짐)")]
        public Vector2Int PoisonEndFrames = new Vector2Int(7, 8);
        [Tooltip("독 장을 넘기는 빠르기(장/초) — 천천히 살짝 오간다")]
        public float PoisonArtFps = 4f;
        [Tooltip("독 웅덩이 사이 간격(m). 폭의 ±1/4 두 줄로 엇갈려 깐다")]
        public float PuddleSpacing = 0.9f;
        [Tooltip("독 웅덩이 그림의 가운데가 칸 가운데보다 위라서 이만큼 내려 깐다(m)")]
        public float PuddleDrop = 0.1f;

        [Header("시험")]
        [Tooltip("개발자 엘리트 창(fn+F12)이 6종 적 프리팹을 찾는 표")]
        public EnemyRoster Roster;

        static EliteRules _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _loaded = null;

        /// <summary>규칙 에셋. 없으면 경고 한 번 뒤 기본 수치로(시각 효과·개발자 창 없이) 돌아간다.</summary>
        public static EliteRules Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<EliteRules>(ResourceName);
            if (_loaded != null) return _loaded;
            Debug.LogWarning("[엘리트] EliteRules 에셋이 없다. 메뉴 AniWay → 엘리트 규칙 만들기를 한 번 누른다(지금은 기본 수치, 시각 효과 없이)");
            _loaded = CreateInstance<EliteRules>();
            return _loaded;
        }
    }
}
