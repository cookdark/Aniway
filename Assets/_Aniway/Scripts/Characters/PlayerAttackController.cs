using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerAim), typeof(PlayerMovement))]
    public sealed class PlayerAttackController : MonoBehaviour
    {
        [SerializeField] private PlayerAttackBehaviour _attackBehaviour;

        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerMovement _movement;
        private float _nextAttackTime;

        public PlayerAttackBehaviour AttackBehaviour => _attackBehaviour;
        public float CooldownRemaining => Mathf.Max(0f, _nextAttackTime - Time.time);

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _movement = GetComponent<PlayerMovement>();
            if (_attackBehaviour == null)
            {
                Debug.LogError("PlayerAttackController: 사용할 공격 컴포넌트를 연결해 주세요.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            // 모든 동물이 같은 유지 입력을 사용하고, 실제 공격 모양만 다르게 실행합니다.
            if (_movement.IsPerformingAction || !_input.isActiveAndEnabled || !_aim.isActiveAndEnabled ||
                !_input.AttackHeld || Time.time < _nextAttackTime ||
                _attackBehaviour == null || !_attackBehaviour.isActiveAndEnabled)
            {
                return;
            }

            float interval = Mathf.Max(0.01f, _attackBehaviour.AttackInterval);
            if (_attackBehaviour.TryAttack(_aim.AimDirection))
            {
                _nextAttackTime = Time.time + interval;
            }
        }
    }
}
