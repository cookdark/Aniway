using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class BossBurrowEffect : MonoBehaviour
    {
        public const float Duration = 0.24f;
        static readonly int Melt = Shader.PropertyToID("_Melt");
        static readonly int Foot = Shader.PropertyToID("_Foot");
        static readonly int Height = Shader.PropertyToID("_Height");
        SpriteRenderer _body, _pool, _ripple;
        Material _material, _originalMaterial;
        MaterialPropertyBlock _originalProperties, _properties;
        Animator _animator;
        float _originalSpeed, _startedAt, _seconds, _width, _height;
        Vector3 _foot;
        bool _captured, _sinking, _running;

        public bool Sink(SpriteRenderer body, BossFxData fx, float seconds)
        {
            Cancel();
            if (body == null) return false;
            _material = Resources.Load<Material>("PlayerSwapMelt");
            if (_material == null) return false;
            _body = body;
            _originalMaterial = body.sharedMaterial;
            _originalProperties = new MaterialPropertyBlock();
            body.GetPropertyBlock(_originalProperties);
            _properties = new MaterialPropertyBlock();
            _animator = body.GetComponent<Animator>();
            if (_animator != null) { _originalSpeed = _animator.speed; _animator.speed = 0f; }
            _captured = true;
            if (_pool == null && fx != null)
            {
                _pool = MakeSurface("Burrow mud pool", fx.DiscSprite, body.sortingOrder - 2);
                _ripple = MakeSurface("Burrow water ripple", fx.RingSprite, body.sortingOrder - 1);
            }
            Begin(true, seconds);
            return true;
        }

        public void Rise(float seconds)
        {
            if (_captured && _body != null) Begin(false, seconds);
        }

        public void ShowTravelRipple(float progress)
        {
            if (!_captured) return;
            _foot = new Vector3(transform.position.x, transform.position.y, _foot.z);
            float strength = Mathf.Sin(progress * Mathf.PI);
            PaintSurface(_pool, new Color(0.09f, 0.16f, 0.12f, 0.65f), 0.7f, strength);
            PaintSurface(_ripple, new Color(0.40f, 0.51f, 0.27f, 0.85f), 0.85f, strength);
        }

        void Begin(bool sinking, float seconds)
        {
            _sinking = sinking;
            _seconds = Mathf.Max(0.01f, seconds);
            _startedAt = Time.time;
            _foot = new Vector3(_body.bounds.center.x, transform.position.y, _body.transform.position.z);
            _height = Mathf.Max(0.1f, _body.bounds.max.y - _foot.y + 1f / 48f);
            _width = Mathf.Max(0.5f, _body.bounds.size.x * 1.1f);
            _body.sharedMaterial = _material;
            _body.enabled = true;
            _running = true;
            Sample(0f);
        }

        void LateUpdate()
        {
            if (_running) Sample((Time.time - _startedAt) / _seconds);
        }

        // Public sampling also lets the editor check exact transition frames without advancing combat.
        public void Sample(float phase)
        {
            if (!_captured || _body == null) return;
            float t = Mathf.Clamp01(phase);
            float progress = Mathf.SmoothStep(0f, 1f, t);
            _body.GetPropertyBlock(_properties);
            _properties.SetFloat(Melt, _sinking ? progress : 1f - progress);
            _properties.SetVector(Foot, _foot);
            _properties.SetFloat(Height, _height);
            _body.SetPropertyBlock(_properties);
            PaintSurface(_pool, new Color(0.09f, 0.16f, 0.12f, 0.9f), Mathf.Lerp(0.85f, 1f, progress),
                _sinking ? 1f : 1f - progress);
            PaintSurface(_ripple, new Color(0.40f, 0.51f, 0.27f, 0.7f), Mathf.Lerp(0.9f, 1.3f, t), Mathf.Sin(t * Mathf.PI));
            if (t < 1f) return;
            _running = false;
            if (_sinking)
            {
                _body.enabled = false;
                HideSurfaces();
            }
            else Cancel();
        }

        SpriteRenderer MakeSurface(string label, Sprite sprite, int order)
        {
            if (sprite == null) return null;
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = _material;
            renderer.sortingLayerID = _body.sortingLayerID;
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        void PaintSurface(SpriteRenderer surface, Color color, float scale, float alpha)
        {
            if (surface == null) return;
            float unit = Mathf.Max(0.01f, surface.sprite.bounds.size.x);
            surface.transform.position = _foot;
            surface.transform.localScale = new Vector3(_width * scale / unit, _width * scale * 0.28f / unit, 1f);
            color.a *= alpha;
            surface.color = color;
            surface.enabled = alpha > 0.001f;
        }

        void HideSurfaces()
        {
            if (_pool != null) _pool.enabled = false;
            if (_ripple != null) _ripple.enabled = false;
        }

        public void Cancel()
        {
            if (_captured)
            {
                if (_body != null)
                {
                    _body.sharedMaterial = _originalMaterial;
                    _body.SetPropertyBlock(_originalProperties);
                    _body.enabled = true;
                }
                if (_animator != null) _animator.speed = _originalSpeed;
            }
            _running = _captured = false;
            HideSurfaces();
        }

        void OnDisable() => Cancel();

        void OnDestroy()
        {
            Cancel();
            foreach (var surface in new[] { _pool, _ripple })
            {
                if (surface == null) continue;
                if (Application.isPlaying) Destroy(surface.gameObject);
                else DestroyImmediate(surface.gameObject);
            }
        }
    }
}
