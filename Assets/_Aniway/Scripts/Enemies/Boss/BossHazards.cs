using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>보스가 방에 내놓은 것들: 탄막 장치·가스통·장판·드론. 영구 기절하거나 처치되면 한꺼번에 없앤다.</summary>
    public class BossHazards
    {
        readonly List<GameObject> _things = new List<GameObject>();
        readonly List<EnemyHealth> _minions = new List<EnemyHealth>();
        readonly List<EnemyProjectile> _projectiles = new List<EnemyProjectile>();

        readonly List<BarrageDevice> _devices = new List<BarrageDevice>();
        /// <summary>이 시각이 지나야 다시 소환할 수 있다.</summary>
        public float NextSummonAt;

        public bool DeviceRunning
        {
            get
            {
                _devices.RemoveAll(device => device == null);
                return _devices.Count > 0;
            }
        }

        internal void AddDevice(BarrageDevice device)
        {
            _devices.Add(device);
            Add(device.gameObject);
        }

        public int AliveMinions
        {
            get
            {
                _minions.RemoveAll(minion => minion == null || !minion.IsAlive);
                return _minions.Count;
            }
        }

        public void Add(GameObject thing)
        {
            _things.RemoveAll(item => item == null);
            _things.Add(thing);
        }

        internal void BurstMudZones(BossBrain boss, int damage)
        {
            // 같은 위치에 진흙이 겹쳐도 한 번의 폭발에 한 번만 맞습니다.
            var targets = damage > 0 ? new HashSet<IDamageable>() : null;
            foreach (GameObject thing in _things)
                if (thing != null && thing.TryGetComponent(out BossGroundZone zone))
                    zone.BurstMud(targets);

            if (targets == null) return;
            var hit = new DamageInfo { Amount = damage, AttackName = "진흙 폭발", Element = boss.Data.Element, Source = boss.gameObject };
            foreach (IDamageable target in targets)
                target.TakeDamage(hit);
        }

        internal void AddProjectile(EnemyProjectile projectile) => _projectiles.Add(projectile);
        internal void RemoveProjectile(EnemyProjectile projectile) => _projectiles.Remove(projectile);
        public void AddMinion(EnemyHealth minion) => _minions.Add(minion);

        /// <summary>모두 없앤다. 드론은 쓰러짐 처리 없이 지우므로 음식이 떨어지지 않는다(Removed 알림으로 파괴 연출만 나온다).</summary>
        public void ClearAll()
        {
            foreach (GameObject thing in _things)
            {
                if (thing == null) continue;
                thing.SetActive(false);  // 파괴 대기 중인 포탑이나 장판도 이번 프레임부터 멈춥니다.
                Object.Destroy(thing);
            }
            _things.Clear();
            foreach (EnemyHealth minion in _minions)
            {
                if (minion == null) continue;
                minion.RemoveQuietly();
                minion.gameObject.SetActive(false);
            }
            _minions.Clear();
            while (_projectiles.Count > 0)
            {
                int last = _projectiles.Count - 1;
                EnemyProjectile projectile = _projectiles[last];
                _projectiles.RemoveAt(last);
                ProjectilePool.Release(projectile);
            }
            _devices.Clear();
        }
    }
}
