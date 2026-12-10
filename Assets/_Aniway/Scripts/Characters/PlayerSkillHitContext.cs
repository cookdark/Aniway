using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 추가 속성은 시전 순간에 고정하고, 적중 조건은 실제 피해 직전에 확인합니다.
    public sealed class PlayerSkillHitContext
    {
        private readonly Element _element;
        private readonly GameObject _source;
        private readonly int _poisonStacks;
        private readonly float _pullDuration;
        private readonly HashSet<IDamageable> _affected = new HashSet<IDamageable>();

        public PlayerSkillHitContext(Element element, GameObject source, int poisonStacks, float pullDuration = 0f)
        {
            _element = element;
            _source = source;
            _poisonStacks = Mathf.Max(1, poisonStacks);
            _pullDuration = Mathf.Max(0f, pullDuration);
        }

        internal Element CastElement => _element;
        internal bool HasDirectKill { get; private set; }
        internal System.Action OnDirectKill { get; set; }

        internal static bool Deal(PlayerSkillHitContext context, IDamageable target, DamageInfo info)
        {
            if (!target.TakeDamage(info)) return false;
            if (!target.IsAlive && context != null)
            {
                context.HasDirectKill = true;
                context.OnDirectKill?.Invoke();
            }
            return true;
        }

        public static bool IsTelegraphing(IDamageable target)
        {
            if (!(target is Component component) || component == null) return false;
            var combat = component.GetComponentInParent<ICombatState>();
            return combat != null && combat.IsTelegraphing;
        }

        // 피해나 원래 효과로 예고가 끊어져도 적중 직전 상태를 사용합니다.
        public void Apply(IDamageable target, Vector2 origin, bool wasTelegraphing = false)
        {
            if (_element == Element.None || target == null || (target is Object obj && obj == null) || !target.IsAlive) return;
            if (!(target is Component component)) return;
            if (_element == Element.Electric && !wasTelegraphing) return;
            if (!_affected.Add(target)) return;

            if (_element == Element.Wind)
            {
                // 폭발 중심이나 투사체가 아니라, 적중 시점의 플레이어 쪽으로 당깁니다.
                var pull = component.GetComponentInParent<IPullReceiver>();
                if (pull != null && _source != null)
                    pull.TryPull(_source.transform.position, _pullDuration, _source);
                return;
            }
            var receiver = component.GetComponentInParent<IStatusReceiver>();
            if (receiver == null || !TryGetEffect(out StatusEffect effect)) return;
            Vector2 offset = target.Position - origin;
            receiver.ApplyStatus(new StatusRequest
            {
                Effect = effect,
                PoisonStacks = _poisonStacks,
                Direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : Vector2.right,
                Source = _source,
            });
        }

        private bool TryGetEffect(out StatusEffect effect)
        {
            switch (_element)
            {
                case Element.Fire: effect = StatusEffect.Burn; return true;
                case Element.Water: effect = StatusEffect.Wet; return true;
                case Element.Earth: effect = StatusEffect.Root; return true;
                case Element.Electric: effect = StatusEffect.Paralyze; return true;
                case Element.Poison: effect = StatusEffect.Poison; return true;
                default: effect = default; return false;
            }
        }
    }
}
