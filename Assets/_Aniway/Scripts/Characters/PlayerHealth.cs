using System;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerInputReader), typeof(Rigidbody2D))]
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerHealthData _healthData;
        [SerializeField, Tooltip("현재 HP는 실행 중 상태이며 데이터 에셋에 저장하지 않습니다.")]
        private int _currentHp;

        private PlayerMovement _movement;
        private PlayerInputReader _input;
        private Rigidbody2D _body;

        public int Hp => _currentHp;
        public int MaxHp => _healthData != null ? Mathf.Max(1, _healthData.MaxHp) : 1;
        public bool IsAlive => _currentHp > 0;
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public event Action Changed;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputReader>();
            _body = GetComponent<Rigidbody2D>();
            if (_healthData == null)
            {
                Debug.LogError("PlayerHealth: HP 기본 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _currentHp = MaxHp;
        }

        public bool TakeDamage(DamageInfo info)
        {
            // 대시와 여우 도약이 제공하는 같은 무적 상태를 확인합니다.
            if (!isActiveAndEnabled || !IsAlive || info.Amount <= 0 || _movement.IsInvulnerable) return false;
            _currentHp = Mathf.Max(0, _currentHp - info.Amount);
            if (!IsAlive) StopPlayer();
            Changed?.Invoke();
            return true;
        }

        private void StopPlayer()
        {
            // 일단 조작과 진행 중 행동만 멈춥니다. 게임 오버·자동 교대는 이후 연결합니다.
            _input.enabled = false;
            _movement.enabled = false;
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _body.constraints = RigidbodyConstraints2D.FreezeAll;
        }
    }
}
