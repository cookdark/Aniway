using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _inputActions;

        private readonly HashSet<MonoBehaviour> _gameplayBlockers = new HashSet<MonoBehaviour>();
        private PlayerPartyController _party;
        public bool GameplayBlocked => _gameplayBlockers.Count > 0 || (_party != null && _party.IsSwapPaused);
        private readonly Dictionary<MonoBehaviour, Rect> _pointerBlockAreas = new Dictionary<MonoBehaviour, Rect>();
        private bool _pointerCaptured;
        private bool _mouseAttack, _mouseSkill;
        private InputActionAsset _runtimeActions;
        private InputAction _moveAction;
        private InputAction _aimAction;
        private InputAction _attackAction;
        private InputAction _dashAction;
        private InputAction _skillAction;
        private InputAction _cycleSkillAction;
        private InputAction _previousSkillAction;
        private InputAction _purifyAction;
        private InputAction _eatFoodAction;
        private InputAction _summaryAction;
        private readonly InputAction[] _swapActions = new InputAction[3];

        public Vector2 MoveInput { get; private set; }
        public Vector2 AimScreenPosition { get; private set; }
        public bool HasAimInput { get; private set; }
        public bool AttackPressedThisFrame { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool HasButtonInput { get; private set; }
        public bool DashPressedThisFrame { get; private set; }
        public bool SkillPressedThisFrame { get; private set; }
        public bool CycleSkillPressedThisFrame { get; private set; }
        public bool PreviousSkillPressedThisFrame { get; private set; }
        public bool PurifyHeld { get; private set; }
        public bool EatFoodPressedThisFrame { get; private set; }
        public bool SummaryHeld { get; private set; }
        public int SwapSlotRequested { get; private set; } = -1;

        // 화면 안내용 키 이름(예: "Player/Dash" → "Shift"). 입력 설정의 바인딩을 읽어서 키를 바꾸면 안내 글자도 따라간다.
        public string KeyName(string actionName) => HudKeyLabel.ShortName(HudKeyLabel.BindingPath(_runtimeActions != null ? _runtimeActions : _inputActions, actionName));

        private void Awake() => _party = GetComponent<PlayerPartyController>();

        internal void ClearBlockedInput()
        {
            if (GameplayBlocked) ClearInput();
        }

        private void OnEnable()
        {
            if (_runtimeActions == null && !CreateRuntimeActions())
            {
                enabled = false;
                return;
            }

            RefreshBindings();
            PlayerKeyBindings.Changed += RefreshBindings;
            _moveAction.actionMap.Enable();
        }

        private bool CreateRuntimeActions()
        {
            if (_inputActions == null ||
                _inputActions.FindAction("Player/Move") == null ||
                _inputActions.FindAction("Player/AimPosition") == null ||
                _inputActions.FindAction("Player/Attack") == null ||
                _inputActions.FindAction("Player/Dash") == null ||
                _inputActions.FindAction("Player/Skill") == null ||
                _inputActions.FindAction("Player/Swap1") == null ||
                _inputActions.FindAction("Player/Swap2") == null ||
                _inputActions.FindAction("Player/Swap3") == null)
            {
                Debug.LogError("PlayerInputReader: Player/Move, AimPosition, Attack, Dash, Skill, Swap1~3이 있는 입력 에셋을 연결해 주세요.", this);
                return false;
            }

            // 에셋 원본 대신 이 플레이어 전용 복사본을 켜고 끕니다.
            _runtimeActions = Instantiate(_inputActions);
            _moveAction = _runtimeActions.FindAction("Player/Move", true);
            _aimAction = _runtimeActions.FindAction("Player/AimPosition", true);
            _attackAction = _runtimeActions.FindAction("Player/Attack", true);
            _dashAction = _runtimeActions.FindAction("Player/Dash", true);
            _skillAction = _runtimeActions.FindAction("Player/Skill", true);
            _cycleSkillAction = _runtimeActions.FindAction("Player/CycleSkill");
            if (_cycleSkillAction != null) _cycleSkillAction.wantsInitialStateCheck = false;
            _previousSkillAction = _runtimeActions.FindAction("Player/PreviousSkill");
            if (_previousSkillAction != null) _previousSkillAction.wantsInitialStateCheck = false;
            _purifyAction = _runtimeActions.FindAction("Player/Purify");
            _eatFoodAction = _runtimeActions.FindAction("Player/EatFood");
            _summaryAction = _runtimeActions.FindAction("Player/Summary");
            for (int i = 0; i < _swapActions.Length; i++)
            {
                _swapActions[i] = _runtimeActions.FindAction($"Player/Swap{i + 1}", true);
                _swapActions[i].wantsInitialStateCheck = false;
            }
            // 다시 켤 때도 버튼을 누르고 있으면 연속 공격을 이어갈 수 있게 합니다.
            _attackAction.wantsInitialStateCheck = true;
            return true;
        }

        private void RefreshBindings()
        {
            PlayerKeyBindings.ApplyTo(_runtimeActions);
            _mouseAttack = HudKeyLabel.IsMouse(HudKeyLabel.BindingPath(_runtimeActions, "Player/Attack"));
            _mouseSkill = HudKeyLabel.IsMouse(HudKeyLabel.BindingPath(_runtimeActions, "Player/Skill"));
            _pointerCaptured = false;
        }

        public void SetGameplayBlocked(MonoBehaviour owner, bool blocked)
        {
            if (owner == null) return;
            if (blocked) _gameplayBlockers.Add(owner);
            else _gameplayBlockers.Remove(owner);
            ClearBlockedInput();
        }

        // 영역 좌표는 화면 왼쪽 위가 원점입니다.
        public void SetPointerBlockArea(MonoBehaviour owner, Rect area)
        {
            if (owner != null) _pointerBlockAreas[owner] = area;
        }

        public void RemovePointerBlockArea(MonoBehaviour owner)
        {
            if (owner != null) _pointerBlockAreas.Remove(owner);
        }

        private void FilterPointerInput()
        {
            Vector2 point = new Vector2(AimScreenPosition.x, Screen.height - AimScreenPosition.y);
            bool overUi = false;
            foreach (Rect area in _pointerBlockAreas.Values)
                if (area.Contains(point)) { overUi = true; break; }

            bool buttonHeld = (_mouseAttack && _attackAction.IsPressed()) || (_mouseSkill && _skillAction.IsPressed());
            if (!buttonHeld) _pointerCaptured = false;
            else if (overUi) _pointerCaptured = true;
            // UI에서 누른 버튼을 계속 누른 채 밖으로 끌어도 공격하지 않습니다.
            if (!overUi && !_pointerCaptured) return;
            if (_mouseAttack)
            {
                AttackPressedThisFrame = false;
                AttackHeld = false;
            }
            if (_mouseSkill) SkillPressedThisFrame = false;
        }

        private void Update()
        {
            if (GameplayBlocked)
            {
                ClearInput();
                return;
            }
            MoveInput = Vector2.ClampMagnitude(_moveAction.ReadValue<Vector2>(), 1f);
            AimScreenPosition = _aimAction.ReadValue<Vector2>();
            HasAimInput = _aimAction.activeControl != null;
            AttackPressedThisFrame = _attackAction.WasPressedThisFrame();
            AttackHeld = _attackAction.IsPressed();
            HasButtonInput = ReadButtonInput();
            DashPressedThisFrame = _dashAction.WasPressedThisFrame();
            SkillPressedThisFrame = _skillAction.WasPressedThisFrame();
            CycleSkillPressedThisFrame = _cycleSkillAction != null && _cycleSkillAction.WasPressedThisFrame();
            PreviousSkillPressedThisFrame = _previousSkillAction != null && _previousSkillAction.WasPressedThisFrame();
            PurifyHeld = _purifyAction != null && _purifyAction.IsPressed();
            EatFoodPressedThisFrame = _eatFoodAction != null && _eatFoodAction.WasPressedThisFrame();
            SummaryHeld = _summaryAction != null && _summaryAction.IsPressed();
            FilterPointerInput();
            SwapSlotRequested = -1;
            // 여러 번호를 같은 프레임에 누르면 낮은 번호 하나만 요청합니다.
            for (int i = 0; i < _swapActions.Length; i++)
                if (_swapActions[i].WasPressedThisFrame()) { SwapSlotRequested = i; break; }
        }

        // 움츠리기에는 마우스 위치나 휠 대신 키와 마우스 버튼만 입력으로 셉니다.
        private bool ReadButtonInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.anyKey.isPressed || keyboard.anyKey.wasPressedThisFrame)) return true;
            var mouse = Mouse.current;
            return mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame ||
                mouse.rightButton.isPressed || mouse.rightButton.wasPressedThisFrame ||
                mouse.middleButton.isPressed || mouse.middleButton.wasPressedThisFrame ||
                mouse.forwardButton.isPressed || mouse.forwardButton.wasPressedThisFrame ||
                mouse.backButton.isPressed || mouse.backButton.wasPressedThisFrame);
        }

        private void OnDisable()
        {
            PlayerKeyBindings.Changed -= RefreshBindings;
            _pointerCaptured = false;
            if (_runtimeActions != null)
            {
                _runtimeActions.Disable();
            }

            ClearInput();
        }

        private void ClearInput()
        {
            // 입력을 잠그거나 꺼도 이전 이동값이 남지 않게 합니다.
            MoveInput = Vector2.zero;
            AimScreenPosition = Vector2.zero;
            HasAimInput = false;
            AttackPressedThisFrame = false;
            AttackHeld = false;
            HasButtonInput = false;
            DashPressedThisFrame = false;
            SkillPressedThisFrame = false;
            CycleSkillPressedThisFrame = false;
            PreviousSkillPressedThisFrame = false;
            PurifyHeld = false;
            EatFoodPressedThisFrame = false;
            SummaryHeld = false;
            SwapSlotRequested = -1;
        }

        private void OnDestroy()
        {
            if (_runtimeActions != null)
            {
                Destroy(_runtimeActions);
            }
        }
    }
}
