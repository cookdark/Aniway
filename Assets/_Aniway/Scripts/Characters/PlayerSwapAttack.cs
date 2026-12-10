using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerSwapAttack : MonoBehaviour
    {
        [SerializeField] private PlayerSwapData _swapData;
        [SerializeField] private LayerMask _targetLayers;

        private PlayerMovement _movement;
        private PlayerStatCalculator _stats;
        private readonly List<IDamageable> _targets = new List<IDamageable>();

        public PlayerSwapData Data => _swapData;
        public Vector2 LastAttackPosition { get; private set; }
        public float LastAttackRadius { get; private set; }
        public Color LastAttackColor { get; private set; }
        public event Action AttackPerformed;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _stats = GetComponent<PlayerStatCalculator>();
        }

        public void Perform(PlayerAnimalData animal)
        {
            if (!isActiveAndEnabled || animal == null || _swapData == null) return;
            Vector2 origin = _movement.Position;
            LastAttackPosition = origin;
            LastAttackRadius = Mathf.Max(0f, _swapData.AttackRadius);
            LastAttackColor = animal.BodyColor;
            HitScan.Circle(origin, LastAttackRadius, _targetLayers, _targets);
            var damage = new DamageInfo
            {
                Amount = _stats.CalculateDirectDamage(_swapData.BaseDamage * _swapData.AttackMultiplier),
                Element = animal.Element,
                AttackName = _swapData.AttackName,
                Source = gameObject,
            };
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object targetObject && targetObject == null) continue;
                if (!target.IsAlive || !target.TakeDamage(damage) || !target.IsAlive) continue;
                if (!(target is Component component) || !TryGetEffect(animal.Element, out StatusEffect effect)) continue;
                var receiver = component.GetComponentInParent<IStatusReceiver>();
                if (receiver == null) continue;
                Vector2 direction = target.Position - origin;
                receiver.ApplyStatus(new StatusRequest
                {
                    Effect = effect,
                    Weak = true,
                    PoisonStacks = 1,
                    Direction = direction.sqrMagnitude > 0.000001f ? direction.normalized : Vector2.right,
                    Source = gameObject,
                });
            }
            // 적을 맞히지 못해도 실제 공격 범위를 표시합니다.
            AttackPerformed?.Invoke();
        }

        private static bool TryGetEffect(Element element, out StatusEffect effect)
        {
            switch (element)
            {
                case Element.Fire: effect = StatusEffect.Burn; return true;
                case Element.Water: effect = StatusEffect.Wet; return true;
                case Element.Earth: effect = StatusEffect.Root; return true;
                case Element.Wind: effect = StatusEffect.Knockback; return true;
                case Element.Electric: effect = StatusEffect.Paralyze; return true;
                case Element.Poison: effect = StatusEffect.Poison; return true;
                default: effect = default; return false;
            }
        }
    }
}
