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
        [SerializeField, Tooltip("파티가 없는 단독 시험용 HP입니다. 파티 HP는 슬롯 표시에서 확인합니다.")]
        private int _currentHp;

        private PlayerMovement _movement;
        private PlayerInputReader _input;
        private Rigidbody2D _body;
        private PlayerPartyController _party;
        private PlayerInvulnerability _protection;
        private PlayerShield _shield;
        private PlayerActionProtection _actionProtection;
        private PlayerBlessings _blessings;
        private PlayerAnimalState Animal => _party != null && _party.IsReady ? _party.CurrentState : null;

        public int Hp => Animal != null ? Animal.Hp : (_party != null && _party.IsReady ? 0 : _currentHp);
        public int MaxHp => Animal != null ? Animal.MaxHp : (_healthData != null ? Mathf.Max(1, _healthData.MaxHp) : 1);
        public bool IsInvulnerable => _protection != null ? _protection.IsInvulnerable : _movement.IsInvulnerable;
        public bool IsAlive => Animal != null ? Animal.IsPlayable : Hp > 0;
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public event Action Changed;
        public event Action HitAccepted;
        public event Action<int> HpDamaged;
        // 틱 피해(중독·가스·독 장판)로 잃은 HP입니다. 맞음이 아니므로 HitAccepted·HpDamaged 대신 이 알림만 보냅니다 → 정화가 끊기지 않습니다.
        public event Action<int> TickDamaged;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputReader>();
            _body = GetComponent<Rigidbody2D>();
            _party = GetComponent<PlayerPartyController>();
            _protection = GetComponent<PlayerInvulnerability>();
            _shield = GetComponent<PlayerShield>();
            _actionProtection = GetComponent<PlayerActionProtection>();
            _blessings = GetComponent<PlayerBlessings>();
            if (_healthData == null)
            {
                Debug.LogError("PlayerHealth: HP 기본 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _currentHp = MaxHp;
        }

        public bool TakeDamage(DamageInfo info) => Receive(info, false);

        // 시간마다 조금씩 들어오는 피해(중독·가스·독 장판)는 맞음이 아닙니다. 무적·보호막·축복·쓰러짐 처리는 TakeDamage와 같습니다.
        public bool TakeTickDamage(DamageInfo info) => Receive(info, true);

        private bool Receive(DamageInfo info, bool tick)
        {
            // 대시·도약·축복 보호 중 하나라도 남아 있으면 피해를 거절합니다.
            if (!isActiveAndEnabled || !IsAlive || info.Amount <= 0 || IsInvulnerable) return false;
            // 보호막이 전부 흡수해도 피격은 발생했으므로 움츠리기 준비를 다시 시작합니다.
            if (!tick) HitAccepted?.Invoke();
            PlayerAnimalState hitAnimal = Animal;
            float multiplier = _actionProtection != null ? _actionProtection.DamageTakenMultiplier : 1f;
            int amount = Mathf.Max(0, Mathf.CeilToInt(info.Amount * multiplier));
            if (_shield != null) amount = _shield.Absorb(amount, directHit: !tick);
            int before = hitAnimal != null ? hitAnimal.Hp : _currentHp;
            bool blessed = _blessings != null && _blessings.TryPreventDefeat(hitAnimal, amount);
            if (!blessed)
            {
                if (hitAnimal != null) hitAnimal.LoseHp(amount);
                else _currentHp = Mathf.Max(0, _currentHp - amount);
            }
            int lost = before - (hitAnimal != null ? hitAnimal.Hp : _currentHp);
            // 정화 담당은 Changed가 아닌 이 알림으로 실제 HP 감소만 확인할 수 있습니다. 틱은 따로 알립니다.
            if (lost > 0)
            {
                if (tick) TickDamaged?.Invoke(lost);
                else HpDamaged?.Invoke(lost);
            }
            if (!IsAlive)
            {
                if (_party != null && _party.IsReady) _party.HandleDefeat();
                else StopPlayer();
            }
            Changed?.Invoke();
            return true;
        }

        public void NotifyAnimalChanged() => Changed?.Invoke();

        public void Restore(int amount)
        {
            if (!IsAlive || amount <= 0) return;
            if (Animal != null) Animal.RestoreHp(amount);
            else _currentHp = Mathf.Min(MaxHp, _currentHp + amount);
            Changed?.Invoke();
        }

        private void StopPlayer()
        {
            // 파티가 없는 단독 시험 몸체의 정지 처리입니다.
            _input.enabled = false;
            _movement.enabled = false;
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _body.constraints = RigidbodyConstraints2D.FreezeAll;
        }
    }
}
