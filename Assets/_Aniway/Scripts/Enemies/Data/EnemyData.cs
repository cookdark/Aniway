using UnityEngine;

namespace AniWay
{
    /// <summary>적 한 종의 수치. ScriptableObject라서 에셋 파일로 저장되고 인스펙터에서 바꾼다 — 코드를 고치지 않고 밸런스를 조정한다.
    /// 공격 목록도 여기 둔다. 적 종류를 늘릴 때는 이 에셋을 하나 더 만들면 된다.</summary>
    [CreateAssetMenu(menuName = "AniWay/적/적 데이터", fileName = "Enemy_Temp")]
    public class EnemyData : ScriptableObject
    {
        [Header("기본")]
        public string DisplayName = "임시 적";
        public Element Element = Element.None;
        public int MaxHp = 60;
        public float MoveSpeed = 3f;
        [Tooltip("보스: 속박·마비·넉백 대신 경직 게이지를 채우고, 자기 속성의 상태 효과에 면역이다(SFR-008). 약해짐 비틀거림(D17)과 난이도 피해 배율은 쓰지 않는다")]
        public bool IsBoss = false;

        [Header("몸")]
        [Tooltip("몸 반지름(m). 몸 콜라이더·거리 지도 등급·곧장 가기·돌진 확인·넉백 벽 확인이 모두 이 값 하나를 쓴다. 그림 크기가 바뀌면 이 숫자만 고친다")]
        public float BodyRadius;
        [Tooltip("벽을 다루는 수치 — 모든 적이 같은 에셋을 가리킨다")]
        public EnemyMoveRules MoveRules;

        [Header("보상")]
        [Tooltip("처치·정화될 때 음식 1개를 떨어뜨린다")]
        public bool DropsFood = true;

        [Header("움직임")]
        [Tooltip("대상이 이 거리보다 가까우면 더 다가가지 않는다")]
        public float StopDistance = 1.2f;
        [Tooltip("원거리형: 대상이 이 거리보다 가까우면 물러난다. 0이면 물러나지 않는다. 약해지면 물러나지 않는다(D17)")]
        public float RetreatDistance = 0f;

        [Header("규칙")]
        [Tooltip("스폰 직후 공격하지 않는 시간")]
        public float SpawnGrace = 0.5f;
        [Tooltip("스폰 뒤 움직이기 시작하는 시각(초)의 범위 — 이 사이에서 무작위(여러 마리가 한꺼번에 몰려오지 않게, 밸런스표)")]
        public float MoveStartDelayMin = 0.15f;
        public float MoveStartDelayMax = 0.5f;
        [Tooltip("공격마다 첫 재사용 대기를 0~이 값(초) 사이에서 무작위로 — 여러 마리가 동시에 쏘지 않게(밸런스표)")]
        public float FirstCooldownMax = 1.2f;
        [Tooltip("HP가 최대의 이 비율 미만이면 '약해짐'(정화 가능)")]
        [Range(0f, 1f)] public float WeakenRatio = 0.35f;

        [Header("약해짐(D17) — 잡몹만, 밸런스표 초기값(팀 회의에서 확인)")]
        [Tooltip("약해지는 순간 비틀거리는 시간(행동 정지)")]
        public float WeakenStaggerSeconds = 1.5f;
        [Tooltip("약해진 뒤 공격 속도. 0.7이면 예고·회복·재사용 시간이 ×1/0.7로 길어진다")]
        [Range(0.1f, 1f)] public float WeakenedAttackSpeed = 0.7f;

        [Header("난이도 — 모든 적이 같은 에셋을 가리킨다. 비면 배율 1.0")]
        public EnemyDifficulty Difficulty;

        [Header("공격 목록 — 사거리·재사용 대기가 맞는 것 중 하나를 무작위로 고른다")]
        public EnemyAttackData[] Attacks = new EnemyAttackData[0];
    }
}
