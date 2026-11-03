using UnityEngine;
using UnityEngine.Pool;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class CobraProjectilePool : MonoBehaviour
    {
        [SerializeField] private CobraVenomProjectile _prefab;
        [SerializeField] private LayerMask _targetLayers;
        [SerializeField] private LayerMask _wallLayers;
        private ObjectPool<CobraVenomProjectile> _pool;
        private Transform _root;
        public bool IsReady => _prefab != null && _targetLayers.value != 0 && _wallLayers.value != 0;
        public int ActiveCount => _pool != null ? _pool.CountActive : 0;

        public bool Fire(CobraProjectileShot shot, Vector2 position, Vector2 direction)
        {
            if (!IsReady || direction.sqrMagnitude < 0.000001f) return false;
            if (_pool == null)
            {
                _root = new GameObject("플레이어 독니 투사체 풀").transform;
                _pool = new ObjectPool<CobraVenomProjectile>(
                    () => Instantiate(_prefab, _root), p => p.gameObject.SetActive(true),
                    p => p.gameObject.SetActive(false), p => { if (p != null) Destroy(p.gameObject); },
                    true, 4, 32);
            }
            _pool.Get().Launch(this, shot, position, direction, _targetLayers, _wallLayers);
            return true;
        }

        public void Release(CobraVenomProjectile projectile)
        {
            if (_pool != null && projectile != null && projectile.gameObject.activeSelf) _pool.Release(projectile);
        }

        private void OnDestroy()
        {
            if (_pool != null) _pool.Dispose();
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
