using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    public sealed class BossGroundZone : MonoBehaviour
    {
        private BossAreaPattern _data;
        private BossBrain _boss;
        private float _endsAt, _tickAt;
        private readonly List<IDamageable> _hits = new List<IDamageable>();
        private const float DamageInterval = .5f;
        private const float MudRefresh = .1f;

        public void Setup(BossBrain boss, BossAreaPattern data)
        {
            _boss = boss;
            _data = data;
            _endsAt = Time.time + data.ZoneSeconds;
            _tickAt = Time.time + (data.ZoneDamagePerTick > 0 ? DamageInterval : 0f);
            var sprite = GetComponent<SpriteRenderer>();
            sprite.color = data.ZoneColor;
            transform.localScale = Vector3.one * (data.ZoneRadius * 2f / sprite.sprite.bounds.size.x);
        }

        private void Update()
        {
            if (_boss == null || !_boss.Health.IsAlive || _boss.IsPermanentlyStunned || Time.time >= _endsAt)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.time < _tickAt) return;
            float interval = _data.ZoneDamagePerTick > 0 ? DamageInterval : MudRefresh;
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
