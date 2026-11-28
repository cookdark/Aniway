using UnityEngine;
using UnityEngine.Pool;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class FoxFirePool : MonoBehaviour
    {
        [SerializeField] private FoxFireProjectile _prefab;
        private ObjectPool<FoxFireProjectile> _pool;
        private Transform _root;
        public bool IsReady => _prefab != null;
        public int ActiveCount => _pool != null ? _pool.CountActive : 0;
        public bool Fire(IDamageable target, Vector2 origin, PlayerTraitData data, float damageMultiplier, float launchDelay)
        {
            if (!IsReady) return false;
            if (_pool == null)
            {
                _root = new GameObject("플레이어 여우불 풀").transform;
                _pool = new ObjectPool<FoxFireProjectile>(() => Instantiate(_prefab, _root),
                    p => p.gameObject.SetActive(true), p => p.gameObject.SetActive(false),
                    p => { if (p != null) Destroy(p.gameObject); }, true, 2, 16);
            }
            _pool.Get().Launch(this, target, origin, gameObject, data, damageMultiplier, launchDelay);
            return true;
        }
        public void Release(FoxFireProjectile projectile)
        { if (_pool != null && projectile != null && projectile.gameObject.activeSelf) _pool.Release(projectile); }
        private void OnDestroy()
        { if (_pool != null) _pool.Dispose(); if (_root != null) Destroy(_root.gameObject); }
    }
}
