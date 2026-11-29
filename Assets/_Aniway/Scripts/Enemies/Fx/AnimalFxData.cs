using UnityEngine;

namespace AniWay
{
    /// <summary>동물 이펙트 칸 한곳: 순간마다 어떤 효과를 몇 배 크기로 보일지와 자취 간격. 모두 시험값이다(명세서에 없다).
    /// Resources 폴더(ScriptableObjects/Enemies/Resources)에 두고 코드가 이름으로 읽는다 → 씬·프리팹에 연결하지 않아도 된다.
    /// 메뉴 'AniWay → 동물 이펙트 프리팹 만들기'가 만들고 빈 칸을 채운다. Inspector에서 배율을 바꾸면 바로 반영된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/동물 이펙트 데이터", fileName = ResourceName)]
    public class AnimalFxData : ScriptableObject
    {
        /// <summary>Resources 폴더 안의 에셋 이름(파일 이름과 같아야 한다).</summary>
        public const string ResourceName = "AnimalFxData";

        [Header("여우")]
        [Tooltip("기본 공격 — 공격 방향의 불꽃 베기")]
        public FxSlot FoxSlash = new FxSlot();
        [Tooltip("도약하는 동안 지나간 자리에 남는 불꽃 자취")]
        public FxSlot FoxLeapTrail = new FxSlot();
        [Tooltip("도약 착지 — 바닥 불꽃 폭발")]
        public FxSlot FoxLanding = new FxSlot();
        [Tooltip("여우불 준비 — 몸 둘레를 도는 불꽃(반복)")]
        public FxSlot FoxFireReady = new FxSlot();
        [Tooltip("여우불 비행 — 날아가는 불꽃 구슬(반복)")]
        public FxSlot FoxFireFlight = new FxSlot();
        [Tooltip("여우불이 부딪힘 — 불꽃 소용돌이")]
        public FxSlot FoxFireHit = new FxSlot();

        [Header("코뿔소")]
        public FxSlot RhinoSlash = new FxSlot();
        [Tooltip("대지 돌진 준비 — 발밑 먼지")]
        public FxSlot RhinoChargePrep = new FxSlot();
        [Tooltip("대지 돌진 중 지나간 자리의 흙먼지")]
        public FxSlot RhinoChargeTrail = new FxSlot();
        [Tooltip("돌진 끝 내려찍기 — 바닥 균열과 바위")]
        public FxSlot RhinoSlam = new FxSlot();
        [Tooltip("습성 탄력 공격 — 충격파")]
        public FxSlot RhinoElastic = new FxSlot();

        [Header("코브라")]
        [Tooltip("독니 사격 준비 — 독이 모인다")]
        public FxSlot CobraFangCharge = new FxSlot();
        [Tooltip("독니 사격 비행 — 날아가는 독니(반복)")]
        public FxSlot CobraFangFlight = new FxSlot();
        [Tooltip("독니가 부딪힘 — 독 폭발")]
        public FxSlot CobraFangImpact = new FxSlot();
        public FxSlot CobraBasicFlight = new FxSlot();
        public FxSlot CobraVenomStacks = new FxSlot();
        public FxSlot CobraPoisonDot = new FxSlot();

        [Header("큰길달리기새")]
        public FxSlot WindThrust = new FxSlot();
        public FxSlot WindFinisher = new FxSlot();
        public FxSlot WindGather = new FxSlot();
        public FxSlot WindImpact = new FxSlot();
        public FxSlot WindTrail = new FxSlot();
        [Tooltip("연속 대시가 끝난 뒤 가속이 줄어드는 동안 발밑의 바람")]
        public FxSlot WindStepBoost = new FxSlot();
        public FxSlot WindHit = new FxSlot();

        [Header("거북이")]
        public FxSlot TurtleBasicAttack = new FxSlot();
        public FxSlot TurtleShieldCreate = new FxSlot();
        public FxSlot TurtleShieldHit = new FxSlot();
        public FxSlot TurtleShieldBreak = new FxSlot();
        public FxSlot TurtlePassiveRipple = new FxSlot();
        public FxSlot TurtleEnemyHit = new FxSlot();

        [Header("오리너구리")]
        public FxSlot PlatypusFlight = new FxSlot();
        public FxSlot PlatypusImpact = new FxSlot();
        public FxSlot PlatypusDetectionWave = new FxSlot();
        public FxSlot PlatypusAttackCancel = new FxSlot();
        public FxSlot PlatypusParalysis = new FxSlot();
        public FxSlot PlatypusWeaknessSense = new FxSlot();

        [Header("속박 연출")]
        public FxSlot RhinoBindRocks = new FxSlot();

        [Header("경비 드론")]
        public FxSlot DroneSpawn = new FxSlot();
        public FxSlot DroneMove = new FxSlot();
        public FxSlot DroneDestroy = new FxSlot();

        [Header("큰길달리기새 습성 — 현재 동물의 대시 잔상 색")]
        public Color FoxDashColor = new Color(1f, 0.48f, 0.18f);
        public Color RhinoDashColor = new Color(0.85f, 0.65f, 0.35f);
        public Color RoadrunnerDashColor = new Color(0.35f, 0.75f, 1f);
        public Color TurtleDashColor = new Color(0.3f, 0.6f, 1f);
        public Color PlatypusDashColor = new Color(1f, 0.9f, 0.2f);
        public Color CobraDashColor = new Color(0.35f, 0.9f, 0.38f);

        // Shadow, body, and highlight colors sampled from the native skill art.
        internal static (Color32 Shadow, Color32 Body, Color32 Highlight) InheritedSkillPalette(Element element) => element switch
        {
            Element.Fire => (new Color32(101, 29, 23, 255), new Color32(215, 80, 43, 255), new Color32(255, 224, 146, 255)),
            Element.Earth => (new Color32(82, 52, 34, 255), new Color32(173, 110, 62, 255), new Color32(253, 225, 161, 255)),
            Element.Water => (new Color32(21, 70, 107, 255), new Color32(62, 192, 235, 255), new Color32(185, 250, 255, 255)),
            Element.Wind => (new Color32(13, 77, 65, 255), new Color32(51, 206, 160, 255), new Color32(188, 250, 218, 255)),
            Element.Electric => (new Color32(106, 62, 17, 255), new Color32(237, 166, 43, 255), new Color32(255, 241, 163, 255)),
            Element.Poison => (new Color32(35, 76, 20, 255), new Color32(107, 176, 51, 255), new Color32(213, 250, 138, 255)),
            _ => (new Color32(48, 48, 48, 255), new Color32(155, 155, 155, 255), new Color32(255, 255, 255, 255)),
        };

        // Pale source art needs a narrower input range so its details do not all become highlights.
        internal Vector2 InheritedSkillToneRange(FxSlot slot)
        {
            if (slot == PlatypusDetectionWave) return new Vector2(0.89f, 1f);
            if (slot == TurtleShieldCreate || slot == TurtleShieldHit || slot == TurtleShieldBreak)
                return new Vector2(0.46f, 1f);
            if (slot == RhinoChargeTrail) return new Vector2(0.12f, 0.86f);
            return new Vector2(0f, 1f);
        }

        internal Color DashColor(Element element) => element switch
        {
            Element.Fire => FoxDashColor,
            Element.Earth => RhinoDashColor,
            Element.Water => TurtleDashColor,
            Element.Electric => PlatypusDashColor,
            Element.Poison => CobraDashColor,
            _ => RoadrunnerDashColor,
        };

        [Header("공통")]
        [Tooltip("근접 베기를 놓는 거리 = 공격 사거리 × 이 비율(몸에서 공격 방향으로)")]
        [Range(0f, 1f)] public float SlashReach = 0.5f;
        [Tooltip("도약·돌진 중 자취를 남기는 간격(m). 이만큼 움직일 때마다 하나 — 제자리에서는 쌓이지 않는다")]
        [Min(0.1f)] public float TrailSpacing = 0.6f;

        [Header("교대 공격 — 들어온 동물의 퍼짐 이펙트(여우 착지·코뿔소 내려찍기·코브라 독 폭발·거북이 물결·큰길 돌풍 적중·오리너구리 감지 파동)")]
        [Tooltip("이펙트 크기 = 교대 공격 지름 × 이 값(0.8 → 반경 2m면 3.2m: 범위 바로 안쪽)")]
        [Range(0.3f, 1.5f)] public float SwapFxFill = 0.8f;
        [Tooltip("교대 공격 이펙트를 넘기는 빠르기 배수(1보다 작으면 느리게 — 들어오는 동물이 포털에서 올라오는 동안 이어지게)")]
        [Range(0.5f, 3f)] public float SwapFxSpeed = 0.9f;

        /// <summary>Resources 폴더에서 이름으로 읽는다. 없으면 null.</summary>
        public static AnimalFxData Load() => Resources.Load<AnimalFxData>(ResourceName);
    }
}
