using System.Collections.Generic;

namespace AniWay
{
    // 기본 공격 동작 한 번의 기록입니다. 산탄 등이 추가돼도 여러 탄이 같은 기록을 공유할 수 있습니다.
    public sealed class PlayerBasicAttackContext
    {
        private readonly PlayerTraits _owner;
        private readonly bool _foxEnabled;
        private readonly int _poisonStacks;
        private readonly HashSet<IDamageable> _targets = new HashSet<IDamageable>();
        private bool _hadFirstHit;
        public PlayerBasicAttackContext(PlayerTraits owner, bool foxEnabled, int poisonStacks)
        { _owner = owner; _foxEnabled = foxEnabled; _poisonStacks = poisonStacks; }
        public void NotifyHit(IDamageable target)
        {
            if (target == null || !_targets.Add(target)) return;
            bool first = !_hadFirstHit; _hadFirstHit = true;
            if (_owner != null) _owner.ApplyHit(first, _foxEnabled, _poisonStacks, target);
        }
    }
}
