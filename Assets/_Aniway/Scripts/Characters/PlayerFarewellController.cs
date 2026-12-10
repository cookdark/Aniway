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
        private PlayerSkillController _skills;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private readonly List<PlayerFarewellRecord> _history = new List<PlayerFarewellRecord>();
        private int _preparedStage;
        private int _selectionStage;
        private bool _applying;
        private float _previousTimeScale;
        private PlayerFarewellRecord _presentation;

        public int CompletedStage { get; private set; }
        public bool IsSelecting { get; private set; }
        internal bool IsPresenting => _presentation != null;
        internal Func<PlayerFarewellRecord, bool> PlayPresentation { get; set; }
        public IReadOnlyList<PlayerFarewellRecord> History => _history;
        public event Action Changed;
        public event Action<PlayerFarewellRecord> Completed;

        private void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _traits = GetComponent<PlayerTraits>();
            _blessings = GetComponent<PlayerBlessings>();
            _skills = GetComponent<PlayerSkillController>();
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
        public bool TryOpenFarewellSelection(int stage)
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

        // 기존 스테이지 연결 코드에서도 같은 작별 창을 열 수 있습니다.
        public bool TryOpenHomecomingSelection(int stage) => TryOpenFarewellSelection(stage);

        private bool CanAdvance(int stage)
        {
            return isActiveAndEnabled && !_applying && !IsPresenting && _party.IsReady && !_party.IsGameOver &&
                _blessings.isActiveAndEnabled && _blessings.Maximum > 0 &&
                stage >= 1 && stage <= 2 && stage == CompletedStage + 1;
        }

        public bool TryConfirmHomecoming(int slotIndex) => TryConfirm(slotIndex, PlayerAnimalStatus.Returned);
        public bool TryConfirmConsumption(int slotIndex) => TryConfirm(slotIndex, PlayerAnimalStatus.Consumed);

        private bool TryConfirm(int slotIndex, PlayerAnimalStatus method)
        {
            if (!IsSelecting || !CanAdvance(_selectionStage) ||
                !_party.IsPlayable(slotIndex) || _party.SurvivingCount <= 1) return false;
            bool consume = method == PlayerAnimalStatus.Consumed;
            PlayerSkillBehaviour skill = _party.GetSlot(slotIndex).Skill;
            if (consume && (_skills == null || !_skills.isActiveAndEnabled || !_skills.CanInheritSkills ||
                skill == null || string.IsNullOrEmpty(skill.SkillId))) return false;

            PlayerAnimalData animal = _party.GetState(slotIndex).Data;
            _applying = true;
            bool removed = consume ? _party.TryConsumeAnimal(slotIndex) : _party.TryReturnAnimal(slotIndex);
            if (!removed) { _applying = false; return false; }

            if (!consume)
            {
                _traits.SetInheritedTraits(_traits.InheritedTraits | animal.NativeTraits);
                _blessings.GrantHomecoming();
            }
            var record = new PlayerFarewellRecord(_selectionStage, slotIndex, animal.AnimalId, method);
            _history.Add(record);
            CompletedStage = _selectionStage;
            IsSelecting = false;
            _selectionStage = 0;
            _presentation = record;
            _applying = false;
            bool playing = false;
            try
            {
                Changed?.Invoke();
                playing = IsPresenting && PlayPresentation?.Invoke(record) == true;
            }
            finally
            {
                if (!playing) FinishPresentation();
            }
            return true;
        }

        internal void FinishPresentation()
        {
            PlayerFarewellRecord record = _presentation;
            if (record == null) return;
            _presentation = null;
            ReleasePause();
            Completed?.Invoke(record);
        }

        public void CancelSelection()
        {
            if (_applying || !IsSelecting) return;
            CloseSelection();
            Changed?.Invoke();
        }

        private void CloseSelection()
        {
            if (!IsSelecting) return;
            IsSelecting = false;
            _selectionStage = 0;
            ReleasePause();
        }

        private void ReleasePause()
        {
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            _input.SetGameplayBlocked(this, false);
        }

        private void OnDisable()
        {
            FinishPresentation();
            CloseSelection();
        }
    }
}
