using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerTraits), typeof(PlayerHealth), typeof(PlayerInputReader))]
    public sealed class TurtleShellTrait : MonoBehaviour
    {
        private PlayerTraits _traits;
        private PlayerHealth _health;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private PlayerPartyController _party;
        private float _idleTime;

        public bool IsProtected => IsAvailable && _idleTime >= _traits.Data.ShellIdleTime &&
            _movement.PendingControlledDistance <= 0f;

        public float Remaining => Mathf.Max(0f, _traits.Data.ShellIdleTime - _idleTime);
        private bool IsAvailable => isActiveAndEnabled && _input.isActiveAndEnabled &&
            _traits.HasTrait(PlayerTraitKind.TurtleShell);

        private void Awake()
        {
            _traits = GetComponent<PlayerTraits>();
            _health = GetComponent<PlayerHealth>();
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
            _party = GetComponent<PlayerPartyController>();
        }

        private void OnEnable()
        {
            _health.HitAccepted += ResetIdle;
            _movement.ControlledDistanceTraveled += OnMoved;
            _party.Swapped += OnSwapped;
        }

        private void OnDisable()
        {
            _health.HitAccepted -= ResetIdle;
            _movement.ControlledDistanceTraveled -= OnMoved;
            _party.Swapped -= OnSwapped;
            ResetIdle();
        }

        private void Update()
        {
            if (!IsAvailable || _movement.PendingControlledDistance > 0f)
            {
                ResetIdle();
                return;
            }

            // 준비할 때는 버튼도 놓아야 하지만, 무적을 얻은 뒤에는 직접 이동하거나 기본 공격을 하면 풀립니다.
            if (IsProtected) return;
            if (_input.HasButtonInput || _movement.IsPerformingAction) ResetIdle();
            else _idleTime += Time.deltaTime;
        }

        private void OnMoved(float distance) => ResetIdle();
        private void OnSwapped(int previous, int current, bool automatic) => ResetIdle();
        internal void ResetIdle() => _idleTime = 0f;
    }
}
