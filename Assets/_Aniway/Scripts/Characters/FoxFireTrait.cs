using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerTraits), typeof(FoxFirePool))]
    public sealed class FoxFireTrait : MonoBehaviour
    {
        private const int ShotCount = 3;
        private const float RepeatDamageMultiplier = .5f;
        private const float RepeatDelay = .1f;

        private readonly List<Vector2> _origins = new List<Vector2>();
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private PlayerTraits _traits;
        private FoxFirePool _pool;

        private void Awake()
        {
            _traits = GetComponent<PlayerTraits>();
            _pool = GetComponent<FoxFirePool>();
        }

        private void OnEnable() => EnemyHealth.AnyResolved += OnEnemyResolved;

        private void OnDisable()
        {
            EnemyHealth.AnyResolved -= OnEnemyResolved;
            _origins.Clear();
        }

        private void OnEnemyResolved(EnemyHealth enemy, bool purified)
        {
            if (enemy.gameObject.scene == gameObject.scene && _pool.IsReady && _traits.HasTrait(PlayerTraitKind.FoxFire))
                _origins.Add(enemy.Position);
        }

        private void LateUpdate()
        {
            // 같은 범위 공격으로 쓰러질 적에게 미리 탄을 배정하지 않도록 이번 프레임의 처리를 마친 뒤 발사합니다.
            foreach (Vector2 origin in _origins)
                LaunchBurst(origin);
            _origins.Clear();
        }

        private void LaunchBurst(Vector2 origin)
        {
            PlayerTraitData data = _traits.Data;
            HitScan.Circle(origin, data.FoxTargetRadius, LayerMask.GetMask("Enemy"), _targets);
            if (_targets.Count == 0) return;

            _targets.Sort((a, b) => (a.Position - origin).sqrMagnitude.CompareTo((b.Position - origin).sqrMagnitude));
            for (int i = 0; i < ShotCount; i++)
            {
                int repeat = i / _targets.Count;
                float multiplier = repeat == 0 ? 1f : RepeatDamageMultiplier;
                _pool.Fire(_targets[i % _targets.Count], origin, data, multiplier, repeat * RepeatDelay);
            }
        }
    }
}
