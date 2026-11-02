using System;
using UnityEngine;

namespace AniWay
{
    // 이번에는 여우 한 마리의 자원만 담당합니다. 이후 동물별 상태 연결은 이곳에서 바꿉니다.
    [DisallowMultipleComponent]
    public sealed class PlayerSatiety : MonoBehaviour
    {
        [SerializeField] private PlayerSatietyData _satietyData;
        [SerializeField, Tooltip("Play 중에만 바뀌는 현재 포만감입니다. 활성화로 초기화하지 않습니다.")]
        private float _currentSatiety;

        public float Maximum => _satietyData != null ? Mathf.Max(0f, _satietyData.Maximum) : 0f;
        public float Current => Mathf.Clamp(_currentSatiety, 0f, Maximum);
        public event Action Changed;

        private void Awake()
        {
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
            return isActiveAndEnabled && Current > 0f && amount >= 0f && Current >= amount;
        }

        public bool TrySpend(float amount)
        {
            if (!CanSpend(amount)) return false;
            _currentSatiety = Current - amount;
            Changed?.Invoke();
            return true;
        }

        // 회복 수단을 구현한 것은 아닙니다. 이후 음식 연결과 시작 실패 시 반환에 사용합니다.
        public void Restore(float amount)
        {
            if (amount <= 0f) return;
            _currentSatiety = Mathf.Min(Maximum, Current + amount);
            Changed?.Invoke();
        }
    }
}
