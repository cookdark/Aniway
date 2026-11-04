using UnityEngine;
using UnityEngine.Pool;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerBasicProjectilePool : MonoBehaviour
    {
        [SerializeField] private PlayerBasicProjectile _prefab;
        [SerializeField] private LayerMask _targetLayers;
        [SerializeField] private LayerMask _wallLayers;
        private ObjectPool<PlayerBasicProjectile> _pool;
        private Transform _root;
        public bool IsReady => isActiveAndEnabled && _prefab != null && _targetLayers.value != 0 && _wallLayers.value != 0;
        public int ActiveCount => _pool != null ? _pool.CountActive : 0;

        public bool Fire(PlayerBasicProjectileShot shot, Vector2 position, Vector2 direction)
        {
            if (!IsReady || direction.sqrMagnitude < 0.000001f || shot.Speed <= 0f || shot.Range <= 0f || shot.Radius <= 0f) return false;
            if (_pool == null)
            {
                // 몸체와 분리해 발사 후 교대해도 탄이 원래 방향으로 날아갑니다.
                _root = new GameObject("플레이어 기본 투사체 풀").transform;
                _pool = new ObjectPool<PlayerBasicProjectile>(
                    () => Instantiate(_prefab, _root), p => p.gameObject.SetActive(true),
                    p => p.gameObject.SetActive(false), p => { if (p != null) Destroy(p.gameObject); }, true, 8, 64);
            }
            _pool.Get().Launch(this, shot, position, direction, _targetLayers, _wallLayers);
            return true;
        }

        public void Release(PlayerBasicProjectile projectile)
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
