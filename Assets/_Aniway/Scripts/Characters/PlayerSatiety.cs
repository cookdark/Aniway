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
        private PlayerBuffs _buffs;
        private StageLabFlow _stageFlow;
        internal bool IsInRestRoom => _stageFlow != null && _stageFlow.RoomInStage == 0;
        private PlayerAnimalState Animal => _party != null && _party.IsReady ? _party.CurrentState : null;

        public float Maximum => Animal != null ? Animal.MaximumSatiety : (_satietyData != null ? Mathf.Max(0f, _satietyData.Maximum) : 0f);
        public float Current => Animal != null ? Animal.Satiety : (_party != null && _party.IsReady ? 0f : Mathf.Clamp(_currentSatiety, 0f, Maximum));
        internal float StatMultiplier => isActiveAndEnabled && _satietyData != null && Current <= 0f
            ? Mathf.Clamp01(_satietyData.DepletedMultiplier) : 1f;
        public event Action Changed;

        internal static float DamageMultiplierFrom(GameObject source) =>
            source != null && source.TryGetComponent(out PlayerSatiety satiety) ? satiety.StatMultiplier : 1f;

        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _buffs = GetComponent<PlayerBuffs>();
            if (_satietyData == null)
            {
                Debug.LogError("PlayerSatiety: 포만감 기본 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
                return;
            }
            _currentSatiety = Mathf.Clamp(_satietyData.InitialSatiety, 0f, Maximum);
        }

        internal void ConnectStage(StageLabFlow stageFlow) => _stageFlow = stageFlow;

        private void Update()
        {
            if (_party == null || !_party.IsReady || _party.IsGameOver || Time.deltaTime <= 0f) return;

            // 각 스테이지의 시작 방에서는 파티 전체의 시간 소모를 멈춥니다.
            if (IsInRestRoom) return;

            // 교대에 맞춰 이번 프레임의 조작 슬롯에만 빠른 소모율을 적용합니다.
            int activeSlot = _party.CurrentSlotIndex;
            float drain = _buffs != null ? 1f - Mathf.Clamp01(_buffs.Total(BuffStat.SlowHunger)) : 1f;
            for (int i = 0; i < 3; i++)
            {
                PlayerAnimalState animal = _party.GetState(i);
                if (animal == null) continue;
                float rate = i == activeSlot ? _satietyData.ActiveDrainPerSecond : _satietyData.ReserveDrainPerSecond;
                if (animal.DrainSatiety(rate * drain * Time.deltaTime) && i == activeSlot) Changed?.Invoke();
            }
        }

        public bool CanSpend(float amount)
        {
            if (!isActiveAndEnabled || (Animal != null && !Animal.IsPlayable) || amount < 0f) return false;
            return Current >= amount && (Current > 0f || (IsInRestRoom && amount == 0f));
        }

        public bool TrySpend(float amount)
        {
            if (!CanSpend(amount)) return false;
            if (IsInRestRoom && amount == 0f) return true;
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
