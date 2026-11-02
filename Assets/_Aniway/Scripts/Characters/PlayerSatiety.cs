using System;
using UnityEngine;

namespace AniWay
{
    // 파티가 있으면 현재 동물의 상태를 읽고, 단독 몸체에서는 기존 시험 자원을 사용합니다.
    [DisallowMultipleComponent]
    public sealed class PlayerSatiety : MonoBehaviour
    {
        [SerializeField] private PlayerSatietyData _satietyData;
        [SerializeField, Tooltip("파티가 없는 단독 시험용 포만감입니다. 파티 값은 슬롯 표시에서 확인합니다.")]
        private float _currentSatiety;
        private PlayerPartyController _party;
        private PlayerAnimalState Animal => _party != null && _party.IsReady ? _party.CurrentState : null;

        public float Maximum => Animal != null ? Animal.MaximumSatiety : (_satietyData != null ? Mathf.Max(0f, _satietyData.Maximum) : 0f);
        public float Current => Animal != null ? Animal.Satiety : (_party != null && _party.IsReady ? 0f : Mathf.Clamp(_currentSatiety, 0f, Maximum));
        public event Action Changed;

        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            if (_satietyData == null)
            {
                Debug.LogError("PlayerSatiety: 포만감 기본 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _currentSatiety = Mathf.Clamp(_satietyData.InitialSatiety, 0f, Maximum);
        }

        public bool CanSpend(float amount)
        {
            return isActiveAndEnabled && (Animal == null || Animal.IsPlayable) && Current > 0f && amount >= 0f && Current >= amount;
        }

        public bool TrySpend(float amount)
        {
            if (!CanSpend(amount)) return false;
            if (Animal != null)
            {
                if (!Animal.TrySpendSatiety(amount)) return false;
            }
            else _currentSatiety = Current - amount;
            Changed?.Invoke();
            return true;
        }

        public void NotifyAnimalChanged() => Changed?.Invoke();

        // 회복 수단을 구현한 것은 아닙니다. 이후 음식 연결과 시작 실패 시 반환에 사용합니다.
        public void Restore(float amount)
        {
            if (amount <= 0f) return;
            if (Animal != null) Animal.RestoreSatiety(amount);
            else _currentSatiety = Mathf.Min(Maximum, Current + amount);
            Changed?.Invoke();
        }
    }
}
