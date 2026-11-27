using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerFoodPickup : MonoBehaviour
    {
        [SerializeField] private Sprite _foodArt;
        private SpriteRenderer _sprite;
        private float _availableAt;
        internal bool IsPurifiedFood { get; private set; }

        private void Awake() => _sprite = GetComponent<SpriteRenderer>();

        public void Place(Vector2 position, bool purified, PlayerFoodData data)
        {
            IsPurifiedFood = purified;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            if (_foodArt != null) _sprite.sprite = _foodArt;
            _sprite.color = _foodArt != null ? Color.white : data.MeatColor;
            _availableAt = Time.time + data.PickupDelay;
        }

        public bool MoveAndCheckArrival(Vector2 playerPosition, PlayerFoodData data)
        {
            if (Time.time < _availableAt) return false;

            Vector2 position = transform.position;
            float distanceSquared = (playerPosition - position).sqrMagnitude;
            float pickupRadiusSquared = data.PickupRadius * data.PickupRadius;
            if (distanceSquared <= pickupRadiusSquared) return true;
            if (distanceSquared > data.MagnetRadius * data.MagnetRadius) return false;

            // 범위 안에서는 지금 플레이어 위치로 이동합니다.
            position = Vector2.MoveTowards(position, playerPosition, data.MagnetSpeed * Time.deltaTime);
            transform.position = position;
            return (playerPosition - position).sqrMagnitude <= pickupRadiusSquared;
        }
    }
}
