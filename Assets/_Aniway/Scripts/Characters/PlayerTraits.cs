using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerPartyController))]
    public sealed class PlayerTraits : MonoBehaviour
    {
        [SerializeField] private PlayerTraitData _data;
        private PlayerPartyController _party;
        private PlayerStatCalculator _stats;
        private FoxFireTrait _fox;
        private WindStepTrait _wind;
        private PoisonFangsTrait _poison;
        private RhinoImpactTrait _impact;
        private PlayerTraitKind _inherited;
        internal event System.Action<Vector2> OpeningHitConfirmed;
        public PlayerTraitData Data => _data;
        public PlayerTraitKind InheritedTraits => _inherited;
        public float PurificationSpeedMultiplier => HasTrait(PlayerTraitKind.TurtlePurification)
            ? _data.PurificationSpeedMultiplier : 1f;
        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _stats = GetComponent<PlayerStatCalculator>();
            _fox = GetComponent<FoxFireTrait>();
            _wind = GetComponent<WindStepTrait>();
            _poison = GetComponent<PoisonFangsTrait>();
            _impact = GetComponent<RhinoImpactTrait>();
        }
        public bool HasTrait(PlayerTraitKind trait)
        {
            if (!isActiveAndEnabled || _data == null || !_party.IsReady || _party.IsGameOver ||
                _party.CurrentState == null || !_party.CurrentState.IsPlayable) return false;
            if (((_party.CurrentState.Data.NativeTraits | _inherited) & trait) == 0) return false;
            if (trait == PlayerTraitKind.FoxFire) return _fox != null && _fox.isActiveAndEnabled;
            if (trait == PlayerTraitKind.WindStep) return _wind != null && _wind.isActiveAndEnabled;
            if (trait == PlayerTraitKind.PoisonFangs) return _poison != null && _poison.isActiveAndEnabled;
            if (trait == PlayerTraitKind.RhinoImpact) return _impact != null && _impact.isActiveAndEnabled;
            return true;
        }
        // 이후 귀향 담당이 계승 결과를 전달할 연결점입니다. 작별 절차 자체는 구현하지 않습니다.
        public void SetInheritedTraits(PlayerTraitKind traits) => _inherited = traits;
        public PlayerBasicAttackContext BeginBasicAttack()
        {
            if (!isActiveAndEnabled || _data == null) return null;
            bool fox = HasTrait(PlayerTraitKind.FoxFire);
            int poison = HasTrait(PlayerTraitKind.PoisonFangs) ? _data.PoisonStacks : 0;
            int? impact = HasTrait(PlayerTraitKind.RhinoImpact) ? _impact.CaptureReadyCharge() : null;
            bool opening = HasTrait(PlayerTraitKind.PlatypusOpening);
            return fox || poison > 0 || impact.HasValue || opening
                ? new PlayerBasicAttackContext(this, fox, poison, impact, opening) : null;
        }

        internal void ApplyHit(bool first, bool foxEnabled, int poisonStacks, int? impactCharge,
            IDamageable target, Vector2 impactPosition)
        {
            if (_poison != null && poisonStacks > 0) _poison.Apply(target, poisonStacks);
            if (first && foxEnabled && _fox != null) _fox.TryProc(target);
            if (first && impactCharge.HasValue && _impact != null)
                _impact.TryProc(impactCharge.Value, impactPosition);
        }

        internal void ApplyOpeningHit(IDamageable target)
        {
            if (target is Object obj && obj == null) return;
            if (!target.IsAlive) return;
            if (target.TakeDamage(new DamageInfo
            {
                Amount = _stats != null ? _stats.CalculateDirectDamage(_data.OpeningDamage) : _data.OpeningDamage,
                Element = Element.Electric,
                AttackName = "빈틈 감지",
                Source = gameObject
            })) OpeningHitConfirmed?.Invoke(target.Position);
        }
    }
}
