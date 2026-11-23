using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerFoodPickup : MonoBehaviour
    {
        [SerializeField] private Sprite _foodArt, _purificationArt;
        private SpriteRenderer _sprite;
        private Sprite _fallbackArt;
        private float _availableAt;
        internal bool IsPurifiedFood { get; private set; }

        private void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _fallbackArt = _sprite.sprite;
        }

        public void Place(Vector2 position, bool purified, PlayerFoodData data)
        {
            IsPurifiedFood = purified;
            transform.position = position;
            Sprite art = purified && _purificationArt != null ? _purificationArt : _foodArt;
            if (art != null)
            {
                _sprite.sprite = art;
                transform.rotation = Quaternion.identity;
                _sprite.color = Color.white;
            }
            else
            {
                _sprite.sprite = _fallbackArt;
                transform.rotation = Quaternion.Euler(0f, 0f, purified ? 45f : 0f);
                _sprite.color = purified ? data.BerryColor : data.MeatColor;
            }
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
