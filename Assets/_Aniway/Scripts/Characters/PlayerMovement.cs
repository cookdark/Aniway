using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerMovementData _movementData;

        private Rigidbody2D _body;
        private PlayerInputReader _input;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _input = GetComponent<PlayerInputReader>();

            if (_movementData == null)
            {
                Debug.LogError("PlayerMovement: 이동 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void FixedUpdate()
        {
            Vector2 direction = _input.isActiveAndEnabled ? _input.MoveInput : Vector2.zero;

            // 속도는 초당 거리이므로 여기서 deltaTime을 다시 곱하지 않습니다.
            _body.linearVelocity = direction * Mathf.Max(0f, _movementData.MoveSpeed);
        }

        private void OnDisable()
        {
            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }
    }
}
