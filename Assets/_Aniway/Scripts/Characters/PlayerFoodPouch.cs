using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovement), typeof(PlayerPartyController))]
    public sealed class PlayerFoodPouch : MonoBehaviour
    {
        [SerializeField] private PlayerFoodData _data;
        [SerializeField] private PlayerFoodPickup _pickupPrefab;

        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private PlayerPartyController _party;
        private PlayerBuffs _buffs;
        private PlayerShield _shield;
        private ObjectPool<PlayerFoodPickup> _pool;
        private readonly List<PlayerFoodPickup> _drops = new List<PlayerFoodPickup>();

        public int Count { get; private set; }
        public int Capacity => _data != null ? _data.Capacity : 0;
        internal event System.Action PurifiedFoodCollected;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
            _buffs = GetComponent<PlayerBuffs>();
            _shield = GetComponent<PlayerShield>();
            if (_data == null || _pickupPrefab == null) return;
            _pool = new ObjectPool<PlayerFoodPickup>(() => Instantiate(_pickupPrefab),
                pickup => pickup.gameObject.SetActive(true),
                pickup => pickup.gameObject.SetActive(false),
                pickup => { if (pickup != null) Destroy(pickup.gameObject); });
        }

        private void OnEnable() => EnemyHealth.Resolved += DropFood;
        private void OnDisable() => EnemyHealth.Resolved -= DropFood;

        private void DropFood(EnemyHealth enemy, bool purified)
        {
            if (_pool == null || _party.IsGameOver) return;
            PlayerFoodPickup pickup = _pool.Get();
            SceneManager.MoveGameObjectToScene(pickup.gameObject, enemy.gameObject.scene);
            pickup.Place(enemy.Position, purified, _data);
            _drops.Add(pickup);
        }

        private void Update()
        {
            if (_pool == null || !_party.IsReady || _party.IsGameOver || !_input.isActiveAndEnabled) return;
            if (_input.EatFoodPressedThisFrame) TryEat();
            CollectNearby();
        }

        private void CollectNearby()
        {
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                PlayerFoodPickup pickup = _drops[i];
                // 씬이 내려가면 그 씬에 떨어진 음식도 같이 없어집니다.
                if (pickup == null)
                {
                    _drops.RemoveAt(i);
                    continue;
                }

                if (Count >= Capacity || pickup.gameObject.scene != gameObject.scene ||
                    !pickup.MoveAndCheckArrival(_movement.Position, _data)) continue;

                Count++;
                bool purified = pickup.IsPurifiedFood;
                _drops.RemoveAt(i);
                SceneManager.MoveGameObjectToScene(pickup.gameObject, gameObject.scene);
                _pool.Release(pickup);
                if (purified) PurifiedFoodCollected?.Invoke();
            }
        }

        private void TryEat()
        {
            if (Count == 0) return;
            int survivors = _party.SurvivingCount;
            if (survivors == 0) return;

            float bonus = _buffs != null ? _buffs.Total(BuffStat.HeartyMeal) : 0f;
            float share = _data.TotalSatietyRecovery * (1f + bonus) / survivors;
            int shieldAmount = 0;
            var overflowBuff = _buffs != null ? _buffs.Find(BuffStat.OverflowShield) : null;
            if (overflowBuff != null && _shield != null && _shield.isActiveAndEnabled)
            {
                float overflow = 0f;
                for (int i = 0; i < RunSetup.PartySize; i++)
                {
                    var animal = _party.GetState(i);
                    if (animal != null && animal.IsPlayable)
                        overflow += Mathf.Max(0f, share - (animal.MaximumSatiety - animal.Satiety));
                }
                shieldAmount = Mathf.Min(overflowBuff.BonusDamage, Mathf.FloorToInt(overflow * overflowBuff.Amount));
            }

            bool fed = _party.TryFeedSurvivingAnimals(share);
            if (!fed && shieldAmount <= 0) return;
            if (shieldAmount > 0)
            {
                _shield.RemoveSource(this);
                _shield.Grant(shieldAmount, overflowBuff.Cooldown, this);
            }
            Count--;
        }

        private void OnDestroy()
        {
            foreach (PlayerFoodPickup pickup in _drops)
                if (pickup != null) Destroy(pickup.gameObject);
            _pool?.Dispose();
        }
    }
}
