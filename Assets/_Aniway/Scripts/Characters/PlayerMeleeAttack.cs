using System;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerMeleeAttack : PlayerAttackBehaviour
    {
        [SerializeField] private PlayerMeleeAttackData _attackData;

        public PlayerMeleeAttackData Data => _attackData;
        public override float AttackInterval => _attackData != null ? _attackData.AttackInterval : 0f;
        public Vector2 LastAttackPosition { get; private set; }
        public Vector2 LastAttackDirection { get; private set; } = Vector2.right;

        public event Action AttackPerformed;

        private void Awake()
        {
            if (_attackData == null)
            {
                Debug.LogError("PlayerMeleeAttack: 근접 공격 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
            }
        }

        public override bool TryAttack(Vector2 direction)
        {
            if (!isActiveAndEnabled || _attackData == null || direction.sqrMagnitude < 0.000001f)
            {
                return false;
            }

            LastAttackPosition = transform.position;
            LastAttackDirection = direction.normalized;

            // 지금은 공격 시작만 알립니다. 충돌 검사와 피해 전달은 이후 연결합니다.
            AttackPerformed?.Invoke();
            return true;
        }
    }
}
