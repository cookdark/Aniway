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

        public bool IsReady => _traits.Data != null && _distance >= _traits.Data.ImpactChargeDistance;
        public float Distance => _distance;
        public Vector2 LastImpactPosition { get; private set; }
        public event Action ImpactTriggered;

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
            _distance = Mathf.Min(_traits.Data.ImpactChargeDistance, _distance + distance);
        }

        // 공격을 시작할 때 준비된 충전만 쓸 수 있습니다. 이전 탄은 새 충전을 가져가지 못합니다.
        internal int? CaptureReadyCharge()
        {
            _movement.SampleControlledMovement();
            return IsReady ? _chargeVersion : null;
        }

        public void TryProc(int version, Vector2 center)
        {
            if (version != _chargeVersion || !IsReady || !_traits.HasTrait(PlayerTraitKind.RhinoImpact)) return;
            ResetCharge();
            LastImpactPosition = center;
            HitScan.Circle(center, _traits.Data.ImpactRadius, _targetLayers, _targets);
            var info = new DamageInfo
            {
                Amount = _stats.CalculateDirectDamage(_traits.Data.ImpactDamage),
                Element = Element.Earth,
                AttackName = "탄력 공격",
                Source = gameObject
            };
            // 추가 피해는 기본 공격 기록을 거치지 않으므로 다른 습성을 발동시키지 않습니다.
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object obj && obj == null) continue;
                if (target.IsAlive) target.TakeDamage(info);
            }
            ImpactTriggered?.Invoke();
        }

        private void OnSwapped(int previous, int current, bool automatic) => ResetCharge();

        private void ResetCharge()
        {
            _distance = 0f;
            _chargeVersion++;
        }
    }
}
