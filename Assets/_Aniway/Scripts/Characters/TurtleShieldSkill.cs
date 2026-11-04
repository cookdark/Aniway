using UnityEngine;
namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerShield), typeof(PlayerHealth))]
    public sealed class TurtleShieldSkill : PlayerSkillBehaviour
    {
        [SerializeField] private TurtleShieldData _data;
        private PlayerShield _shield;
        private PlayerHealth _health;
        public TurtleShieldData Data => _data;
        public override string SkillId => "TurtleSelfProtection";
        public override float SatietyCost => _data != null ? _data.SatietyCost : 0f;
        public override float Cooldown => _data != null ? _data.Cooldown : 0f;
        private void Awake() { _shield = GetComponent<PlayerShield>(); _health = GetComponent<PlayerHealth>(); }
        public override bool CanUse(Vector2 targetPosition) => isActiveAndEnabled && _data != null && _health.IsAlive &&
            _shield.isActiveAndEnabled && _data.ShieldAmount > 0 && _data.Duration > 0f;
        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition)) return false;
            _shield.Grant(_data.ShieldAmount, _data.Duration, this); return true;
        }
        private void OnDisable() { if (_shield != null) _shield.RemoveSource(this); }
    }
}
