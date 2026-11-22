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
        private PlayerStageBuffEffects _buffs;
        private int _comboVersion, _counterVersion;
        private Vector2 _origin;
        private readonly Dictionary<IDamageable, float> _focusBonuses = new Dictionary<IDamageable, float>();
        private float _baseDamage, _baseMultiplier;
        private bool _directHit, _venomTriggered, _ricochetTriggered;

        public PlayerBasicAttackContext(PlayerTraits owner, bool foxEnabled, int poisonStacks,
            int? impactCharge, bool openingEnabled)
        {
            _owner = owner;
            _foxEnabled = foxEnabled;
            _poisonStacks = poisonStacks;
            _impactCharge = impactCharge;
            if (openingEnabled) _openingTargets = new HashSet<IDamageable>();
        }

        internal static PlayerBasicAttackContext Begin(PlayerTraits traits, PlayerStageBuffEffects buffs,
            float baseDamage, float baseMultiplier = 1f)
        {
            var context = traits != null ? traits.BeginBasicAttack() : null;
            if (buffs == null || !buffs.UsesHitEffects) return context;
            context ??= new PlayerBasicAttackContext(null, false, 0, null, false);
            context._buffs = buffs;
            context._comboVersion = buffs.ComboVersion;
            context._counterVersion = buffs.CounterVersion;
            context._origin = buffs.AttackOrigin;
            context._baseDamage = baseDamage * buffs.ContaminationMultiplier;
            context._baseMultiplier = baseMultiplier + buffs.BasicDamageBonus;
            return context;
        }

        internal static bool ApplyDamage(PlayerBasicAttackContext context, IDamageable target, DamageInfo info,
            bool direct = true, float? projectileDistance = null)
        {
            return context == null ? target.TakeDamage(info) : context.ApplyDamage(target, info, direct, projectileDistance);
        }

        internal void TryRicochet(IDamageable previous, Vector2 impact, DamageInfo damage,
            float speed, float radius, Color color, LayerMask walls)
        {
            if (_buffs == null || _ricochetTriggered) return;
            _ricochetTriggered = _buffs.TryRicochet(previous, impact, damage, speed, radius, color, walls);
        }

        internal void FinishMelee(Vector2 origin, Vector2 direction, int damage)
        {
            if (_directHit && _buffs != null) _buffs.FollowThrough(origin, direction, damage);
        }

        private bool ApplyDamage(IDamageable target, DamageInfo info, bool direct, float? projectileDistance)
        {
            // 피해가 들어가면서 적이 예고를 취소할 수 있어 적중 직전 상태를 먼저 읽습니다.
            bool opening = _openingTargets != null && !_openingTargets.Contains(target) && target is Component component &&
                component.GetComponentInParent<ICombatState>()?.IsTelegraphing == true;
            Vector2 impactPosition = _impactCharge.HasValue && _targets.Count == 0 ? target.Position : default;
            bool buffHit = direct && _buffs != null;
            float combo = buffHit ? _buffs.ComboBonus(_comboVersion) : 0f;
            float counter = buffHit ? _buffs.CounterBonus(_counterVersion) : 0f;
            float focus = 0f;
            float situation = 0f;
            if (buffHit)
            {
                if (!_focusBonuses.TryGetValue(target, out focus)) focus = _buffs.FocusBonus(target);
                float distance = projectileDistance ?? Vector2.Distance(_origin, target.Position);
                situation = _buffs.SituationBonus(target, distance, projectileDistance.HasValue);
            }
            float bonus = combo + counter + focus + situation;
            if (bonus > 0f) info.Amount = Mathf.Max(0, Mathf.RoundToInt(_baseDamage * (_baseMultiplier + bonus)));
            bool venom = buffHit && !_venomTriggered && _buffs.CanBurstVenom(target);
            Vector2 venomPosition = venom ? target.Position : default;
            if (!target.TakeDamage(info)) return false;
            if (buffHit)
            {
                if (!_directHit) _buffs.RegisterFocus(target);
                _directHit = true;
                _focusBonuses.TryAdd(target, focus);
                if (combo > 0f) _buffs.ConsumeCombo(_comboVersion);
                if (counter > 0f) _buffs.ConsumeCounter(_counterVersion);
                if (!target.IsAlive) _buffs.RewardDirectKill();
                if (venom)
                {
                    _venomTriggered = true;
                    _buffs.BurstVenom(venomPosition);
                }
            }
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
