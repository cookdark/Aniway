using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace AniWay
{
    /// <summary>투사체 오브젝트 풀. 프리팹마다 Unity 기본 ObjectPool을 하나씩 둔다.
    /// 원리: 쓰고 난 투사체를 Destroy하지 않고 꺼 두었다가(SetActive false) 다음에 다시 켠다 → 생성·파괴 비용과 끊김이 없다.</summary>
    public static class ProjectilePool
    {
        static Dictionary<EnemyProjectile, ObjectPool<EnemyProjectile>> _pools;
        static Dictionary<EnemyProjectile, EnemyProjectile> _prefabOf; // 인스턴스 → 어느 프리팹에서 나왔나
        static Transform _root;

        // 도메인 리로드를 꺼도 static 값이 남지 않게, 플레이를 시작할 때마다 비운다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _pools = new Dictionary<EnemyProjectile, ObjectPool<EnemyProjectile>>();
            _prefabOf = new Dictionary<EnemyProjectile, EnemyProjectile>();
            _root = null;
        }

        public static EnemyProjectile Get(EnemyProjectile prefab)
        {
            // 씬을 다시 열면 루트와 탄이 함께 파괴됩니다. 그 씬의 풀도 새로 만듭니다.
            if (_root == null)
            {
                _pools.Clear();
                _prefabOf.Clear();
                _root = new GameObject("적 투사체 풀").transform;
            }

            if (!_pools.TryGetValue(prefab, out var pool))
            {
                pool = new ObjectPool<EnemyProjectile>(
                    createFunc: () =>
                    {
                        var p = Object.Instantiate(prefab, _root);
                        _prefabOf[p] = prefab;
                        return p;
                    },
                    actionOnGet: p => p.gameObject.SetActive(true),
                    actionOnRelease: p => p.gameObject.SetActive(false),
                    // 플레이를 멈추거나 시작할 때 Unity가 풀을 비우는데, 그때 탄은 이미 씬과 함께 지워져 있다 → 남아 있을 때만 지운다
                    actionOnDestroy: p => { if (p != null) Object.Destroy(p.gameObject); },
                    collectionCheck: false, defaultCapacity: 16, maxSize: 256);
                _pools[prefab] = pool;
            }
            return pool.Get();
        }

        /// <summary>이 탄이 어느 프리팹에서 나왔나(풀 밖에서 만든 탄이면 null). 연출이 어느 공격의 탄인지 가릴 때 쓴다.</summary>
        public static EnemyProjectile PrefabOf(EnemyProjectile p) => p != null && _prefabOf.TryGetValue(p, out var prefab) ? prefab : null;

        public static void Release(EnemyProjectile p)
        {
            if (p == null || !p.gameObject.activeSelf) return; // 이미 돌려준 것
            if (_prefabOf.TryGetValue(p, out var prefab) && _pools.TryGetValue(prefab, out var pool)) pool.Release(p);
            else Object.Destroy(p.gameObject);
        }
    }
}
