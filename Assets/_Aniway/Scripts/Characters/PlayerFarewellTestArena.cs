using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 이 씬에서 만든 잡몹과 시험 파티만 관리합니다.
    public sealed class PlayerFarewellTestArena : MonoBehaviour
    {
        [SerializeField] private GameObject _player;
        [SerializeField] private GameObject[] _partyPrefabs;
        [SerializeField] private EnemyBrain[] _combatPrefabs;
        [SerializeField] private EnemyBrain _fixedTarget;
        [SerializeField] private EnemyBrain _telegraphTarget;
        [SerializeField] private Vector2 _playerStart = new Vector2(-5f, 0f);
        [SerializeField] private Vector2[] _spawnPoints;
        [SerializeField] private int _groupIndex;

        private readonly List<EnemyHealth> _spawned = new List<EnemyHealth>();
        private readonly List<string> _recentDamage = new List<string>();
        private int _nextSpawn;
        private readonly string[] _statusNames = { "화상", "젖음", "속박", "넉백", "마비", "중독" };

        public PlayerFarewellController Farewell => _player != null ? _player.GetComponent<PlayerFarewellController>() : null;
        public int GroupIndex => _groupIndex;
        public IReadOnlyList<string> RecentDamage => _recentDamage;
        public int EnemyCount
        {
            get
            {
                int count = 0;
                foreach (EnemyHealth enemy in _spawned)
                    if (enemy != null && enemy.IsAlive) count++;
                return count;
            }
        }

        private void Start()
        {
            SpawnFixedTarget();
            SpawnTelegraphTarget();
        }

        public bool RestartParty(int groupIndex)
        {
            if (groupIndex < 0 || groupIndex >= _partyPrefabs.Length || _partyPrefabs[groupIndex] == null) return false;
            PlayerFarewellController farewell = Farewell;
            if (farewell != null) farewell.CancelSelection();
            ClearEnemies();
            if (_player != null)
            {
                _player.SetActive(false);
                Destroy(_player);
            }

            _player = Instantiate(_partyPrefabs[groupIndex], _playerStart, Quaternion.identity);
            AnimalFxFeedback.WatchActivePlayer(_player.GetComponent<PlayerPartyController>());
            _groupIndex = groupIndex;
            _nextSpawn = 0;
            SpawnFixedTarget();
            SpawnTelegraphTarget();
            return true;
        }

        public void SpawnFixedTarget() => Spawn(_fixedTarget);
        public void SpawnTelegraphTarget() => Spawn(_telegraphTarget);

        public void SpawnCombatEnemy(int index)
        {
            if (index >= 0 && index < _combatPrefabs.Length) Spawn(_combatPrefabs[index]);
        }

        private void Spawn(EnemyBrain prefab)
        {
            if (prefab == null || _spawnPoints.Length == 0) return;
            Vector2 point = _spawnPoints[_nextSpawn % _spawnPoints.Length];
            _nextSpawn++;
            EnemyBrain enemy = Instantiate(prefab, point, Quaternion.identity);
            enemy.name = enemy.Data.DisplayName;
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            health.DamageReported += OnDamage;
            _spawned.Add(health);
        }

        private void OnDamage(EnemyDamageReport report)
        {
            string attack = report.Type == EnemyDamageReport.Kind.Status
                ? _statusNames[(int)report.Cause] : report.AttackName;
            _recentDamage.Insert(0, $"{report.Enemy.name}: {attack} · 피해 {report.Amount}");
            if (_recentDamage.Count > 5) _recentDamage.RemoveAt(5);
        }

        public void ClearEnemies()
        {
            foreach (EnemyHealth enemy in _spawned)
            {
                if (enemy == null) continue;
                enemy.DamageReported -= OnDamage;
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            _spawned.Clear();
            _recentDamage.Clear();
            foreach (EnemyProjectile projectile in FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None))
                ProjectilePool.Release(projectile);
            foreach (LobProjectile projectile in FindObjectsByType<LobProjectile>(FindObjectsSortMode.None))
                Destroy(projectile.gameObject);
        }

        private void OnDestroy()
        {
            foreach (EnemyHealth enemy in _spawned)
                if (enemy != null) enemy.DamageReported -= OnDamage;
        }
    }
}
