using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerPartyController), typeof(PlayerTraits), typeof(PlayerBlessings))]
    public sealed class PlayerFarewellController : MonoBehaviour
    {
        private PlayerPartyController _party;
        private PlayerTraits _traits;
        private PlayerBlessings _blessings;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private readonly List<PlayerFarewellRecord> _history = new List<PlayerFarewellRecord>();
        private int _preparedStage;
        private int _selectionStage;
        private bool _applying;
        private float _previousTimeScale;

        public int CompletedStage { get; private set; }
        public bool IsSelecting { get; private set; }
        public IReadOnlyList<PlayerFarewellRecord> History => _history;
        public event Action Changed;
        public event Action<PlayerFarewellRecord> Completed;

        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _traits = GetComponent<PlayerTraits>();
            _blessings = GetComponent<PlayerBlessings>();
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
        }

        // 스테이지 담당이 보스 완료 후, 버프 선택 전에 한 번 호출합니다.
        public bool TryPrepareStageRecovery(int stage)
        {
            if (!CanAdvance(stage) || IsSelecting || _preparedStage == stage) return false;
            _applying = true;
            bool recovered = _party.TryRecoverAfterStage();
            _applying = false;
            if (!recovered) return false;
            _preparedStage = stage;
            Changed?.Invoke();
            return true;
        }

        // 버프 선택을 마친 뒤 호출합니다. 회복과 작별 선택의 시점을 구분합니다.
        public bool TryOpenHomecomingSelection(int stage)
        {
            if (!CanAdvance(stage) || IsSelecting || _preparedStage != stage ||
                _party.SurvivingCount <= 1) return false;
            _selectionStage = stage;
            _previousTimeScale = Time.timeScale;
            IsSelecting = true;
            Time.timeScale = 0f;
            _input.SetGameplayBlocked(this, true);
            _movement.CancelCurrentMotion();
            Changed?.Invoke();
            return true;
        }

        private bool CanAdvance(int stage)
        {
            return isActiveAndEnabled && !_applying && _party.IsReady && !_party.IsGameOver &&
                _blessings.isActiveAndEnabled && _blessings.Maximum > 0 &&
                stage >= 1 && stage <= 2 && stage == CompletedStage + 1;
        }

        public bool TryConfirmHomecoming(int slotIndex)
        {
            if (!IsSelecting || !CanAdvance(_selectionStage) ||
                !_party.IsPlayable(slotIndex) || _party.SurvivingCount <= 1) return false;

            PlayerAnimalData animal = _party.GetState(slotIndex).Data;
            _applying = true;
            if (!_party.TryReturnAnimal(slotIndex))
            {
                _applying = false;
                return false;
            }

            _traits.SetInheritedTraits(_traits.InheritedTraits | animal.NativeTraits);
            _blessings.GrantHomecoming();
            var record = new PlayerFarewellRecord(_selectionStage, slotIndex, animal.AnimalId, PlayerAnimalStatus.Returned);
            _history.Add(record);
            CompletedStage = _selectionStage;
            CloseSelection();
            _applying = false;
            Changed?.Invoke();
            Completed?.Invoke(record);
            return true;
        }

        public void CancelSelection()
        {
            if (_applying || !IsSelecting) return;
            CloseSelection();
            Changed?.Invoke();
        }

        private void CloseSelection()
        {
            if (IsSelecting && Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            IsSelecting = false;
            _selectionStage = 0;
            _input.SetGameplayBlocked(this, false);
        }

        private void OnDisable()
        {
            if (_input != null) CloseSelection();
        }
    }
}
