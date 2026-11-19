using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    public sealed class BossGroundZone : MonoBehaviour
    {
        private BossAreaPattern _data;
        private BossBrain _boss;
        private PlayerBossEffects _mudTarget;
        private SpriteRenderer _sprite;
        private float _endsAt, _tickAt;
        private readonly List<IDamageable> _hits = new List<IDamageable>();
        private const float DamageInterval = .5f;
        private const float EffectInterval = .1f;
        private static readonly Color MudWarningColor = new Color(.92f, .53f, .22f, .85f);

        internal static event System.Action<BossGroundZone, BossAreaPattern> AnyStarted, AnyMudBurst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFxEvents() { AnyStarted = null; AnyMudBurst = null; }

        internal float SpeedMultiplier => Mathf.Clamp01(_data.ZoneSpeedMultiplier);
        internal float EndsAt => _endsAt;
        private bool IsExpired => _boss == null || !_boss.Health.IsAlive || _boss.IsPermanentlyStunned || Time.time >= _endsAt;

        internal bool Contains(Vector2 position) => isActiveAndEnabled && !IsExpired &&
            (position - (Vector2)transform.position).sqrMagnitude <= _data.ZoneRadius * _data.ZoneRadius;

        public void Setup(BossBrain boss, BossAreaPattern data)
        {
            _boss = boss;
            _data = data;
            _endsAt = Time.time + data.ZoneSeconds;
            _tickAt = Time.time + (data.ZoneDamagePerTick > 0 ? DamageInterval : 0f);
            _sprite = GetComponent<SpriteRenderer>();
            _sprite.color = data.ZoneColor;
            transform.localScale = Vector3.one * (data.ZoneRadius * 2f / _sprite.sprite.bounds.size.x);
            if (data.ZoneEffect == BossPlayerEffect.Mud && data.ZoneDamagePerTick <= 0 && boss.Target != null &&
                (boss.TargetLayers.value & (1 << boss.Target.gameObject.layer)) != 0 &&
                boss.Target.TryGetComponent(out _mudTarget))
                _mudTarget.AddMudZone(this);
            AnyStarted?.Invoke(this, data);
        }

        internal void BurstMud(HashSet<IDamageable> targets)
        {
            if (!isActiveAndEnabled || IsExpired || _data.ZoneEffect != BossPlayerEffect.Mud) return;
            if (targets != null)
            {
                HitScan.Circle(transform.position, _data.ZoneRadius, _boss.TargetLayers, _hits);
                foreach (IDamageable target in _hits)
                    if (Contains(target.Position)) targets.Add(target);
            }
            var fx = _boss.Settings.Fx;
            Sprite ring = fx != null ? fx.RingSprite : _sprite.sprite;
            FxBurst.Spawn(_sprite.sprite, transform.position, MudWarningColor, _data.ZoneRadius * .8f, .18f, order: _sprite.sortingOrder + 1);
            FxBurst.Spawn(ring, transform.position, MudWarningColor, _data.ZoneRadius, .27f, order: _sprite.sortingOrder + 2);
            AnyMudBurst?.Invoke(this, _data);
            // 폭발하는 프레임부터 장판 감속을 해제합니다.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            if (_mudTarget != null) _mudTarget.RemoveMudZone(this);
        }

        private void Update()
        {
            if (IsExpired)
            {
                Destroy(gameObject);
                return;
            }
            if (_data.ZoneEffect == BossPlayerEffect.Mud)
            {
                // 예고가 취소되면 기본색으로 돌아갑니다. 예고 도중 착지한 진흙도 바로 반응합니다.
                bool preparing = _boss.IsTelegraphing && _boss.CurrentPattern is BossAreaPattern { BurstsMud: true };
                float pulse = .45f + .55f * Mathf.PingPong(Time.time * 10f, 1f);
                _sprite.color = preparing ? Color.Lerp(_data.ZoneColor, MudWarningColor, pulse) : _data.ZoneColor;
                // 진흙 감속은 캐릭터 발 위치로 매번 확인합니다.
                if (_data.ZoneDamagePerTick <= 0) return;
            }
            if (Time.time < _tickAt) return;
            float interval = _data.ZoneDamagePerTick > 0 ? DamageInterval : EffectInterval;
            _tickAt += interval;
            HitScan.Circle(transform.position, _data.ZoneRadius, _boss.TargetLayers, _hits);
            var damage = new DamageInfo
            {
                Amount = _data.ZoneDamagePerTick, AttackName = _data.PatternName, Source = _boss.gameObject
            };
            foreach (IDamageable target in _hits)
                PlayerBossEffects.Hit(target, damage, _data.ZoneEffect, interval * 1.5f,
                    _data.ZoneSpeedMultiplier, applyOnZeroDamage: true, tick: true);   // 장판 피해는 틱(정화를 끊지 않는다)
        }
    }
}
