using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerFoodPickup : MonoBehaviour
    {
        [SerializeField] private Sprite _foodArt, _purificationArt;
        private SpriteRenderer _sprite;
        private SpriteRenderer _marker;
        private float _placedAt;
        private Sprite _fallbackArt;
        private float _availableAt;
        internal bool IsPurifiedFood { get; private set; }

        private void Awake()
        {
            var source = GetComponent<SpriteRenderer>();
            _fallbackArt = source.sprite;
            source.enabled = false;
            _sprite = CreateVisual("Food sprite", source, source.sortingOrder);
            _sprite.sprite = _fallbackArt;
            _marker = CreateVisual("Food ground marker", source, source.sortingOrder - 1);
            _marker.sprite = Resources.Load<Sprite>("FoodPickupMarker");
            _marker.transform.localScale = Vector3.one * 1.30f;
        }

        private SpriteRenderer CreateVisual(string label, SpriteRenderer source, int sortingOrder)
        {
            var visual = new GameObject(label).AddComponent<SpriteRenderer>();
            visual.gameObject.layer = gameObject.layer;
            visual.transform.SetParent(transform, false);
            visual.sharedMaterial = source.sharedMaterial;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = sortingOrder;
            return visual;
        }

        private void LateUpdate()
        {
            float elapsed = Time.time - _placedAt;
            float bob = .5f + .5f * Mathf.Sin(elapsed * 5.2f);
            _sprite.transform.localPosition = Vector3.up * (.17f + .11f * bob);
            _marker.color = new Color(1f, 1f, 1f, .68f + .30f * bob);
        }

        public void Place(Vector2 position, bool purified, PlayerFoodData data)
        {
            IsPurifiedFood = purified;
            transform.position = position;
            Sprite art = purified && _purificationArt != null ? _purificationArt : _foodArt;
            if (art != null)
            {
                _sprite.sprite = art;
                _sprite.transform.localRotation = Quaternion.identity;
                _sprite.color = Color.white;
            }
            else
            {
                _sprite.sprite = _fallbackArt;
                _sprite.transform.localRotation = Quaternion.Euler(0f, 0f, purified ? 45f : 0f);
                _sprite.color = purified ? data.BerryColor : data.MeatColor;
            }
            _placedAt = Time.time;
            _availableAt = _placedAt + data.PickupDelay;
            LateUpdate();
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
