using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class PlayerDashAfterimage : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _interval = 0.06f;
        [SerializeField, Min(0.01f)] private float _lifetime = 0.12f;
        [SerializeField, Range(0f, 1f)] private float _opacity = 0.32f;

        private struct Afterimage
        {
            public SpriteRenderer Renderer;
            public float SpawnedAt;
            public float Lifetime;
            public bool SoftFade;
            public Color Color;
        }

        private readonly Afterimage[] _images = new Afterimage[8];
        private PlayerDash _dash;
        private PlayerPartyController _party;
        private SpriteRenderer _body;
        private GameObject _container;
        private float _nextEmissionTime;
        private int _nextImage;

        private void Awake()
        {
            _dash = GetComponent<PlayerDash>();
            _party = GetComponent<PlayerPartyController>();
            _body = _party != null ? _party.BodyRenderer : GetComponentInChildren<SpriteRenderer>();
            _container = new GameObject("Dash Afterimages");
            SceneManager.MoveGameObjectToScene(_container, gameObject.scene);
            for (int i = 0; i < _images.Length; i++)
            {
                var image = new GameObject("Afterimage");
                image.transform.SetParent(_container.transform, false);
                _images[i].Renderer = image.AddComponent<SpriteRenderer>();
                _images[i].Renderer.enabled = false;
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _images.Length; i++)
            {
                ref Afterimage image = ref _images[i];
                if (!image.Renderer.enabled) continue;

                float age = (Time.time - image.SpawnedAt) / Mathf.Max(0.01f, image.Lifetime);
                if (age >= 1f)
                {
                    image.Renderer.enabled = false;
                    continue;
                }
                Color color = image.Color;
                color.a *= image.SoftFade ? 1f - age : (1f - age) * (1f - age);
                image.Renderer.color = color;
            }

            if (_dash == null || !_dash.isActiveAndEnabled || !_dash.IsDashing)
            {
                _nextEmissionTime = 0f;
                return;
            }
            if (_body == null || !_body.enabled || _body.sprite == null || Time.time < _nextEmissionTime) return;

            PlayerAnimalSlot slot = _party != null ? _party.CurrentSlot : null;
            bool platypus = slot != null && slot.Data != null && slot.Data.AnimalId == "Platypus" && _dash.Data != null;
            float interval = platypus ? _dash.Data.PlatypusAfterimageInterval : _interval;
            float lifetime = platypus ? _dash.Data.PlatypusAfterimageLifetime : _lifetime;
            float opacity = platypus ? _dash.Data.PlatypusAfterimageOpacity : _opacity;

            ref Afterimage snapshot = ref _images[_nextImage];
            SpriteRenderer renderer = snapshot.Renderer;
            renderer.sprite = _body.sprite;
            renderer.sharedMaterial = _body.sharedMaterial;
            renderer.gameObject.layer = _body.gameObject.layer;
            renderer.flipX = _body.flipX;
            renderer.flipY = _body.flipY;
            renderer.sortingLayerID = _body.sortingLayerID;
            renderer.sortingOrder = _body.sortingOrder - 1;
            renderer.transform.SetPositionAndRotation(_body.transform.position, _body.transform.rotation);
            renderer.transform.localScale = _body.transform.lossyScale;
            snapshot.Color = _body.color;
            snapshot.Color.a = _body.color.a * opacity;
            renderer.color = snapshot.Color;
            snapshot.SpawnedAt = Time.time;
            // 교대 뒤에도 이미 남긴 잔상은 생성 당시의 수명과 색으로 마저 사라진다.
            snapshot.Lifetime = lifetime;
            snapshot.SoftFade = platypus;
            renderer.enabled = true;
            _nextImage = (_nextImage + 1) % _images.Length;
            _nextEmissionTime = Time.time + Mathf.Max(0.01f, interval);
        }

        private void OnDisable()
        {
            _nextEmissionTime = 0f;
            foreach (Afterimage image in _images)
                if (image.Renderer != null) image.Renderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (_container == null) return;
            if (Application.isPlaying) Destroy(_container);
            else DestroyImmediate(_container);
        }
    }
}
