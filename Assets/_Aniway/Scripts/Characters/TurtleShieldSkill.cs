using UnityEngine;
namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerShield), typeof(PlayerHealth), typeof(TurtleShieldBurst))]
    [RequireComponent(typeof(PlayerStatCalculator))]
    public sealed class TurtleShieldSkill : PlayerSkillBehaviour
    {
        [SerializeField] private TurtleShieldData _data;
        [SerializeField] private LayerMask _targetLayers;
        private PlayerShield _shield;
        private PlayerHealth _health;
        private TurtleShieldBurst _burst;
        private PlayerStatCalculator _stats;
        public TurtleShieldData Data => _data;
        public override string SkillId => "TurtleSelfProtection";
        public override float SatietyCost => _data != null ? _data.SatietyCost : 0f;
        public override float Cooldown => _data != null ? _data.Cooldown : 0f;
        private void Awake()
        {
            _shield = GetComponent<PlayerShield>();
            _health = GetComponent<PlayerHealth>();
            _burst = GetComponent<TurtleShieldBurst>();
            _stats = GetComponent<PlayerStatCalculator>();
        }
        public override bool CanUse(Vector2 targetPosition) => isActiveAndEnabled && _data != null && _health.IsAlive &&
            _shield.isActiveAndEnabled && _burst != null && _burst.isActiveAndEnabled &&
            _targetLayers.value != 0 && _data.ShieldAmount > 0 && _data.Duration > 0f;
        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition) || !_burst.Schedule(_data, _targetLayers, CastElement)) return false;
            _shield.Grant(_stats.CalculateSkillPower(_data.ShieldAmount), _data.Duration, this, decays: true);
            return true;
        }
        private void OnDisable() { if (_shield != null) _shield.RemoveSource(this); }
    }
}
