using UnityEngine;

namespace AniWay
{
    // 빨간 시험 구역에 머무르면 공통 약속으로 피해를 요청합니다. 실제 적 코드는 아닙니다.
    public sealed class PlayerCombatTestHazard : MonoBehaviour
    {
        [SerializeField] private PlayerMeleeAttackData _attackData;
        private float _nextHitTime;

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.gameObject.layer != LayerMask.NameToLayer("Player") || Time.time < _nextHitTime) return;
            var target = other.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) return;
            _nextHitTime = Time.time + _attackData.AttackInterval;
            target.TakeDamage(new DamageInfo
            {
                Amount = _attackData.Damage,
                Element = Element.None,
                AttackName = "시험 구역",
                Source = gameObject,
            });
        }
    }
}
