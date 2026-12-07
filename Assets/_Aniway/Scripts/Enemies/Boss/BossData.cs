using UnityEngine;

namespace AniWay
{
    /// <summary>보스 하나의 값. HP·이동 속도·몸 반지름은 EnemyData에 있고(잡몹과 같은 칸), 여기에는 보스만의 값을 둔다.
    /// 코드를 고치지 않고 인스펙터에서 바꾼다. 명세서에 없는 수치는 시험값이다(팀이 정하면 초기값이 된다).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/보스 데이터", fileName = "Boss_Researcher")]
    public class BossData : ScriptableObject
    {
        [Header("등장")]
        [Tooltip("등장 시간(초). 이 동안 무적이고 공격하지 않는다")]
        public float IntroSeconds = 1.6f;

        [Header("이동")]
        [Tooltip("플레이어와 이만큼(m) 이상 떨어진다. 더 가까우면 물러난다")]
        public float KeepMin = 3.5f;
        [Tooltip("플레이어와 이만큼(m) 안에 있는다. 더 멀면 다가간다")]
        public float KeepMax = 6.5f;
        [Tooltip("옆걸음 방향을 바꾸는 간격(초)의 범위")]
        public float StrafeFlipMin = 1.2f;
        public float StrafeFlipMax = 2.2f;
        [Tooltip("옆걸음 앞길을 이만큼(m) 미리 본다. 막히면 방향을 바꾼다")]
        public float StrafeLookAhead = 0.6f;
        [Tooltip("패턴 사이에 움직이는 시간(초)의 범위")]
        public float MoveMin = 0.7f;
        public float MoveMax = 1.2f;
        [Tooltip("거리를 지키던 중에는 KeepMax보다 이만큼(m) 더 멀어져야 다시 다가간다. 경계에서 다가가기와 옆걸음을 오가며 떨지 않게")]
        [Min(0f)] public float KeepSlack = 0.4f;
        [Tooltip("켜면 플레이어가 장애물에 가려 있을 때 거리를 지키지 않고 길을 따라 계속 다가가고, 옆걸음도 플레이어가 보이는 쪽으로만 한다(근접 보스용)")]
        public bool ChaseUntilVisible;
        [Tooltip("전갈이 집게와 독침 사이에서 고를 패턴이 없을 때 접근을 시작할 때까지의 시간(초). 0이면 사용하지 않습니다.")]
        [Min(0f)] public float ScorpionCloseInDelay;

        [Header("패턴 고르기")]
        public BossPatternData[] Patterns = new BossPatternData[0];
        [Tooltip("물어뜯기가 선택됐을 때만 시작할 수 있는 근접 연계입니다.")]
        public BossTailSweepPattern TailCombo;
        [Tooltip("거리 같은 별도 조건을 충족하면 먼저 실행할 기믹입니다.")]
        public BossPatternData PriorityPattern;
        [Tooltip("다른 패턴을 쓸 수 없을 때 같은 패턴을 다시 고를지 정합니다.")]
        public bool AllowRepeatWhenAlone = true;
        [Tooltip("플레이어가 이 거리(m)보다 가까우면 '가까울 때' 패턴의 비중이 늘어난다")]
        public float NearDistance = 3.5f;
        [Tooltip("플레이어가 이 거리(m)보다 멀면 '멀 때' 패턴의 비중이 늘어난다")]
        public float FarDistance = 7f;
        [Tooltip("그때 비중에 곱하는 값")]
        public float PreferMultiplier = 2f;
        [Tooltip("같은 값이면 같은 순서로 패턴을 고른다(버그 재현용)")]
        public int Seed = 1;

        [Header("35% 전환과 격앙")]
        [Tooltip("전환하는 동안의 무적 시간(초)")]
        public float TransitionSeconds = 1f;
        [Tooltip("격앙 때 패턴 사이 시간(이동·회복)을 이 값으로 나눈다. 예고·이동 속도·보스가 주는 피해는 그대로다")]
        public float EnragedSpeed = 1.3f;
        [Tooltip("격앙 시 패턴별 재사용 대기시간에 곱합니다. 예고와 공격 시간은 그대로입니다.")]
        [Range(0.1f, 1f)] public float EnragedReuseMultiplier = 1f;
        [Tooltip("35% 전환 때 이 보스가 남긴 탄과 장판을 제거합니다.")]
        public bool TransitionClearsHazards;
        [Tooltip("격앙 중 받는 직접 피해와 상태 피해의 감소율")]
        [Range(0f, 1f)] public float EnragedDamageReduction = 0.5f;

        [Header("경직 — 아직 안 정해진 규칙이라 끌 수 있게 둔다")]
        [Tooltip("경직하면 예고·공격 중인 패턴을 끊는다. 끄면 그 패턴을 끝낸 뒤에 경직한다")]
        public bool StaggerCancelsPattern = true;
        [Tooltip("경직하면 돌고 있는 탄막 장치와 드론·장판도 없앤다")]
        public bool StaggerClearsHazards = false;

        [Header("탄")]
        [Tooltip("곧게 날아가는 탄(주사기·탄막·독침)의 속도에 곱한다. 던지는 것(가스통·진흙)은 날아가는 시간으로 움직여서 바뀌지 않는다")]
        [Min(0.1f)] public float ProjectileSpeedMultiplier = 1f;

        [Header("기둥")]
        public BossPillar PillarPrefab;
        [Tooltip("기둥 하나를 정화하는 시간(초). 5초면 초당 20%")]
        public float PillarPurifySeconds = 5f;
        [Tooltip("정화가 끊긴 기둥이 초당 줄어드는 양(0~1). 0.1이면 초당 10%")]
        public float PillarDecayPerSecond = 0.1f;
        [Tooltip("기둥 몸의 반지름(m). 정화 거리는 이 가장자리부터 잰다")]
        public float PillarRadius = 0.45f;

        [Header("연결")]
        [Tooltip("잡몹 정화와 같은 에셋. 정화 거리와 본체 정화 시간을 여기서 읽는다")]
        public PlayerPurificationData Purification;
        [Tooltip("드론 나올 자리를 고를 때의 거리 규칙. 웨이브와 같은 에셋")]
        public WaveRules SpotRules;
        [Tooltip("보스 연출(몸 색·번쩍임·흔들림·기절 표시·안내 글자)의 값")]
        public BossFxData Fx;
    }
}
