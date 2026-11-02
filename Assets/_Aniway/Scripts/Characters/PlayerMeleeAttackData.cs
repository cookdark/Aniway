using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/Player/Melee Attack Data")]
    public sealed class PlayerMeleeAttackData : ScriptableObject
    {
        [Min(0)]
        [Tooltip("피해 10은 이번 연동을 위한 기준 피해 시험값입니다.")]
        public int Damage = 10;
        public Element Element = Element.None;
        public string AttackName = "기본 공격";

        [Min(0.01f)]
        [Tooltip("공격 사이의 최소 시간. 현재 0.4초는 사용자가 선택한 시험값입니다.")]
        public float AttackInterval = 0.4f;

        [Min(0.01f)]
        [Tooltip("부채꼴 반지름. 현재 1.5는 사용자가 선택한 사거리 시험값입니다.")]
        public float Range = 1.5f;

        [UnityEngine.Range(1f, 360f)]
        [Tooltip("부채꼴 전체 각도. 현재 90도는 사용자가 선택한 시험값입니다.")]
        public float ArcAngle = 90f;

        [Min(0.01f)]
        [Tooltip("범위 선이 보이는 시간입니다. 공격 간격이나 피해 판정 시간이 아닙니다.")]
        public float PreviewDuration = 0.12f;
    }
}
