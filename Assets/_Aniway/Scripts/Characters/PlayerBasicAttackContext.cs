using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 같은 공격으로 발사한 산탄은 이 기록을 공유합니다.
    public sealed class PlayerBasicAttackContext
    {
        private readonly PlayerTraits _owner;
        private readonly bool _foxEnabled;
        private readonly int _poisonStacks;
        private readonly int? _impactCharge;
        private readonly HashSet<IDamageable> _openingTargets;
        private readonly HashSet<IDamageable> _targets = new HashSet<IDamageable>();

        public PlayerBasicAttackContext(PlayerTraits owner, bool foxEnabled, int poisonStacks,
            int? impactCharge, bool openingEnabled)
        {
            _owner = owner;
            _foxEnabled = foxEnabled;
            _poisonStacks = poisonStacks;
            _impactCharge = impactCharge;
            if (openingEnabled) _openingTargets = new HashSet<IDamageable>();
        }

        internal static bool ApplyDamage(PlayerBasicAttackContext context, IDamageable target, DamageInfo info)
        {
            return context == null ? target.TakeDamage(info) : context.ApplyDamage(target, info);
        }

        private bool ApplyDamage(IDamageable target, DamageInfo info)
        {
            // 피해가 들어가면서 적이 예고를 취소할 수 있어 적중 직전 상태를 먼저 읽습니다.
            bool opening = _openingTargets != null && !_openingTargets.Contains(target) && target is Component component &&
                component.GetComponentInParent<ICombatState>()?.IsTelegraphing == true;
            Vector2 impactPosition = _impactCharge.HasValue && _targets.Count == 0 ? target.Position : default;
            if (!target.TakeDamage(info)) return false;
            if (_owner == null) return true;

            // 같은 공격에서도 대상별로 첫 조건 충족 적중에 추가 피해를 줍니다.
            if (opening && _openingTargets.Add(target)) _owner.ApplyOpeningHit(target);

            bool first = _targets.Count == 0;
            if (_targets.Add(target))
                _owner.ApplyHit(first, _foxEnabled, _poisonStacks, _impactCharge, target, impactPosition);
            return true;
        }
    }
}
