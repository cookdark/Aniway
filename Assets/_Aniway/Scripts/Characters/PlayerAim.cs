using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerAim : MonoBehaviour
    {
        [SerializeField] private Camera _aimCamera;
        [SerializeField] private Transform _aimPivot;
        [SerializeField, Tooltip("조준 표시가 현재 동물의 몸 중앙을 기준으로 회전하게 합니다.")]
        private bool _centerMarkerOnBody;

        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private Vector2? _galleryTarget;

        internal void SetGalleryTarget(Vector2 target)
        {
            _galleryTarget = target;
            AimAt(target);
        }

        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public Vector2 AttackDirection
        {
            get
            {
                if (!HasAimTarget || _movement == null) return AimDirection;
                Vector2 offset = AimWorldPosition - _movement.AttackOrigin;
                return offset.sqrMagnitude > 0.000001f ? offset.normalized : AimDirection;
            }
        }

        public Vector2 AimWorldPosition { get; private set; }
        public bool HasAimTarget { get; private set; }

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
            if (_aimCamera == null)
            {
                _aimCamera = Camera.main;
            }

            if (_aimCamera == null || _aimPivot == null)
            {
                Debug.LogError("PlayerAim: 조준 카메라와 AimPivot을 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            HasAimTarget = false;
        }

        private void LateUpdate()
        {
            if (_centerMarkerOnBody && _movement != null)
            {
                // 렌더링된 몸 중앙을 따라가므로 이동과 교대 중에도 표시가 몸에 붙습니다.
                Vector2 center = _movement.VisualAttackOrigin;
                _aimPivot.position = new Vector3(center.x, center.y, _aimPivot.position.z);
            }

            if (_galleryTarget.HasValue)
            {
                AimAt(_galleryTarget.Value);
                return;
            }

            HasAimTarget = false;
            if (!_input.isActiveAndEnabled || !_input.HasAimInput)
            {
                return;
            }

            // 화면 좌표에서 광선을 쏘고, 플레이어가 서 있는 XY 평면과 만나는 점을 찾습니다.
            Ray ray = _aimCamera.ScreenPointToRay(_input.AimScreenPosition);
            Plane playerPlane = new Plane(Vector3.forward, transform.position);
            if (!playerPlane.Raycast(ray, out float distance))
            {
                return;
            }

            AimAt(ray.GetPoint(distance));
        }

        private void AimAt(Vector2 target)
        {
            AimWorldPosition = target;
            HasAimTarget = true;
            Vector2 direction = AimWorldPosition - (Vector2)transform.position;
            if (direction.sqrMagnitude >= 0.000001f) AimDirection = direction.normalized;
            Vector2 attackDirection = AttackDirection;
            float angle = Mathf.Atan2(attackDirection.y, attackDirection.x) * Mathf.Rad2Deg;

            // 물리 몸체는 돌리지 않고, 표시용 자식만 회전시킵니다.
            _aimPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
