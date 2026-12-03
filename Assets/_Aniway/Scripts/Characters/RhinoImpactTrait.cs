using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerTraits), typeof(PlayerMovement))]
    public sealed class RhinoImpactTrait : MonoBehaviour
    {
        [SerializeField] private LayerMask _targetLayers;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private PlayerTraits _traits;
        private PlayerMovement _movement;
        private PlayerPartyController _party;
        private PlayerStatCalculator _stats;
        private float _distance;
        private int _chargeVersion;

        private float ChargeDistance => Mathf.Max(0.01f, _traits.Data.ImpactChargeDistance);
        // 물리 갱신 사이에 이미 움직인 거리도 기본 공격이 읽는 시점과 동일하게 반영한다.
        private float MeasuredDistance => _distance + _movement.PendingControlledDistance;
        // PlayerTraits는 MonoBehaviour라 ?. 대신 null 비교(팀 규칙)
        private bool HasData => _traits != null && _traits.Data != null;
        public float ChargeRatio => HasData ? Mathf.Clamp01(MeasuredDistance / ChargeDistance) : 0f;
        public bool IsReady => HasData && MeasuredDistance >= ChargeDistance;
        public event Action<Vector2, Element> ImpactTriggered;
        public event Action<IDamageable, Vector2, Element, bool> ImpactHit;

        private void Awake()
        {
            _traits = GetComponent<PlayerTraits>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
            _stats = GetComponent<PlayerStatCalculator>();
        }

        private void OnEnable()
        {
            _movement.ControlledDistanceTraveled += Charge;
            _party.Swapped += OnSwapped;
        }

        private void OnDisable()
        {
            _movement.ControlledDistanceTraveled -= Charge;
            _party.Swapped -= OnSwapped;
            ResetCharge();
        }

        private void Charge(float distance)
        {
            if (!_traits.HasTrait(PlayerTraitKind.RhinoImpact)) return;
            _distance = Mathf.Min(ChargeDistance, _distance + distance);
        }

        // 발사 시점에 완충된 공격만 발동할 수 있고, 같은 충전은 한 번만 소모된다.
        internal int? CaptureReadyCharge()
        {
            _movement.SampleControlledMovement();
            return IsReady ? _chargeVersion : null;
        }

        public void TryProc(int version, IDamageable triggerTarget, Vector2 center)
        {
            if (version != _chargeVersion || !_traits.HasTrait(PlayerTraitKind.RhinoImpact) || !IsReady) return;
            _movement.SampleControlledMovement();
            ResetCharge();
            Element visualElement = _party.CurrentState.Data.Element;
            HitScan.Circle(center, _traits.Data.ImpactRadius, _targetLayers, _targets);
            var info = new DamageInfo
            {
                Amount = _stats.CalculateDirectDamage(_traits.Data.ImpactDamage),
                Element = Element.Earth,
                AttackName = "탄력 공격",
                Source = gameObject
            };
            // 충격파 피해에는 기본 공격 적중 효과를 적용하지 않습니다.
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object obj && obj == null) continue;
                if (!target.IsAlive) continue;
                Vector2 position = target.Position;
                var health = target as EnemyHealth;
                int previousHp = health != null ? health.Hp : 0;
                if (!target.TakeDamage(info) || (health != null && health.Hp >= previousHp)) continue;
                ImpactHit?.Invoke(target, position, visualElement, ReferenceEquals(target, triggerTarget));
            }
            ImpactTriggered?.Invoke(center, visualElement);
        }

        private void OnSwapped(int previous, int current, bool automatic) => ResetCharge();

        private void ResetCharge()
        {
            _distance = 0f;
            _chargeVersion++;
        }
    }
}
