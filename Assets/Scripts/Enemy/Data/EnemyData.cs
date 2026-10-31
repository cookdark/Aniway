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

        [Header("움직임")]
        [Tooltip("대상이 이 거리보다 가까우면 더 다가가지 않는다")]
        public float StopDistance = 1.2f;
        [Tooltip("원거리형: 대상이 이 거리보다 가까우면 물러난다. 0이면 물러나지 않는다")]
        public float RetreatDistance = 0f;

        [Header("규칙")]
        [Tooltip("스폰 직후 공격하지 않는 시간")]
        public float SpawnGrace = 0.5f;
        [Tooltip("HP가 최대의 이 비율 미만이면 '약해짐'(정화 가능)")]
        [Range(0f, 1f)] public float WeakenRatio = 0.35f;

        [Header("공격 목록 — 사거리·재사용 대기가 맞는 것 중 하나를 무작위로 고른다")]
        public EnemyAttackData[] Attacks = new EnemyAttackData[0];
    }
}
