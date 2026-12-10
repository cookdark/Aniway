using System;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInvulnerability))]
    public sealed class PlayerBlessings : MonoBehaviour
    {
        [SerializeField] private PlayerFarewellData _data;
        private PlayerInvulnerability _protection;

        public int Count { get; private set; }
        public int Maximum => _data != null ? _data.MaxBlessings : 0;
        internal int RecoveryHp => _data != null ? _data.BlessingHp : 0;
        internal float ProtectionDuration => _data != null ? _data.BlessingInvulnerability : 0f;

        public event Action Changed;
        public event Action Triggered;

        private void Awake() => _protection = GetComponent<PlayerInvulnerability>();

        internal void GrantHomecoming()
        {
            Count = Mathf.Min(Maximum, Count + 1);
            Changed?.Invoke();
        }

        // HP가 0이 되기 전에 검사해 전투 불능과 자동 교대가 먼저 발생하지 않게 합니다.
        internal bool TryPreventDefeat(PlayerAnimalState animal, int damage)
        {
            if (!isActiveAndEnabled || _data == null || Count <= 0 || animal == null ||
                !animal.IsPlayable || damage < animal.Hp) return false;

            Count--;
            animal.SurviveWithHp(RecoveryHp);
            _protection.GrantProtection(ProtectionDuration);
            Changed?.Invoke();
            Triggered?.Invoke();
            return true;
        }
    }
}
