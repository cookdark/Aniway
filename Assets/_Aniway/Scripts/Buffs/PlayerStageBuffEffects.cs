using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerBuffs))]
    public sealed class PlayerStageBuffEffects : MonoBehaviour
    {
        [SerializeField] private LineRenderer _outline;
        private PlayerBuffs _buffs;
        private PlayerSkillController _skills;
        private PlayerShield _shield;
        private PlayerMovement _movement;
        private PlayerBasicProjectilePool _projectiles;
        private PlayerStatCalculator _stats;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private LayerMask _enemyLayers;
        private float _nextVenomAt, _hideAt;
        private int _comboVersion, _counterVersion, _focusHits;
        private float _focusUntil;
        private IDamageable _focusTarget;
        private bool _counterReady;
        internal int CounterVersion => _counterReady ? _counterVersion : 0;
        public bool ComboReady { get; private set; }
        internal int ComboVersion => ComboReady ? _comboVersion : 0;
        internal bool UsesHitEffects => ComboReady || _buffs.Find(BuffStat.FollowThrough) != null ||
            _buffs.Find(BuffStat.VenomBurst) != null || _counterReady ||
            _buffs.Find(BuffStat.Ricochet) != null || _buffs.Find(BuffStat.FocusedHunt) != null ||
            _buffs.Find(BuffStat.ControlOpening) != null || _buffs.Find(BuffStat.HuntingFlow) != null ||
            _buffs.Find(BuffStat.LongThreat) != null || _buffs.Find(BuffStat.ClosePressure) != null;
        internal Vector2 AttackOrigin => _movement.AttackOrigin;
        internal float BasicDamageBonus => _stats.BasicDamageBonus;
        internal float ContaminationMultiplier => _stats.ContaminationMultiplier;

        private void Awake()
        {
            _buffs = GetComponent<PlayerBuffs>();
            _skills = GetComponent<PlayerSkillController>();
            _shield = GetComponent<PlayerShield>();
            _movement = GetComponent<PlayerMovement>();
            _projectiles = GetComponent<PlayerBasicProjectilePool>();
            _stats = GetComponent<PlayerStatCalculator>();
            _enemyLayers = LayerMask.GetMask("Enemy");
        }

        private void OnEnable()
        {
            if (_skills != null) _skills.SkillUsed += ChargeCombo;
            if (_shield != null) _shield.Granted += OnShieldGranted;
        }

        private void OnDisable()
        {
            if (_skills != null) _skills.SkillUsed -= ChargeCombo;
            if (_shield != null) _shield.Granted -= OnShieldGranted;
            if (_outline != null) _outline.enabled = false;
        }

        private void Update()
        {
            if (_outline != null && _outline.enabled && Time.time >= _hideAt) _outline.enabled = false;
        }

        internal void Clear()
        {
            ComboReady = false;
            _counterReady = false;
            _focusTarget = null;
            _focusHits = 0;
            _nextVenomAt = 0f;
            if (_outline != null) _outline.enabled = false;
        }

        private void ChargeCombo(PlayerSkillBehaviour skill)
        {
            if (ComboReady || _buffs.Find(BuffStat.SkillCombo) == null) return;
            _comboVersion++;
            ComboReady = true;
        }

        internal float ComboBonus(int version)
        {
            if (version == 0 || version != ComboVersion) return 0f;
            var buff = _buffs.Find(BuffStat.SkillCombo);
            return buff != null ? buff.Amount : 0f;
        }

        internal void ConsumeCombo(int version)
        {
            if (version != 0 && version == ComboVersion) ComboReady = false;
        }

        internal void ChargePurificationCounter()
        {
            if (_counterReady || _buffs.Find(BuffStat.PurificationCounter) == null) return;
            _counterVersion++;
            _counterReady = true;
        }

        internal float CounterBonus(int version) => version != 0 && version == CounterVersion
            ? _buffs.Total(BuffStat.PurificationCounter) : 0f;

        internal void ConsumeCounter(int version)
        {
            if (version != 0 && version == CounterVersion) _counterReady = false;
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

        internal float SituationBonus(IDamageable target, float distance, bool projectile)
        {
            float result = 0f;
            var longThreat = _buffs.Find(BuffStat.LongThreat);
            if (projectile && longThreat != null && distance >= longThreat.Radius) result += longThreat.Amount;
            var closePressure = _buffs.Find(BuffStat.ClosePressure);
            if (closePressure != null && distance <= closePressure.Radius) result += closePressure.Amount;
            var opening = _buffs.Find(BuffStat.ControlOpening);
            if (opening != null && target is Component body)
            {
                var status = body.GetComponentInParent<EnemyStatus>();
                var boss = body.GetComponentInParent<BossBrain>();
                if ((status != null && status.IsControlled) || (boss != null && boss.Current == BossBrain.State.Stagger))
                    result += opening.Amount;
            }
            return result;
        }

        internal void RewardDirectKill() => _skills?.RewardDirectKill();

        internal bool TryRicochet(IDamageable previous, Vector2 impact, DamageInfo damage,
            float speed, float radius, Color color, LayerMask walls)
        {
            var buff = _buffs.Find(BuffStat.Ricochet);
            if (buff == null || _projectiles == null) return false;
            var targets = new List<IDamageable>();
            HitScan.Circle(impact, buff.Radius, _enemyLayers, targets);
            IDamageable nearest = null;
            float best = float.PositiveInfinity;
            foreach (var target in targets)
            {
                if (ReferenceEquals(previous, target) || !target.IsAlive) continue;
                Vector2 offset = target.Position - impact;
                float distance = offset.sqrMagnitude;
                if (distance <= .000001f || distance >= best ||
                    Physics2D.Linecast(impact, target.Position, walls).collider != null) continue;
                nearest = target;
                best = distance;
            }
            if (nearest == null) return false;
            damage.Amount = Mathf.Max(1, Mathf.RoundToInt(damage.Amount * buff.Amount));
            damage.AttackName = buff.DisplayName;
            damage.IsBasicAttack = false;
            var shot = new PlayerBasicProjectileShot
            {
                Damage = damage, Speed = speed, Radius = radius, Range = buff.Radius,
                Color = color, IgnoreTarget = previous,
            };
            return _projectiles.Fire(shot, impact, nearest.Position - impact);
        }

        internal bool TryGetSplitShot(int originalDamage, out int damage, out Quaternion turn)
        {
            var buff = _buffs.Find(BuffStat.SplitShot);
            damage = buff != null ? Mathf.RoundToInt(originalDamage * buff.Amount) : 0;
            turn = buff != null ? Quaternion.Euler(0f, 0f, buff.Angle) : Quaternion.identity;
            return damage > 0;
        }

        internal void FollowThrough(Vector2 origin, Vector2 direction, int basicDamage)
        {
            var buff = _buffs.Find(BuffStat.FollowThrough);
            if (buff == null) return;
            float half = buff.Angle * .5f;
            HitScan.Sector(origin, direction, buff.Radius, half, _enemyLayers, _targets);
            Deal(buff, Mathf.RoundToInt(basicDamage * buff.Amount), Element.None);
            Draw(origin, direction, buff.Radius, half, new Color(1f, .75f, .35f));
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
            Pulse(buff, origin, Element.Poison, new Color(.35f, .9f, .38f));
        }

        private void OnShieldGranted(Object source)
        {
            var buff = _buffs.Find(BuffStat.ShieldPulse);
            if (buff != null && source is PlayerSkillBehaviour)
                Pulse(buff, _movement.Position, Element.Water, new Color(.3f, .8f, 1f));
        }

        private void Pulse(BuffData buff, Vector2 origin, Element element, Color color)
        {
            HitScan.Circle(origin, buff.Radius, _enemyLayers, _targets);
            Deal(buff, buff.BonusDamage, element);
            Draw(origin, Vector2.right, buff.Radius, 180f, color);
        }

        // 추가 공격은 기본 공격 기록을 만들지 않으므로 다른 버프나 습성을 다시 부르지 않습니다.
        private void Deal(BuffData buff, int damage, Element element)
        {
            if (damage <= 0) return;
            var hit = new DamageInfo { Amount = damage, AttackName = buff.DisplayName, Element = element, Source = gameObject };
            foreach (IDamageable target in _targets)
                if (target.IsAlive) target.TakeDamage(hit);
        }

        private void Draw(Vector2 origin, Vector2 direction, float radius, float halfAngle, Color color)
        {
            if (_outline == null) return;
            const int segments = 32;
            bool circle = halfAngle >= 180f;
            _outline.loop = true;
            _outline.startColor = _outline.endColor = color;
            _outline.positionCount = circle ? segments : segments + 2;
            int start = circle ? 0 : 1;
            if (!circle) _outline.SetPosition(0, origin);
            for (int i = 0; i < (circle ? segments : segments + 1); i++)
                _outline.SetPosition(start + i, origin + MathUtil.Rotate(direction, Mathf.Lerp(-halfAngle, halfAngle, i / (float)segments)) * radius);
            _hideAt = Time.time + .18f;
            _outline.enabled = true;
        }
    }
}
