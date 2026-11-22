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
        [Tooltip("그림만 키우는 배율(발 기준). 몸 콜라이더·거리 지도 크기 등급은 그대로")]
        public float ArtScale = 1.3f;
        [Tooltip("외곽선·나올 자리 고리·HP 바 옆 글자 색. 예고(빨강)·방패(금색)와 헷갈리지 않는 자홍")]
        public Color MarkColor = new Color(1f, 0.22f, 0.82f);
        [Tooltip("몸 원래 색(조금 더 진하게). 상태 효과 색은 이 위에 섞인다")]
        public Color BodyTint = new Color(0.85f, 0.78f, 0.88f);
        [Tooltip("1px 외곽선을 그리는 단색 실루엣 재질(맞음 번쩍임과 같은 SpriteFlash)")]
        public Material OutlineMaterial;
        [Tooltip("발밑 오라 그림(보스 오라와 같은 원)")]
        public Sprite AuraSprite;
        public Color AuraColor = new Color(0.85f, 0.25f, 1f, 0.45f);
        [Tooltip("오라 너비 = 커진 그림 너비 × 이 값. 세로는 너비의 0.4배(바닥에 깔린 타원)")]
        public float AuraWidth = 1.2f;
        [Tooltip("오라가 1초에 몇 번 진해졌다 옅어지나")]
        public float AuraPulsePerSecond = 0.8f;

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

        [Header("장판 그림(원래 이펙트를 빌려 씀)")]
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
        [Tooltip("독 장판 그림: 전갈 독 웅덩이 프리팹을 빌려 쓴다(메뉴가 연결). 보스 데이터의 같은 칸은 비어 있어서 따로 둔다")]
        public FxSlot PoisonPuddle = new FxSlot();
        [Tooltip("독: 전갈 독 웅덩이에서 오갈 장(큰 웅덩이)")]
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

        /// <summary>규칙 에셋. 없으면 경고 한 번 뒤 기본 수치로(외곽선·오라·개발자 창 없이) 돌아간다.</summary>
        public static EliteRules Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<EliteRules>(ResourceName);
            if (_loaded != null) return _loaded;
            Debug.LogWarning("[엘리트] EliteRules 에셋이 없다. 메뉴 AniWay → 엘리트 규칙 만들기를 한 번 누른다(지금은 기본 수치, 외곽선·오라 없이)");
            _loaded = CreateInstance<EliteRules>();
            return _loaded;
        }
    }
}
