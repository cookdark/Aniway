using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerBossEffects : MonoBehaviour
    {
        [SerializeField] private Transform _visual;
        [SerializeField, Min(0f)] private float _liftHeight = .65f;
        private Vector3 _visualBase;
        private float _launchStartedAt;
        private bool _visualLifted;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerPartyController _party;
        private float _mudUntil, _mudSpeed = 1f, _rollUntil, _launchUntil, _silenceUntil, _rootUntil;
        private const float RollBleedInterval = .5f;
        private float _rollBleedNextAt;
        private int _rollBleedDamage;
        private GameObject _rollSource;
        private readonly List<BossGroundZone> _mudZones = new List<BossGroundZone>();
        private readonly float[] _poisonUntil = new float[RunSetup.PartySize];
        private readonly float[] _poisonNext = new float[RunSetup.PartySize];
        private readonly int[] _poisonStacks = new int[RunSetup.PartySize];

        public bool BlocksMovement => Time.time < Mathf.Max(_rollUntil, Mathf.Max(_rootUntil, _launchUntil));
        public bool BlocksAttack => Time.time < _launchUntil;
        public bool BlocksSkill => BlocksAttack || HasSilence;
        internal bool HasSilence => Time.time < _silenceUntil;
        internal bool HasDeathRoll => Time.time < _rollUntil;
        public float MoveMultiplier
        {
            get
            {
                if (BlocksMovement) return 0f;
                float speed = Time.time < _mudUntil ? _mudSpeed : 1f;
                var zone = MudAtFeet();
                return zone != null ? Mathf.Min(speed, zone.SpeedMultiplier) : speed;
            }
        }

        internal void AddMudZone(BossGroundZone zone) => _mudZones.Add(zone);
        internal void RemoveMudZone(BossGroundZone zone) => _mudZones.Remove(zone);

        private BossGroundZone MudAtFeet()
        {
            if (_mudZones.Count == 0 || !_health.IsAlive || _health.IsInvulnerable) return null;
            BossGroundZone chosen = null;
            foreach (var zone in _mudZones)
            {
                if (zone != null && zone.Contains(_health.Position) &&
                    (chosen == null || zone.SpeedMultiplier < chosen.SpeedMultiplier ||
                     (zone.SpeedMultiplier == chosen.SpeedMultiplier && zone.EndsAt > chosen.EndsAt)))
                    chosen = zone;
            }
            return chosen;
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
            if (_visual != null) _visualBase = _visual.localPosition;
        }

        private void OnEnable() => _party.Swapped += OnSwap;
        private void OnDisable()
        {
            _party.Swapped -= OnSwap;
            if (_visualLifted && _visual != null) _visual.localPosition = _visualBase;
            _visualLifted = false;
        }

        private void LateUpdate()
        {
            if (_visual == null) return;
            if (BlocksAttack)
            {
                float t = Mathf.InverseLerp(_launchStartedAt, _launchUntil, Time.time);
                _visual.localPosition = _visualBase + Vector3.up * (Mathf.Sin(t * Mathf.PI) * _liftHeight);
                _visualLifted = true;
            }
            else if (_visualLifted)
            {
                _visual.localPosition = _visualBase;
                _visualLifted = false;
            }
        }

        private void OnSwap(int oldIndex, int newIndex, bool automatic)
        {
            ClearDeathRoll();
            _silenceUntil = 0f;
            _rootUntil = 0f;
        }

        internal void ClearDeathRollFrom(GameObject source)
        {
            if (_rollSource == source) ClearDeathRoll();
        }

        private void ClearDeathRoll()
        {
            _rollUntil = 0f;
            _rollBleedNextAt = 0f;
            _rollBleedDamage = 0;
            _rollSource = null;
        }

        // tick: 장판처럼 시간마다 주는 피해면 true → 맞음이 아니라 정화를 끊지 않는다(PlayerHealth.TakeTickDamage)
        internal static void Hit(IDamageable target, DamageInfo damage, BossPlayerEffect effect,
            float seconds, float secondary, bool applyOnZeroDamage = false, bool tick = false,
            int deathRollBleedDamage = 0)
        {
            if (!(target is PlayerHealth health) || !health.IsAlive) return;
            var status = health.GetComponent<PlayerBossEffects>();
            int slot = status != null ? status._party.CurrentSlotIndex : -1;
            bool accepted = damage.Amount > 0 ? (tick ? health.TakeTickDamage(damage) : health.TakeDamage(damage))
                : applyOnZeroDamage && !health.IsInvulnerable;
            if (accepted && effect != BossPlayerEffect.None && status != null &&
                slot == status._party.CurrentSlotIndex && health.IsAlive)
                status.Apply(effect, seconds, secondary, deathRollBleedDamage, damage.Source);
        }

        private void Apply(BossPlayerEffect effect, float seconds, float secondary, int deathRollBleedDamage, GameObject source)
        {
            float until = Time.time + Mathf.Max(0f, seconds);
            switch (effect)
            {
                case BossPlayerEffect.Mud:
                    _mudUntil = until;
                    _mudSpeed = Mathf.Clamp01(secondary);
                    break;
                case BossPlayerEffect.DeathRoll:
                    if (seconds > 0f && deathRollBleedDamage > 0)
                    {
                        if (_rollBleedDamage == 0 || Time.time >= _rollUntil)
                            _rollBleedNextAt = Time.time + RollBleedInterval;
                        _rollBleedDamage = deathRollBleedDamage;
                    }
                    _rollUntil = Mathf.Max(_rollUntil, until);
                    _rollSource = source;
                    break;
                case BossPlayerEffect.Launch:
                    if (until > _launchUntil)
                    {
                        _launchStartedAt = Time.time;
                        _launchUntil = until;
                    }
                    break;
                case BossPlayerEffect.Silence:
                    _silenceUntil = Mathf.Max(_silenceUntil, until);
                    _rootUntil = Mathf.Max(_rootUntil, Time.time + secondary);
                    break;
                case BossPlayerEffect.Poison:
                    int slot = _party.CurrentSlotIndex;
                    if (slot < 0) return;
                    if (Time.time >= _poisonUntil[slot])
                    {
                        _poisonStacks[slot] = 0;
                        _poisonNext[slot] = Time.time + 1f;
                    }
                    _poisonUntil[slot] = until;
                    _poisonStacks[slot] = Mathf.Min(5, _poisonStacks[slot] + 1);
                    break;
            }
            if (BlocksMovement) _movement.CancelCurrentMotion();
        }

        private void Update()
        {
            UpdateRollBleed();
            for (int slot = 0; slot < _poisonStacks.Length; slot++)
            {
                if (_poisonStacks[slot] == 0 || Time.time < _poisonNext[slot]) continue;
                if (_poisonNext[slot] > _poisonUntil[slot] + .001f || !_party.IsPlayable(slot))
                {
                    _poisonStacks[slot] = 0;
                    continue;
                }
                _poisonNext[slot] += 1f;
                PlayerAnimalState animal = _party.GetState(slot);
                int damage = Mathf.Min(_poisonStacks[slot], animal.Hp - 1);
                if (damage <= 0) continue;
                if (slot == _party.CurrentSlotIndex)
                    _health.TakeTickDamage(new DamageInfo { Amount = damage, AttackName = "중독", Element = Element.Poison });
                else
                    animal.LoseHp(damage);
            }
        }

        private void UpdateRollBleed()
        {
            // 마지막 틱이 속박 종료 시각과 같으면 그 틱까지 적용합니다.
            while (_rollBleedDamage > 0 && _health.IsAlive && Time.time >= _rollBleedNextAt &&
                _rollBleedNextAt <= _rollUntil + .001f)
            {
                _rollBleedNextAt += RollBleedInterval;
                _health.TakeTickDamage(new DamageInfo { Amount = _rollBleedDamage, AttackName = "출혈" });
            }
            if (_rollUntil > 0f && Time.time >= _rollUntil) ClearDeathRoll();
        }

        public void AppendStatus(StringBuilder text)
        {
            var mud = MudAtFeet();
            Append(text, "진흙", mud != null ? Mathf.Max(mud.EndsAt, _mudUntil) : _mudUntil);
            Append(text, "데스롤 · 교대로 해제", _rollUntil);
            if (_rollBleedDamage > 0) Append(text, "출혈 · 교대로 해제", _rollUntil);
            Append(text, "띄워 올림", _launchUntil);
            Append(text, "스킬 봉인 · 교대로 해제", _silenceUntil);
            Append(text, "속박", _rootUntil);
            int slot = _party.CurrentSlotIndex;
            if (slot >= 0 && _poisonStacks[slot] > 0) Append(text, "중독", _poisonUntil[slot]);
        }

        private static void Append(StringBuilder text, string name, float until)
        {
            if (Time.time < until) text.Append($"{name} {until - Time.time:0.0}초   ");
        }
    }
}
