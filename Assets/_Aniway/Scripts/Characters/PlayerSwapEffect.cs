using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class PlayerSwapEffect : MonoBehaviour
    {
        internal const float Duration = 0.56f;
        internal const float RecallDuration = 0.24f;
        internal const float SummonStartsAt = 0.32f;
        internal static readonly Color RingColor = new Color32(105, 233, 196, 255);
        private static readonly int Melt = Shader.PropertyToID("_Melt");
        private static readonly int Foot = Shader.PropertyToID("_Foot");
        private static readonly int Height = Shader.PropertyToID("_Height");
        private SpriteRenderer _body;
        private SpriteRenderer _outgoing;
        private Material _material;
        private Material _originalMaterial;
        private MaterialPropertyBlock _originalProperties;
        private MaterialPropertyBlock _properties;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private PlayerSwapGroundRing _groundRing;
        private Animator _animator;
        private float _animatorSpeed;
        private float _startedAt;
        private bool _playing;
        private bool _captured;
        private bool _bodyWasEnabled;
        private Vector3 _center;

        internal float IncomingVisibility { get; private set; } = 1f;

        public void Capture(SpriteRenderer body)
        {
            Restore();
            _captured = false;
            if (!isActiveAndEnabled || body == null || body.sprite == null || !body.enabled) return;
            if (_material == null)
            {
                _material = Resources.Load<Material>("PlayerSwapMelt");
                if (_material == null) return;
                _properties = new MaterialPropertyBlock();
                _input = GetComponent<PlayerInputReader>();
                _movement = GetComponent<PlayerMovement>();
                var ghost = new GameObject("Swap outgoing animal");
                ghost.transform.SetParent(body.transform.parent, false);
                _outgoing = ghost.AddComponent<SpriteRenderer>();
                _outgoing.sharedMaterial = _material;
            }
            _outgoing.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            _outgoing.transform.localScale = body.transform.localScale;
            _outgoing.sprite = body.sprite;
            _outgoing.color = body.color;
            _outgoing.flipX = body.flipX;
            _outgoing.flipY = body.flipY;
            _outgoing.sortingLayerID = body.sortingLayerID;
            _outgoing.sortingOrder = body.sortingOrder;
            _outgoing.enabled = false;
            _center = new Vector3(body.transform.position.x, body.bounds.min.y + 1f / 48f, body.transform.position.z);
            SetMelt(_outgoing, 0f);
            _captured = true;
        }

        public void Play(SpriteRenderer body, PlayerSwapGroundRing groundRing = null, bool grantProtection = false)
        {
            if (!isActiveAndEnabled || !_captured || _outgoing == null || body == null) return;
            _captured = false;
            _body = body;
            _groundRing = groundRing != null ? groundRing : GetComponent<PlayerSwapGroundRing>();
            if (_groundRing == null) _groundRing = gameObject.AddComponent<PlayerSwapGroundRing>();
            _bodyWasEnabled = body.enabled;
            _originalMaterial = body.sharedMaterial;
            _originalProperties = new MaterialPropertyBlock();
            body.GetPropertyBlock(_originalProperties);
            body.sharedMaterial = _material;
            _animator = body.GetComponent<Animator>();
            if (_animator != null)
            {
                _animatorSpeed = _animator.speed;
                _animator.speed = 0f;
            }
            _startedAt = Time.time;
            _playing = true;
            _outgoing.enabled = true;
            _groundRing.Play(body);
            body.enabled = false;
            if (_movement != null) _movement.CancelCurrentMotion();
            if (_input != null) _input.SetGameplayBlocked(this, true);
            if (grantProtection) GetComponent<PlayerInvulnerability>()?.GrantProtection(Duration);
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!_playing) return;
            float elapsed = Time.time - _startedAt;
            var party = GetComponent<PlayerPartyController>();
            if (elapsed >= Duration || _body == null || (party != null && party.IsGameOver))
            {
                Restore();
                return;
            }
            _outgoing.enabled = elapsed < RecallDuration;
            SetMelt(_outgoing, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / RecallDuration)));
            _body.enabled = elapsed >= SummonStartsAt && _bodyWasEnabled;
            float incoming = Mathf.Clamp01((elapsed - SummonStartsAt + 0.04f) / (Duration - SummonStartsAt));
            IncomingVisibility = _body.enabled ? incoming : 0f;
            SetMelt(_body, 1f - incoming);
            _groundRing.Sample(elapsed);
        }

        private void SetMelt(SpriteRenderer renderer, float amount)
        {
            _properties.Clear();
            renderer.GetPropertyBlock(_properties);
            _properties.SetFloat(Melt, amount);
            _properties.SetVector(Foot, _center);
            _properties.SetFloat(Height, Mathf.Max(0.05f, renderer.bounds.size.y));
            renderer.SetPropertyBlock(_properties);
        }

        private void Restore()
        {
            if (_playing)
            {
                if (_body != null)
                {
                    _body.sharedMaterial = _originalMaterial;
                    _body.SetPropertyBlock(_originalProperties);
                    _body.enabled = _bodyWasEnabled;
                }
                if (_animator != null) _animator.speed = _animatorSpeed;
            }
            _playing = false;
            IncomingVisibility = 1f;
            if (_groundRing != null) _groundRing.Stop();
            if (_input != null) _input.SetGameplayBlocked(this, false);
            if (_outgoing != null) _outgoing.enabled = false;
        }

        private void OnDisable() => Restore();

        private void OnDestroy()
        {
            Restore();
            if (_outgoing == null) return;
            if (Application.isPlaying) Destroy(_outgoing.gameObject);
            else DestroyImmediate(_outgoing.gameObject);
        }
    }
}
