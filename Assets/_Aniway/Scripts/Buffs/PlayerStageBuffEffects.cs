using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerBuffs))]
    public sealed class PlayerStageBuffEffects : MonoBehaviour
    {
        [SerializeField] private FxSlot _followThroughFx = new FxSlot();
        [SerializeField] private FxSlot _shieldPulseFx = new FxSlot();
        [SerializeField] private FxSlot _venomBurstFx = new FxSlot();
        private PlayerBuffs _buffs;
        private PlayerShield _shield;
        private PlayerMovement _movement;
        private PlayerStatCalculator _stats;
        private PlayerPartyController _party;
        private Material _skillPaletteMaterial;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private LayerMask _enemyLayers;
        private float _nextVenomAt;
        private int _focusHits;
        private float _focusUntil;
        private IDamageable _focusTarget;
        internal bool UsesHitEffects => _buffs.Find(BuffStat.FollowThrough) != null ||
            _buffs.Find(BuffStat.VenomBurst) != null ||
            _buffs.Find(BuffStat.Ricochet) != null || _buffs.Find(BuffStat.FocusedHunt) != null ||
            _buffs.Find(BuffStat.LongThreat) != null || _buffs.Find(BuffStat.ClosePressure) != null;
        internal Vector2 AttackOrigin => _movement.AttackOrigin;
        internal float BasicDamageBonus => _stats.BasicDamageBonus;
        internal float ContaminationMultiplier => _stats.ContaminationMultiplier;

        private void Awake()
        {
            _buffs = GetComponent<PlayerBuffs>();
            _shield = GetComponent<PlayerShield>();
            _movement = GetComponent<PlayerMovement>();
            _stats = GetComponent<PlayerStatCalculator>();
            _party = GetComponent<PlayerPartyController>();
            _skillPaletteMaterial = Resources.Load<Material>("InheritedSkillPalette");
            _enemyLayers = LayerMask.GetMask("Enemy");
        }

        private void OnEnable()
        {
            if (_shield != null) _shield.Granted += OnShieldGranted;
        }

        private void OnDisable()
        {
            if (_shield != null) _shield.Granted -= OnShieldGranted;
        }

        internal void Clear()
        {
            _focusTarget = null;
            _focusHits = 0;
            _nextVenomAt = 0f;
        }

        internal float FocusBonus(IDamageable target)
        {
            var buff = _buffs.Find(BuffStat.FocusedHunt);
            return buff != null && ReferenceEquals(_focusTarget, target) && Time.time < _focusUntil
                ? Mathf.Min(_focusHits, buff.BonusDamage) * buff.Amount : 0f;
        }

        internal void RegisterFocus(IDamageable target)
        {
            var buff = _buffs.Find(BuffStat.FocusedHunt);
            if (buff == null) return;
            bool continuing = ReferenceEquals(_focusTarget, target) && Time.time < _focusUntil;
            _focusHits = continuing ? Mathf.Min(buff.BonusDamage, _focusHits + 1) : 1;
            _focusTarget = target.IsAlive ? target : null;
            _focusUntil = Time.time + buff.Cooldown;
        }

        internal float SituationBonus(float distance, bool projectile)
        {
            float result = 0f;
            var longThreat = _buffs.Find(BuffStat.LongThreat);
            if (projectile && longThreat != null && distance >= longThreat.Radius) result += longThreat.Amount;
            var closePressure = _buffs.Find(BuffStat.ClosePressure);
            if (closePressure != null && distance <= closePressure.Radius) result += closePressure.Amount;
            return result;
        }

        internal bool TryPrepareRicochet(IDamageable previous, Vector2 impact, LayerMask targets, LayerMask walls,
            ref DamageInfo damage, out Vector2 direction, out float range)
        {
            direction = Vector2.zero;
            range = 0f;
            var buff = _buffs.Find(BuffStat.Ricochet);
            if (buff == null) return false;

            HitScan.Circle(impact, buff.Radius, targets, _targets);
            float best = float.PositiveInfinity;
            foreach (var target in _targets)
            {
                if (ReferenceEquals(previous, target) || !target.IsAlive) continue;
                Vector2 offset = target.Position - impact;
                float distance = offset.sqrMagnitude;
                if (distance <= .000001f || distance >= best ||
                    Physics2D.Linecast(impact, target.Position, walls).collider != null) continue;
                direction = offset;
                best = distance;
            }
            if (float.IsPositiveInfinity(best)) return false;

            range = buff.Radius;
            damage.Amount = Mathf.Max(1, Mathf.RoundToInt(damage.Amount * buff.Amount));
            damage.AttackName = buff.DisplayName;
            damage.IsBasicAttack = false;
            return true;
        }

        internal bool TryPrepareSplitShot(ref DamageInfo damage, out Quaternion turn)
        {
            turn = Quaternion.identity;
            var buff = _buffs.Find(BuffStat.SplitShot);
            if (buff == null) return false;

            int amount = Mathf.RoundToInt(damage.Amount * buff.Amount);
            if (amount <= 0) return false;

            turn = Quaternion.Euler(0f, 0f, buff.Angle);
            damage.Amount = amount;
            damage.AttackName = buff.DisplayName;
            damage.IsBasicAttack = false;
            return true;
        }

        internal void FollowThrough(Vector2 origin, Vector2 direction, int basicDamage)
        {
            var buff = _buffs.Find(BuffStat.FollowThrough);
            if (buff == null) return;
            Element element = _party?.CurrentState?.Data?.Element ?? Element.None;
            float half = buff.Angle * .5f;
            HitScan.Sector(origin, direction, buff.Radius, half, _enemyLayers, _targets);
            Deal(buff, Mathf.RoundToInt(basicDamage * buff.Amount), Element.None);
            Material palette = element != Element.None ? _skillPaletteMaterial : null;
            FrameFx visual = FrameFx.SpawnInRadius(_followThroughFx, origin, buff.Radius,
                Vector2.SignedAngle(Vector2.right, direction), palette);
            if (visual != null && palette != null)
                visual.ApplySkillPalette(AnimalFxData.InheritedSkillPalette(element), new Vector2(.15f, 1f));
        }

        internal bool CanBurstVenom(IDamageable target)
        {
            if (Time.time < _nextVenomAt || _buffs.Find(BuffStat.VenomBurst) == null || !(target is Component component))
                return false;
            var status = component.GetComponentInParent<EnemyStatus>();
            return status != null && status.IsPoisoned;
        }

        internal void BurstVenom(Vector2 origin)
        {
            var buff = _buffs.Find(BuffStat.VenomBurst);
            if (buff == null || Time.time < _nextVenomAt) return;
            _nextVenomAt = Time.time + buff.Cooldown;
            Pulse(buff, origin, Element.Poison, _venomBurstFx);
        }

        private void OnShieldGranted(Object source)
        {
            var buff = _buffs.Find(BuffStat.ShieldPulse);
            if (buff != null && source is PlayerSkillBehaviour)
                Pulse(buff, _movement.Position, Element.Water, _shieldPulseFx);
        }

        private void Pulse(BuffData buff, Vector2 origin, Element element, FxSlot fx)
        {
            HitScan.Circle(origin, buff.Radius, _enemyLayers, _targets);
            Deal(buff, buff.BonusDamage, element);
            FrameFx.SpawnInRadius(fx, origin, buff.Radius);
        }

        // 추가 공격은 기본 공격 기록을 만들지 않으므로 다른 버프나 습성을 다시 부르지 않습니다.
        private void Deal(BuffData buff, int damage, Element element)
        {
            if (damage <= 0) return;
            var hit = new DamageInfo { Amount = damage, AttackName = buff.DisplayName, Element = element, Source = gameObject };
            foreach (IDamageable target in _targets)
                if (target.IsAlive) target.TakeDamage(hit);
        }
    }
}
