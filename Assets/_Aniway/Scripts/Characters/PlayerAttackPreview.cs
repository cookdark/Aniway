using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMeleeAttack), typeof(PlayerMovement))]
    public sealed class PlayerAttackPreview : MonoBehaviour
    {
        [SerializeField] private LineRenderer _outline;

        private const int ArcSegments = 24;
        private PlayerMeleeAttack _attack;
        private PlayerMovement _movement;
        private float _hideTime;

        private void Awake()
        {
            _attack = GetComponent<PlayerMeleeAttack>();
            _movement = GetComponent<PlayerMovement>();
            if (_outline == null)
            {
                Debug.LogError("PlayerAttackPreview: 범위를 표시할 LineRenderer를 연결해 주세요.", this);
                enabled = false;
                return;
            }

            // 플레이어 자식의 좌표를 사용하여, 표시 중에도 몸체의 이동을 따라갑니다.
            _outline.useWorldSpace = false;
        }

        private void OnEnable()
        {
            // 끌 때 구독을 해제하므로 다시 켜도 중복 표시되지 않습니다.
            _attack.AttackPerformed += Show;
            _movement.MotionStarted += HideForMotion;
            _outline.enabled = false;
        }

        private void HideForMotion(MonoBehaviour owner)
        {
            _outline.enabled = false;
        }

        public void Hide()
        {
            if (_outline != null) _outline.enabled = false;
        }

        private void Show()
        {
            if (_attack.Data == null)
            {
                return;
            }

            Vector3 origin = _outline.transform.InverseTransformPoint(_attack.transform.position);
            Vector2 direction = _attack.LastAttackDirection;
            float facing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float angle = Mathf.Clamp(_attack.Data.ArcAngle, 1f, 360f);
            float radius = Mathf.Max(0.01f, _attack.Data.Range);

            _outline.positionCount = ArcSegments + 3;
            _outline.SetPosition(0, origin);
            for (int i = 0; i <= ArcSegments; i++)
            {
                float radians = (facing - angle * 0.5f + angle * i / ArcSegments) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * radius;
                _outline.SetPosition(i + 1, origin + _outline.transform.InverseTransformVector(offset));
            }

            _outline.SetPosition(ArcSegments + 2, origin);
            _outline.enabled = true;
            _hideTime = Time.time + Mathf.Max(0.01f, _attack.Data.PreviewDuration);
        }

        private void Update()
        {
            if (_outline.enabled && Time.time >= _hideTime)
            {
                _outline.enabled = false;
            }
        }

        private void OnDisable()
        {
            if (_attack != null)
            {
                _attack.AttackPerformed -= Show;
            }
            if (_movement != null) _movement.MotionStarted -= HideForMotion;
            if (_outline != null)
            {
                _outline.enabled = false;
            }
        }
    }
}
