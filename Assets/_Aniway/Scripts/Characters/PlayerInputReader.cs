using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _inputActions;

        private InputActionAsset _runtimeActions;
        private InputAction _moveAction;
        private InputAction _aimAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 AimScreenPosition { get; private set; }
        public bool HasAimInput { get; private set; }

        private void OnEnable()
        {
            if (_runtimeActions == null && !CreateRuntimeActions())
            {
                enabled = false;
                return;
            }

            _moveAction.actionMap.Enable();
        }

        private bool CreateRuntimeActions()
        {
            if (_inputActions == null ||
                _inputActions.FindAction("Player/Move") == null ||
                _inputActions.FindAction("Player/AimPosition") == null)
            {
                Debug.LogError("PlayerInputReader: Player/Move와 Player/AimPosition이 있는 입력 에셋을 연결해 주세요.", this);
                return false;
            }

            // 에셋 원본 대신 이 플레이어 전용 복사본을 켜고 끕니다.
            _runtimeActions = Instantiate(_inputActions);
            _moveAction = _runtimeActions.FindAction("Player/Move", true);
            _aimAction = _runtimeActions.FindAction("Player/AimPosition", true);
            return true;
        }

        private void Update()
        {
            MoveInput = Vector2.ClampMagnitude(_moveAction.ReadValue<Vector2>(), 1f);
            AimScreenPosition = _aimAction.ReadValue<Vector2>();
            HasAimInput = _aimAction.activeControl != null;
        }

        private void OnDisable()
        {
            if (_runtimeActions != null)
            {
                _runtimeActions.Disable();
            }

            // 입력 컴포넌트만 꺼도 이전 이동값이 남지 않게 합니다.
            MoveInput = Vector2.zero;
            AimScreenPosition = Vector2.zero;
            HasAimInput = false;
        }

        private void OnDestroy()
        {
            if (_runtimeActions != null)
            {
                Destroy(_runtimeActions);
            }
        }
    }
}
