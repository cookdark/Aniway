using UnityEngine;

namespace AniWay
{
    /// <summary>보스 공격 그림 칸 한곳: 어느 공격(패턴)에 어떤 그림(FxSlot: 프리팹·배율)을 붙일지와 가스 장판 값. 모두 시험값이다(명세서에 없다).
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 씬·프리팹에 연결하지 않아도 된다.
    /// 메뉴 'AniWay → 보스 공격 이펙트 프리팹 만들기'가 만들고 빈 칸을 채운다. Inspector에서 바꾸면 바로 반영된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 공격 이펙트 데이터", fileName = ResourceName)]
    public class BossAttackFxData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "BossAttackFxData";

        [Header("주사기 투척 — 이 패턴의 탄(ShotPrefab)에 붙인다")]
        public BossVolleyPattern Syringe;
        [Tooltip("날아가는 주사기(반복). 날아가는 방향으로 돌린다")]
        public FxSlot SyringeFlight = new FxSlot();
        [Tooltip("탄이 끝난 자리(플레이어·벽)에 한 번. 날아온 방향으로 돌린다")]
        public FxSlot SyringeHit = new FxSlot();

        [Header("탄막 장치 — 장치 몸과 이 패턴의 탄")]
        public BossDevicePattern Barrage;
        [Tooltip("장치 몸(반복). 장치가 사라지면 같이 꺼진다")]
        public FxSlot BarrageCore = new FxSlot();
        [Tooltip("도는 탄(반복)")]
        public FxSlot BarrageBullet = new FxSlot();

        [Header("오염 가스통 — 이 패턴이 던진 통과 장판")]
        public BossGasPattern GasCan;
        [Tooltip("날아가는 통. 3장을 비행 시간(0.7초)에 걸쳐 한 번 넘기고 마지막 장(앞이 숙여진 통)에 멈춘다")]
        public FxSlot GasCanFlight = new FxSlot();
        [Tooltip("통이 떨어진 자리의 폭발")]
        public FxSlot GasCanBurst = new FxSlot();
        [Tooltip("장판이 퍼지는 그림. 마지막 장을 장판이 끝날 때까지 둔다")]
        public FxSlot GasAreaSpread = new FxSlot();
        [Tooltip("장판이 제 시간에 끝날 때 사라지는 그림")]
        public FxSlot GasAreaFade = new FxSlot();
        [Tooltip("장판 그림 속 고리의 반지름(m, 배율 1). 장판 반지름(ZoneRadius)이 이와 다르면 그 비율로 키우거나 줄인다")]
        [Min(0.1f)] public float GasAreaArtRadius = 2f;
        [Tooltip("장판 아래 범위 원의 진하기(0 = 안 보임). 원은 장판 그림 바로 아래에 그린다. 그림의 고리는 비스듬히 본 타원이라, 실제로 맞는 범위는 이 원이 보여 준다")]
        [Range(0f, 1f)] public float GasCircleAlpha = 0.2f;

        /// <summary>Resources 폴더에서 이름으로 읽는다. 없으면 null.</summary>
        public static BossAttackFxData Load() => Resources.Load<BossAttackFxData>(ResourceName);
    }
}
